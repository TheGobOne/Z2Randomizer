using NLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Z2Randomizer.RandomizerCore.Sidescroll.Palace;

using Z2Randomizer.RandomizerCore.Sidescroll.Room;

/// <summary>Builds a palace graph by assigning each room exit a random destination.</summary>
/// <remarks>
/// Each exit independently chooses a compatible destination, allowing
/// one-way links and multiple exits to lead to the same room. The
/// generator then redirects exits from reachable rooms to rooms the
/// entrance cannot reach, and undoes a redirect that cuts off more
/// rooms than it adds. It validates the resulting graph
/// with backtracking allowed. Selects special rooms and samples
/// normal rooms before assigning exits.
/// </remarks>
internal class ChaosPalaceGenerator : PalaceGenerator
{
    protected static readonly Logger logger = LogManager.GetCurrentClassLogger();

    private const int CONNECTION_ATTEMPT_LIMIT = 5000;
    private static int debug = 0;

    internal override async Task<Palace> GeneratePalace(RandomizerProperties props, RoomPool rooms, Random r, int roomCount, int palaceNumber, int attempt)
    {
        debug++;
        bool duplicateProtection = (props.NoDuplicateRooms || props.NoDuplicateRoomsBySideview) && AllowDuplicatePrevention(props, palaceNumber);
        RoomPool roomPool = new(rooms);
        Palace palace = new(palaceNumber, props.ShufflePalaceItems);
        var palaceGroup = PalaceGroupingExtension.FromNumber(palaceNumber);

        palace.Entrance = new(roomPool.Entrances.SampleByPriority(r)!)
        {
            IsRoot = true,
            // PalaceGroup = palaceGroup,
        };
        palace.AllRooms.Add(palace.Entrance);

        palace.BossRoom = new(roomPool.BossRooms.SampleByPriority(r)!);
        // palace.BossRoom.PalaceGroup = palaceGroup;
        palace.AllRooms.Add(palace.BossRoom);

        if (palace.Number < 7 && props.BossRoomsExitToPalace[palace.Number - 1])
        {
            palace.BossRoom.HasRightExit = true;
            palace.BossRoom.AdjustContinuingBossRoom();
        }

        palace.ItemRooms = [];
        if (palaceNumber < 7)
        {
            ItemRoomSelectionStrategy itemRoomSelector = new ByEntranceDirectionItemRoomSelectionStrategy();
            Room[] itemRooms = itemRoomSelector.SelectItemRooms(palace, roomPool, props.PalaceItemRoomCounts[palaceNumber - 1], duplicateProtection, r);
            if (itemRooms == null || itemRooms.Length != props.PalaceItemRoomCounts[palaceNumber - 1])
            {
                palace.IsValid = false;
                return palace;
            }
            foreach (Room itemRoom in itemRooms)
            {
                palace.ItemRooms.Add(itemRoom);
                palace.AllRooms.Add(itemRoom);

                if (itemRoom.LinkedRoomName != null)
                {
                    Room segmentedItemRoom1, segmentedItemRoom2;
                    segmentedItemRoom1 = itemRoom;
                    segmentedItemRoom2 = new(roomPool.LinkedRooms[segmentedItemRoom1.LinkedRoomName]);
                    segmentedItemRoom2.LinkedRoom = segmentedItemRoom1;
                    segmentedItemRoom1.LinkedRoom = segmentedItemRoom2;
                    palace.AllRooms.Add(segmentedItemRoom2);
                }
            }
        }

        if (palaceNumber == 7)
        {
            if (!props.RemoveTbird)
            {
                palace.TbirdRoom = new(roomPool.TbirdRooms.SampleByPriority(r)!);
                // palace.TbirdRoom.PalaceGroup = PalaceGrouping.PalaceGp;
                palace.AllRooms.Add(palace.TbirdRoom);
            }
        }

        while (palace.AllRooms.Count < roomCount && roomPool.NormalRooms.Count > 0)
        {
            await Task.Yield();
            Room newRoom = new(roomPool.NormalRooms.SampleByPriority(r)!);
            palace.AllRooms.Add(newRoom);
            if (duplicateProtection) { roomPool.RemoveDuplicates(props, newRoom); }
        }

        Dictionary<Room, RoomExitType> roomExits = [];
        foreach (Room room in palace.AllRooms)
        {
            roomExits.Add(room, room.CategorizeExits());
        }
        List<Room> canEnterGoingUp = roomExits.Where(i => i.Value.ContainsDown() && i.Key.ElevatorScreen >= 0).Select(i => i.Key).ToList();
        List<Room> canEnterGoingDown = roomExits.Where(i => i.Value.ContainsUp()).Select(i => i.Key).ToList();
        List<Room> canEnterGoingLeft = roomExits.Where(i => i.Value.ContainsRight()).Select(i => i.Key).ToList();
        List<Room> canEnterGoingRight = roomExits.Where(i => i.Value.ContainsLeft()).Select(i => i.Key).ToList();
        List<Room> canDropInto = roomExits.Where(i => i.Key.IsDropZone).Select(i => i.Key).ToList();

        //int connectionAttempt = 0;
        foreach (Room room in palace.AllRooms)
        {
            if (room.HasLeftExit)
            {
                room.Left = canEnterGoingLeft.Sample(r);
                if (room.Left == null)
                {
                    palace.IsValid = false;
                    return palace;
                }
            }
            if (room.HasRightExit)
            {
                room.Right = canEnterGoingRight.Sample(r);
                if (room.Right == null)
                {
                    palace.IsValid = false;
                    return palace;
                }
            }
            if (room.HasUpExit)
            {
                room.Up = canEnterGoingUp.Sample(r);
                if (room.Up == null)
                {
                    palace.IsValid = false;
                    return palace;
                }
            }
            if (room.HasDownExit)
            {
                if (room.HasDrop)
                {
                    room.Down = canDropInto.Sample(r);
                }
                else
                {
                    room.Down = canEnterGoingDown.Sample(r);
                }
                if (room.Down == null)
                {
                    palace.IsValid = false;
                    return palace;
                }
            }
        }
        // Bosses are ignored here: one broken boss rule would make every other room count as unreachable.
        // AllReachable applies the boss rules at the end.
        HashSet<Room> reachableRooms = [.. palace.GetReachableRooms(ignoreBosses: true)];
        int connectionCount = 0;
        while (reachableRooms.Count < palace.AllRooms.Count && connectionCount++ < CONNECTION_ATTEMPT_LIMIT)
        {
            await Task.Yield();
            Room from = reachableRooms.ToList().Sample(r)!;
            Room to = palace.AllRooms.Where(room => !reachableRooms.Contains(room)).ToList().Sample(r)!;
            var (left, right, up, down) = (from.Left, from.Right, from.Up, from.Down);
            if (!from.ConnectRandomly(to, r)) { continue; }

            HashSet<Room> nowReachable = [.. palace.GetReachableRooms(ignoreBosses: true)];
            if (nowReachable.Count >= reachableRooms.Count)
            {
                reachableRooms = nowReachable;
            }
            else
            {
                // The old exit was the only way to some other rooms
                (from.Left, from.Right, from.Up, from.Down) = (left, right, up, down);
            }
        }

        //Chaos palaces do not check for inescapable drops. They are inherently insane and not remotely beginner-friendly.
        palace.IsValid = palace.AllReachable(
            props,
            allowBacktracking: true,
            allowMiniBossEnterGoingLeft: true,
            allowFinalBossEnterGoingLeft: false);
        return palace;
    }
}
