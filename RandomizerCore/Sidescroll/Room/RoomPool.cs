using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Z2Randomizer.RandomizerCore.Sidescroll.Palace;

namespace Z2Randomizer.RandomizerCore.Sidescroll.Room;

/// <summary>
/// Builds and maintains the room candidates for a palace, including linked rooms
/// and fallback (stub) rooms.
/// </summary>
public class RoomPool
{
    public List<Room> NormalRooms { get; protected set; } = [];
    public List<Room> Entrances { get; protected set; } = [];
    public List<Room> BossRooms { get; protected set; } = [];
    public List<Room> TbirdRooms { get; protected set; } = [];
    public List<Room> ItemRooms { get; protected set; } = [];
    public Room VanillaBossRoom { get; protected set; } = null!;
    public Dictionary<string, Room> LinkedRooms { get; } = [];
    public Dictionary<Direction, TableWeightedRandom<Room>> ItemRoomsByDirection { get; protected set; } = [];
    /// keeping this private so callers do not access the keys in non-deterministic ways
    private Dictionary<RoomExitType, List<Room>> ItemRoomsByShape { get; set; } = [];
    public Dictionary<RoomExitType, Room> DefaultStubsByDirection { get; protected set; } = [];
    public Room DefaultUpEntrance { get; protected set; } = null!;
    public Room DefaultDownBossRoom { get; protected set; } = null!;

    protected RoomPool() { }

    protected static readonly IEqualityComparer<byte[]> byteArrayEqualityComparer = new Util.StandardByteArrayEqualityComparer();

    public RoomPool(PalaceRooms palaceRooms, int palaceNumber, RandomizerProperties props, RoomPoolSpec roomPoolSpec, Random? r = null)
    {
        var roomsForPalace = palaceRooms.CopyRoomsEligibleForPalace(palaceNumber);
        PalaceStyle palaceStyle = props.PalaceStyles[palaceNumber - 1];
        var allRooms = GatherRoomsFromSpec(palaceRooms, roomsForPalace, roomPoolSpec, palaceNumber, palaceStyle);
        ApplyRoomPoolExclusions(allRooms, roomPoolSpec, palaceNumber, palaceStyle);
        BuildPool(allRooms, roomsForPalace, palaceRooms.BundledRooms, palaceNumber, props, r, roomPoolSpec);
    }

    public RoomPool(PalaceRooms palaceRooms, int palaceNumber, RandomizerProperties props, Random? r = null)
    {
        var allRooms = GatherRoomsFromProps(palaceRooms, palaceNumber, props);
        ApplyPropertyExclusions(allRooms, props);
        BuildPool(allRooms, palaceRooms, palaceRooms.BundledRooms, palaceNumber, props, r);
    }

    /// <param name="allBundledRooms">The built-in rooms of every palace. <paramref name="palaceRooms"/> can lack the ones made for other palaces.</param>
    /// <param name="r">Picks the bosses of Shuffle Item Guardians. No other option uses it.</param>
    private void BuildPool(List<Room> rooms, PalaceRooms palaceRooms, PalaceRooms allBundledRooms, int palaceNumber, RandomizerProperties props, Random? r, RoomPoolSpec? spec = null)
    {
        var palaceBossRoom = palaceRooms.BundledRooms.VanillaBossRoom(palaceNumber);
        var guardianLayouts = new HashSet<string>();
        // Incompatible entries cannot enter the pool or remove their override targets.
        rooms.RemoveAll(room => !palaceRooms.GetPrimaryRoom(room).InPoolForPalace(palaceNumber));
        // Only the Gauntlet's own generator places these rooms. It loads them directly by name.
        rooms.RemoveAll(room => room.HasTag(GuardianDoors.GateTag)
            || (room.TargetPalaceNumber == 7 && (GauntletPalaceGenerator.IsGauntletBossRoom(room) || room.Name is "Gauntlet Hub" or "Gauntlet Center Hub" or "Gauntlet Dark Link")));
        // Remove the targets of all selected overrides before filtering out disabled rooms.
        var overriddenNames = rooms.Select(room => room.Overrides).OfType<string>().ToHashSet(StringComparer.Ordinal);
        rooms.RemoveAll(room => !room.Enabled || UsesOverriddenRoom(room));
        // Guardian item rooms all exit to the left. A short Mirror palace has no place for the boss room, two of them and
        // the mirror image of all three, so it keeps its normal item rooms. Random item counts rarely ask for this.
        bool itemGuardian = props.ItemGuardian && palaceNumber < 7
            && !(props.PalaceStyles[palaceNumber - 1] == PalaceStyle.MIRROR && props.PalaceLengths[palaceNumber - 1] < 16 && props.PalaceItemRoomCounts[palaceNumber - 1] > 1);
        bool shuffleGuardians = itemGuardian && props.ShuffleItemGuardians;
        // Only these rooms have Barba's lava pits, so he always brings one of them.
        var barbaItemRooms = allBundledRooms.RoomsInInputOrder
            .Where(room => shuffleGuardians && room.Enabled && room.HasItem && room.Boss == Boss.BARBA && !UsesOverriddenRoom(room) && rooms.All(other => other.Name != room.Name)).ToList();
        ApplySpecExclusions(barbaItemRooms);
        for (int i = 0; i < rooms.Count; i++) { rooms[i] = WithGuardian(rooms[i]); }
        // Few item rooms fit the palace's boss, so a pool with fewer than three that do also gets the other bundled ones.
        if (itemGuardian && rooms.Count(room => room.HasItem && GuardianDoors.IsGuardianRoom(room)) < 3)
        {
            var names = rooms.Select(room => room.Name).ToHashSet();
            var extras = palaceRooms.BundledRooms.RoomsInInputOrder
                .Where(room => room.Enabled && room.HasItem && room.InPoolForPalace(palaceNumber) && !names.Contains(room.Name) && !UsesOverriddenRoom(room)
                    && !(shuffleGuardians && room.Boss == Boss.BARBA)).ToList();
            ApplyPropertyExclusions(extras, props);
            ApplySpecExclusions(extras);
            rooms.AddRange(extras.Select(WithGuardian).Where(GuardianDoors.IsGuardianRoom));
        }
        GatherLinkedRooms(rooms, palaceRooms);
        SplitRooms(rooms);
        FinalizePool(palaceRooms.BundledRooms, palaceNumber, props, UsesOverriddenRoom);
        // The fallback boss rooms are added after the conversion above.
        if (BossRooms.Count > 0 && ReferenceEquals(BossRooms[^1], VanillaBossRoom)) { BossRooms[^1] = WithGuardian(VanillaBossRoom); }
        if (DefaultDownBossRoom != null) { DefaultDownBossRoom = WithGuardian(DefaultDownBossRoom); }
        // Some palace styles draw the layout first and take any room that fits it. Without plain rooms to take,
        // they draw a new layout until a guardian room fits.
        if (itemGuardian) { KeepOnlyGuardianRooms(ItemRooms, props.PalaceItemRoomCounts[palaceNumber - 1]); }
        if (props.BossGuardian) { KeepOnlyGuardianRooms(BossRooms, 1); }

        // Returns copies, so the shared room list stays untouched for later seeds and palaces.
        Room WithGuardian(Room room)
        {
            bool randomBoss = shuffleGuardians && !room.IsBossRoom;
            var bossRoom = randomBoss ? allBundledRooms.VanillaBossRoom(1) : palaceBossRoom;
            var guardian = GuardianDoors.ConvertToGuardianRoom(room, bossRoom, itemGuardian, props.BossGuardian);
            // Item rooms that differed only in their enemies are the same room once the boss is their only enemy.
            bool isDuplicate = guardian is { HasItem: true } && !guardianLayouts.Add(GuardianDoors.ItemRoomLayout(guardian));
            if (guardian == null || isDuplicate) { return room; }
            return randomBoss ? WithRandomBoss(guardian) : guardian;
        }

        Room WithRandomBoss(Room itemRoom)
        {
            int bossPalace = r!.Next(1, barbaItemRooms.Count > 0 ? 7 : 6);
            if (bossPalace < 6)
            {
                GuardianDoors.SetItemGuardian(itemRoom, allBundledRooms.VanillaBossRoom(bossPalace));
                return itemRoom;
            }
            var barbaRoom = barbaItemRooms.Sample(r)!;
            barbaItemRooms.Remove(barbaRoom);
            return new Room(barbaRoom) { Priority = itemRoom.Priority };
        }

        void ApplySpecExclusions(List<Room> extraRooms)
        {
            if (spec == null) { return; }
            ApplyRoomPoolExclusions(extraRooms, spec, palaceNumber, props.PalaceStyles[palaceNumber - 1]);
            extraRooms.RemoveAll(room => spec.Rooms?.Any(rule => !rule.Enabled && rule.Name == room.Name) == true);
        }

        bool UsesOverriddenRoom(Room room) => overriddenNames.Contains(room.Name) ||
            (room.LinkedRoomName is { } name && overriddenNames.Contains(name));
    }

    /// Does nothing when the pool has too few guardian rooms to fill the palace.
    private void KeepOnlyGuardianRooms(List<Room> rooms, int needed)
    {
        if (rooms.Count(GuardianDoors.IsGuardianRoom) < Math.Max(needed, 1)) { return; }
        var plain = rooms.Where(room => !GuardianDoors.IsGuardianRoom(room)).ToHashSet();
        RemoveRooms(plain.Contains);
    }

    static List<Room> GatherRoomsFromSpec(PalaceRooms sourceRooms, PalaceRooms roomsForPalace, RoomPoolSpec roomPoolSpec, int palaceNumber, PalaceStyle palaceStyle)
    {
        var roomList = new List<Room>();

        // When several rules specify an override, the last one wins in this order: group → author → tag → room-by-name.
        ApplySelectorRules(roomPoolSpec.GroupsInclude, roomPoolSpec.Groups, FindRoomsByGroup);
        ApplySelectorRules(null, roomPoolSpec.Authors?.Where(rule => rule.Enabled), roomsForPalace.PoolEntriesByAuthor);
        ApplySelectorRules(roomPoolSpec.TagsInclude, roomPoolSpec.Tags, roomsForPalace.PoolEntriesByTag);

        foreach (var name in roomPoolSpec.RoomsInclude ?? [])
        {
            if (roomsForPalace.GetRoomByName(name) is { } room) { AddRoomIfEnabledOrOverride(room); }
        }

        foreach (var roomOverride in roomPoolSpec.Rooms ?? [])
        {
            var name = roomOverride.Name;
            Room? room = roomsForPalace.GetRoomByName(name);
            if (room == null)
            {
                if (sourceRooms.GetRoomByName(name) == null)
                {
                    throw new UserFacingException("Custom Room Pool Issue", $"Room with name {name} not found.");
                }
                continue;
            }

            roomOverride.ApplyTo(room);
            AddRoomIfEnabledOrOverride(room);
        }

        return roomList;

        void ApplySelectorRules(IEnumerable<string>? includedNames, IEnumerable<GroupOverride>? rules,
            Func<string, IEnumerable<Room>> findRooms)
        {
            var matchingRules = (rules ?? []).Where(rule => rule.ConditionMatches(palaceNumber, palaceStyle)).ToList();
            var disabledNames = matchingRules.Where(rule => !rule.Enabled).Select(rule => rule.Name);
            foreach (var name in (includedNames ?? []).Except(disabledNames))
            {
                foreach (var room in findRooms(name))
                {
                    AddRoomIfEnabledOrOverride(room);
                }
            }

            foreach (var rule in matchingRules)
            {
                foreach (var room in findRooms(rule.Name))
                {
                    if (rule.Priority is int priority) { room.Priority = priority; }
                    if (rule.Enabled) { AddRoomIfEnabledOrOverride(room); }
                }
            }
        }

        IEnumerable<Room> FindRoomsByGroup(string name)
        {
            if (!Enum.TryParse(name, out RoomGroup group))
            {
                throw new UserFacingException("Custom Room Pool Issue", $"RoomPool spec has unrecognized group: {name}");
            }
            return roomsForPalace.PoolEntriesByGroup(group);
        }

        void AddRoomIfEnabledOrOverride(Room room)
        {
            // Multiple selectors can contribute the same room.
            if ((room.Enabled || room.Overrides != null) && !roomList.Contains(room, ReferenceEqualityComparer.Instance))
            {
                roomList.Add(room);
            }
        }
    }

    static List<Room> GatherRoomsFromProps(PalaceRooms palaceRooms, int palaceNumber, RandomizerProperties props)
    {
        var roomSet = new List<Room>();

        //4.4 GP room pool is too shallow to create proper palaces from right now, so if you pick 4.4 only,
        //GP also has vanilla rooms added.
        bool allowVanilla = props.AllowVanillaRooms
            || (palaceNumber == 7 && !props.AllowVanillaRooms && !props.AllowV4Rooms && props.AllowV5_0Rooms);

        if (allowVanilla)
        {
            AddGroup(roomSet, palaceRooms, RoomGroup.VANILLA);
        }

        if (props.AllowV4Rooms)
        {
            AddGroup(roomSet, palaceRooms, RoomGroup.V4_0);
        }

        if (props.AllowV5_0Rooms)
        {
            AddGroup(roomSet, palaceRooms, RoomGroup.V5_0);
        }

        return roomSet.ToList();
    }

    private static void AddGroup(List<Room> roomList, PalaceRooms palaceRooms, RoomGroup group)
    {
        // a room can only belong to one group and groups are added first, so we don't need to check contains
        foreach (var room in palaceRooms.PoolEntriesByGroup(group))
        {
            roomList.Add(room);
        }
    }

    private void ApplyRoomPoolExclusions(List<Room> allRooms, RoomPoolSpec roomPoolSpec, int palaceNumber, PalaceStyle palaceStyle)
    {
        var tagsExclude = (roomPoolSpec.TagsExclude ?? [])
            .Except((roomPoolSpec.Tags ?? []).Where(t => t.Enabled && t.ConditionMatches(palaceNumber, palaceStyle)).Select(t => t.Name))
            .Concat((roomPoolSpec.Tags ?? []).Where(t => !t.Enabled && t.ConditionMatches(palaceNumber, palaceStyle)).Select(t => t.Name))
            .Distinct().ToList();

        foreach (var tag in tagsExclude)
        {
            allRooms.RemoveAll(r => r.HasTag(tag));
        }

        foreach (var name in roomPoolSpec.RoomsExclude ?? [])
        {
            allRooms.RemoveAll(r => r.Name == name);
        }
    }

    private void ApplyPropertyExclusions(List<Room> allRooms, RandomizerProperties props)
    {
        if (props.RemoveLongDeadEnds)
        {
            allRooms.RemoveAll(r => r.HasTag("LongDeadEnd"));
        }

        if (!props.IncludeExpertRooms)
        {
            allRooms.RemoveAll(r => r.HasTag("Expert"));
        }
    }

    private void SplitRooms(List<Room> allRooms)
    {
        foreach (var room in allRooms)
        {
            if (room.IsEntrance)
            {
                Entrances.Add(room);
            }
            else if (room.HasItem)
            {
                ItemRooms.Add(room);
            }
            else if (room.IsBossRoom)
            {
                BossRooms.Add(room);
            }
            else if (room.Boss == Boss.THUNDERBIRD)
            {
                TbirdRooms.Add(room);
            }
            else
            {
                NormalRooms.Add(room);
            }
        }
    }

    private void GatherLinkedRooms(List<Room> allRooms, PalaceRooms palaceRooms)
    {
        foreach (var room in allRooms)
        {
            if (room.Enabled && palaceRooms.GetLinkedRoom(room) is { } linkedRoom)
            {
                LinkedRooms[linkedRoom.Name] = linkedRoom;
                LinkedRooms[room.Name] = room;
            }
        }
    }

    /// Initializes a new <see cref="RoomPool"/> by copying an existing instance.
    /// Collections are shallow-cloned. Contained <see cref="Room"/> objects are
    /// shared between instances.
    public RoomPool(RoomPool target)
    {
        usedLayouts = target.usedLayouts is { } used ? [.. used] : null;
        NormalRooms.AddRange(target.NormalRooms);
        Entrances.AddRange(target.Entrances);
        BossRooms.AddRange(target.BossRooms);
        TbirdRooms.AddRange(target.TbirdRooms);
        ItemRooms.AddRange(target.ItemRooms);

        VanillaBossRoom = target.VanillaBossRoom;
        DefaultUpEntrance = target.DefaultUpEntrance;
        DefaultDownBossRoom = target.DefaultDownBossRoom;

        foreach (var pair in target.LinkedRooms)
        {
            LinkedRooms.Add(pair.Key, pair.Value);
        }
        foreach (var pair in target.ItemRoomsByDirection)
        {
            ItemRoomsByDirection[pair.Key] = (TableWeightedRandom<Room>)pair.Value.Clone();
        }
        foreach (var pair in target.ItemRoomsByShape)
        {
            ItemRoomsByShape[pair.Key] = [.. pair.Value];
        }
        foreach (var pair in target.DefaultStubsByDirection)
        {
            DefaultStubsByDirection.Add(pair.Key, pair.Value);
        }
    }

    private static Predicate<Room> GetBlockedRoomPredicate(int palaceNumber, RandomizerProperties props)
    {
        var palaceBlockers = !props.BlockersAnywhere ? Palaces.ALLOWED_BLOCKERS_BY_PALACE[palaceNumber - 1] : Palaces.ALL_PALACE_ALLOWED_BLOCKERS;
        HashSet<RequirementType> allowedBlockers = [.. palaceBlockers];
        foreach (Collectable removed in props.RemoveItems)
        {
            if (removed.AsRequirement() is RequirementType requirement)
            {
                Debug.Assert(requirement is not RequirementType.KEY); // Magic Key should be its own RequirementType
                allowedBlockers.Remove(requirement);
            }
        }
        if (!props.ReplaceFireWithDash)
        {
            allowedBlockers.Remove(RequirementType.DASH);
        }
        if (props.KeyLogic is KeyLogicOption.KEYS_PER_PALACE_SOLVABLE && palaceNumber == 7)
        {
            allowedBlockers.Remove(RequirementType.KEY);
        }
        // A guardian room blocks the route from behind its door with OUT_OF_LOGIC, which no palace can satisfy.
        HashSet<RequirementType> guardianBlockers = [.. allowedBlockers, RequirementType.OUT_OF_LOGIC];
        return room => !room.GetEffectiveRequirements(props.MarioMode)
            .AreSatisfiedBy(GuardianDoors.IsGuardianRoom(room) ? guardianBlockers : allowedBlockers);
    }

    private void FinalizePool(PalaceRooms roomsForDefaults, int palaceNumber, RandomizerProperties props, Predicate<Room> isOverridden)
    {
        var isBlocked = GetBlockedRoomPredicate(palaceNumber, props);
        int index = palaceNumber - 1;
        bool needsMirrorPair = props.PalaceStyles[index] == PalaceStyle.MIRROR
            && props.BossRoomsExitToPalace[index] && props.PalaceItemRoomCounts[index] > 0;

        // More Palace adds a right exit to the boss room. A boss entered from the
        // left must then mirror a horizontal item room, even in a short palace.
        if (needsMirrorPair)
        {
            int required = props.PalaceItemRoomCounts[index];
            int preexisting = ItemRooms.Count(IsAvailableHorizontalPassthrough);
            ItemRooms.AddRange(roomsForDefaults.ItemRooms(RoomGroup.V4_0)
                .Where(room => AcceptableFallback(room) && IsAvailableHorizontalPassthrough(room))
                .Take(required - preexisting));
            if (ItemRooms.Count(IsAvailableHorizontalPassthrough) < required)
                throw new UserFacingException("Incomplete Room Pool", $"Mirror Palace {palaceNumber} needs {required} horizontal passthrough item rooms.");
        }

        bool IsAvailableHorizontalPassthrough(Room room) =>
            room.LinkedRoomName == null &&
            room.CategorizeExits() == RoomExitType.HORIZONTAL_PASSTHROUGH &&
            !isBlocked(room);

        var stubs = roomsForDefaults.RoomsByGroup(RoomGroup.STUBS)
            .Where(stub => AcceptableFallback(stub) && stub.IsNormalRoom());
        foreach (Room stub in stubs)
        {
            stub.IsStub = true;
            // The room data determines the exit shape and whether it is available for this palace.
            var exitType = stub.CategorizeExits();
            if (RoomExitTypeExtensions.DEADENDS.Contains(exitType))
            {
                DefaultStubsByDirection.TryAdd(exitType, stub);
            }
        }

        foreach (var direction in DirectionExtensions.ITEM_ROOM_ORIENTATIONS)
        {
            var weightedRooms = ItemRooms
                .Where(room => room.HasExitInDirection(direction))
                .Select(room => (room, 5 - RoomExitCount(room))) // (room, weight) pair where weight is higher with less exits
                .ToList();

            if (weightedRooms.Count > 0)
            {
                ItemRoomsByDirection[direction] = new TableWeightedRandom<Room>(weightedRooms);
            }
        }

        var exitTypes = ItemRooms.Select(r => r.CategorizeExits()).Distinct();
        if (palaceNumber != 7 && exitTypes.Count() < 1)
        {
            throw new UserFacingException("Incomplete Room Pool", "Room pool has no item rooms.");
        }
        foreach (var shape in exitTypes)
        {
            var shapeRooms = ItemRooms.Where(r => r.CategorizeExits() == shape).ToList();
            var ls = ItemRoomsByShape.GetValueOrDefault(shape, []);
            ls.AddRange(shapeRooms);
            ItemRoomsByShape[shape] = ls;
        }

        // this should probably be done per-room before creating the collections above instead of rebuilding the lists after
        var linkedRoomShapes = ItemRoomsByShape
            .SelectMany(pair => pair.Value, (shape, room) => (shape, room))
            .Where(r => r.room.LinkedRoomName != null)
            .Select(r => (GetMergedExitType(r.room), r.room))
            .ToList();

        foreach ((RoomExitType newShape, Room room) in linkedRoomShapes)
        {
            var originalShape = room.CategorizeExits();
            ItemRoomsByShape[originalShape].Remove(room);
            var ls = ItemRoomsByShape.GetValueOrDefault(newShape, []);
            ls.Add(room);
            ItemRoomsByShape[newShape] = ls;
        }

        if (Entrances.Count == 0)
        {
            Entrances.AddRange(roomsForDefaults.Entrances(RoomGroup.VANILLA)
                .Where(room => AcceptableFallback(room) && room.TargetPalaceNumber == palaceNumber));
            if (Entrances.Count == 0)
            {
                throw new UserFacingException("Incomplete Room Pool", "Room pool has no entrance rooms.");
            }
        }

        VanillaBossRoom = roomsForDefaults.VanillaBossRoom(palaceNumber);
        if (BossRooms.Count == 0 ||
            (needsMirrorPair && !BossRooms.Any(room => room.CategorizeExits() == RoomExitType.DEADEND_EXIT_LEFT && !isBlocked(room))))
        {
            if (VanillaBossRoom == null || !AcceptableFallback(VanillaBossRoom) || isBlocked(VanillaBossRoom))
            {
                throw new UserFacingException("Incomplete Room Pool", "Room pool has no boss rooms.");
            }
            BossRooms.Add(VanillaBossRoom);
        }

        DefaultUpEntrance = roomsForDefaults.Entrances(RoomGroup.V5_0)
            .FirstOrDefault(i => AcceptableFallback(i) && i.IsEntrance && i.CategorizeExits() == RoomExitType.DEADEND_EXIT_UP && i.TargetPalaceNumber == palaceNumber)!;

        DefaultDownBossRoom = roomsForDefaults.BossRooms(RoomGroup.V4_0)
            .FirstOrDefault(i => AcceptableFallback(i) && i.CategorizeExits() == RoomExitType.DEADEND_EXIT_DOWN
                      && (palaceNumber >= 6 ? i.TargetPalaceNumber == palaceNumber : i.TargetPalaceNumber == null))!;

        RemoveRooms(isBlocked);

        bool AcceptableFallback(Room room) =>
            room.Enabled && !isOverridden(room) &&
            room.InPoolForPalace(palaceNumber);
    }

    static int RoomExitCount(Room room)
    {
        bool[] exits = [room.HasUpExit, room.HasDownExit, room.HasLeftExit, room.HasRightExit, room.IsDropZone];
        return exits.Count(i => i);
    }

    public IEnumerable<RoomExitType> GetItemRoomShapes()
    {
        // workaround for our map type not having a deterministic order
        return RoomExitTypeExtensions.ALL.Where(shape => GetItemRoomsForShape(shape).Count > 0);
    }

    public List<Room> GetItemRoomsForShape(RoomExitType itemRoomExitType)
    {
        return ItemRoomsByShape.GetValueOrDefault(itemRoomExitType, []);
    }

    /// <summary>Rooms whose layout is used. They come back when no other room of their shape is left.
    /// Null if layouts may not repeat.</summary>
    private List<Room>? usedLayouts;

    public bool ReusesLayouts => usedLayouts != null;

    /// <summary>With No Duplicate Rooms (By Layout), use unique layouts first, and then rooms that only have a unique name.</summary>
    public void ReuseLayouts() => usedLayouts = [];

    public void RemoveDuplicates(RandomizerProperties props, Room roomThatWasUsed)
    {
        //Default stubs are used when no deadend rooms of that direction exist. They are always allowed to
        //be duplicates and should never be removed from the pool.
        if (DefaultStubsByDirection.TryGetValue(roomThatWasUsed.CategorizeExits(), out Room? directionStub))
        {
            if (directionStub == roomThatWasUsed)
            {
                return;
            }
        }

        if (props.NoDuplicateRoomsBySideview)
        {
            var dupeGroup = roomThatWasUsed.DuplicateGroup;
            var name = roomThatWasUsed.Name;
            if (!string.IsNullOrWhiteSpace(dupeGroup))
            {
                usedLayouts?.AddRange(NormalRooms.Where(room => RoomMatchesIncludingLinked(room, i => i.DuplicateGroup == dupeGroup)));
                RemoveRooms(room => room.DuplicateGroup == dupeGroup);
            }
            else
            {
                RemoveRooms(room => room.Name == name);
            }
            if (usedLayouts != null)
            {
                usedLayouts.RemoveAll(room => RoomMatchesIncludingLinked(room, i => i.Name == name));
                var shapesLeft = NormalRooms.Select(room => (GetMergedExitType(room), room.IsDropZone)).ToHashSet();
                NormalRooms.AddRange(usedLayouts.Where(room => !shapesLeft.Contains((GetMergedExitType(room), room.IsDropZone))));
                usedLayouts.RemoveAll(NormalRooms.Contains);
            }
            //this logic gets messy with mirrored sideviews (using above solution instead)
            //var sideviewBytes = roomThatWasUsed.SideView;
            //RemoveRooms(room => byteArrayEqualityComparer.Equals(room.SideView, sideviewBytes));
        }
        else if (props.NoDuplicateRooms)
        {
            var name = roomThatWasUsed.Name;
            RemoveRooms(room => room.Name == name);
            //RemoveRoom(roomThatWasUsed);
        }
    }

    public void RemoveRoom(Room room)
    {
        NormalRooms.Remove(room);
        Entrances.Remove(room);
        BossRooms.Remove(room);
        TbirdRooms.Remove(room);
        RemoveFromItemRooms(room);
    }

    public void RemoveRooms(Predicate<Room> removalCondition)
    {
        NormalRooms.RemoveAll(room => RoomMatchesIncludingLinked(room, removalCondition));
        Entrances.RemoveAll(room => RoomMatchesIncludingLinked(room, removalCondition));
        BossRooms.RemoveAll(room => RoomMatchesIncludingLinked(room, removalCondition));
        TbirdRooms.RemoveAll(room => RoomMatchesIncludingLinked(room, removalCondition));
        RemoveFromItemRooms(removalCondition);
    }

    void RemoveFromItemRooms(Room room)
    {
        ItemRooms.Remove(room);

        var directionsToRemove = new List<Direction>();
        foreach (Direction direction in ItemRoomsByDirection.Keys)
        {
            var originalTable = ItemRoomsByDirection[direction];
            var newTable = (TableWeightedRandom<Room>?)originalTable.Subtract(room);
            if (newTable != originalTable)
            {
                if (newTable == null)
                {
                    directionsToRemove.Add(direction);
                }
                else
                {
                    ItemRoomsByDirection[direction] = newTable;
                }
            }
        }

        foreach (var dir in directionsToRemove)
        {
            ItemRoomsByDirection.Remove(dir);
        }

        foreach (var key in ItemRoomsByShape.Keys)
        {
            ItemRoomsByShape[key].Remove(room);
        }
    }

    void RemoveFromItemRooms(Predicate<Room> removalCondition)
    {
        ItemRooms.RemoveAll(room => RoomMatchesIncludingLinked(room, removalCondition));

        var directionsToRemove = new List<Direction>();
        foreach (Direction direction in ItemRoomsByDirection.Keys)
        {
            var originalTable = ItemRoomsByDirection[direction];
            var newTable = originalTable;
            foreach (Room room in originalTable.Keys().ToList())
            {
                if (RoomMatchesIncludingLinked(room, removalCondition))
                {
                    newTable = (TableWeightedRandom<Room>?)newTable?.Subtract(room);
                }
            }
            if (newTable != originalTable)
            {
                if (newTable == null)
                {
                    directionsToRemove.Add(direction);
                }
                else
                {
                    ItemRoomsByDirection[direction] = newTable;
                }
            }
        }

        foreach (var dir in directionsToRemove)
        {
            ItemRoomsByDirection.Remove(dir);
        }

        foreach (var key in ItemRoomsByShape.Keys)
        {
            ItemRoomsByShape[key].RemoveAll(room => RoomMatchesIncludingLinked(room, removalCondition));
        }
    }

    private bool RoomMatchesIncludingLinked(Room room, Predicate<Room> match)
    {
        if (match(room)) { return true; }

        if (room.LinkedRoomName != null)
        {
            if (LinkedRooms.TryGetValue(room.LinkedRoomName, out var linked))
            {
                return match(linked);
            }
            else
            {
                throw new Exception($"Linked room \"{room.LinkedRoomName}\" is referenced but is not in LinkedRooms collection.");
            }
        }

        return false;
    }

    public Dictionary<RoomExitType, List<Room>> CategorizeNormalRoomExits(bool linkRooms = false)
    {
        Dictionary<RoomExitType, List<Room>> categorizedRooms = new Dictionary<RoomExitType, List<Room>>(NormalRooms.Count);
        foreach (Room room in NormalRooms)
        {
            var type = GetMergedExitType(room);
            if (!categorizedRooms.TryGetValue(type, out List<Room>? value))
            {
                value = new List<Room>(NormalRooms.Count);
                categorizedRooms[type] = value;
            }
            value.Add(room);
        }
        return categorizedRooms;
    }

    public RoomExitType GetMergedExitType(Room room)
    {
        var type = room.CategorizeExits();
        if (room.LinkedRoomName != null && LinkedRooms.TryGetValue(room.LinkedRoomName, out var linked))
        {
            type = type.Merge(linked.CategorizeExits());
        }
        return type;
    }

    public List<Room> GetNormalRoomsForExitType(RoomExitType exitType, bool linkRooms = false)
    {
        return NormalRooms.Where(room => GetMergedExitType(room) == exitType).ToList();
    }

    public void RefillNormalRoomsForExitType(RoomPool rooms, RoomExitType exitType)
    {
        var originalRooms = rooms.GetNormalRoomsForExitType(exitType);
        NormalRooms.AddRange(originalRooms);
    }
}
