// Compares each palace room's layout with the requirements listed in its room file.
// Usage: RoomCheck <vanilla ROM> <PalaceRooms.json> [room name...]
// shortcut: Link is treated as if he can fly. A block or door that stops him is a real
// obstacle, but a missing JUMP, FAIRY or DASH is never found. Add gravity to find those.
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Sidescroll;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;
using static Z2Randomizer.RandomizerCore.RequirementType;

SelfTest();

var rom = new VanillaRoomData(File.ReadAllBytes(args[0]));
var inputs = new List<RoomValidationInput>();
var diagnostics = new List<RoomDiagnostic>();
RoomFileReader.Read([(args[1], File.ReadAllText(args[1]))], inputs, diagnostics, rom);
foreach (var d in diagnostics.Where(d => d.Severity == RoomDiagnosticSeverity.Error)) { Console.WriteLine($"NOT READ: {d}"); }

var byName = inputs.GroupBy(i => i.Room.Name).ToDictionary(g => g.Key, g => g.First().Room);
var wanted = args[2..];
foreach (var name in wanted.Where(name => !byName.ContainsKey(name))) { Console.WriteLine($"No room is named \"{name}\"."); }

int agree = 0, missed = 0, extra = 0, unclear = 0;
bool mirrored = false; // checking the mirrored copy of a room
var leads = new SortedDictionary<string, List<string>>();
foreach (var room in inputs.Select(i => i.Room))
{
    if (wanted.Length > 0 && !wanted.Contains(room.Name)) { continue; }
    Room primary = !room.Enabled && room.LinkedRoomName is { } link && byName.TryGetValue(link, out var linked) ? linked : room;
    try
    {
        var layout = primary.TargetPalaceNumber == 7
            ? Layout.Read<GreatPalaceObject>(primary) : Layout.Read<PalaceObject>(primary);
        if (wanted.Length > 0) { Show(room, layout); }
        if (primary.LockedDoors() > 1) { Lead("DOOR: the randomizer counts more doors than the game shows (one)", $"{room.Name}: {primary.LockedDoors()}"); }
        if (primary.LockedDoors() > 0) { CheckDoor(room, layout); } // 0 in guardian rooms, where the guardian opens the door
        CheckBlocks(room, layout);
        CheckRoutes(room);
        if (room == primary && room.Enabled && room.CanBeMirrored() && NamesSide(room)) { CheckMirrored(room, primary.LockedDoors() > 0); }
    }
    catch (Exception e) when (e is ArgumentException or NotImplementedException or IndexOutOfRangeException)
    {
        Console.WriteLine($"SKIPPED {room.Name}: {e.Message}");
    }
}

foreach (var (kind, lines) in leads)
{
    Console.WriteLine($"\n{kind} ({lines.Count})");
    foreach (var line in lines) { Console.WriteLine("  " + line); }
}
Console.WriteLine($"\nGLOVE and stabs, room by room: {agree} agree, {missed} listed but not seen, {extra} seen but not listed, {unclear} unclear.");

void Lead(string kind, string line)
{
    kind = mirrored ? "MIRRORED COPY, " + kind : kind;
    if (!leads.TryGetValue(kind, out var lines)) { leads[kind] = lines = []; }
    lines.Add(line);
}

// Every pair of exits, compared with what the key solver asks: does this trip cost a key?
void CheckDoor(Room room, Layout layout)
{
    List<string> free = [], locked = [];
    foreach (var (from, to) in Trips(room))
    {
        bool open = layout.CanReach(room, from, to, [GLOVE, UPSTAB, DOWNSTAB]);
        if (!open && !layout.CanReach(room, from, to, [KEY, GLOVE, UPSTAB, DOWNSTAB])) { continue; }
        // The key solver never runs in the Great Palace, so a locked door there must be an ordinary requirement.
        bool costsKey = room.TargetPalaceNumber == 7
            ? !room.LinkRequirements.AreSatisfiedBy([.. RequirementTypeExtensions.ALL.Except([KEY, MAGIC_KEY, FAIRY])], RequirementTarget.EXIT, from, to)
            : room.LinkRequirements.ExitRequiresKey(from, to);
        if (open && costsKey) { free.Add($"{from}->{to}"); }
        if (!open && !costsKey) { locked.Add($"{from}->{to}"); }
    }
    string where = $"{room.Name} (door at column {string.Join(", ", layout.Doors.Select(d => d.X))})";
    if (free.Count > 0) { Lead("DOOR: the file asks for a key, but the door is not in the way", $"{where}: {string.Join(", ", free)}"); }
    if (locked.Count > 0) { Lead("DOOR: the door is in the way, but the file asks for no key", $"{where}: {string.Join(", ", locked)}"); }
}

// Takes one or more of GLOVE, UPSTAB, DOWNSTAB away and asks both the layout and the file whether the trip still works.
void CheckBlocks(Room room, Layout layout)
{
    RequirementType[] tools = [GLOVE, UPSTAB, DOWNSTAB];
    var seen = new HashSet<RequirementType>();
    bool allClear = true;
    foreach (var (from, to) in Trips(room))
    {
        if (!layout.CanReach(room, from, to, [KEY, .. tools])) { allClear = false; continue; }
        Compare($"{from}->{to}", have => layout.CanReach(room, from, to, have),
            have => room.LinkRequirements.AreSatisfiedBy(have, RequirementTarget.EXIT, from, to));
    }
    foreach (var item in layout.Items)
    {
        // A minor item can be turned into a small key, so it needs the KEY entries too.
        bool isKey = item.IsItem(Collectable.KEY) || item.IsMinorItem() && !room.HasTag("NoKeyTransform") && room.Boss == Boss.NONE;
        if (!isKey && !room.HasItem) { continue; }
        var target = isKey ? RequirementTarget.KEY : RequirementTarget.ITEM;
        foreach (var from in Entries(room))
        {
            var spot = (item.AbsX, item.Y);
            if (!layout.CanReach(room, from, spot, [KEY, .. tools])) { continue; }
            Compare($"{from}->{item.Extra} at column {item.AbsX}", have => layout.CanReach(room, from, spot, have),
                have => room.LinkRequirements.AreSatisfiedBy(have, target, from));
        }
    }
    if (mirrored) { return; }
    var listed = tools.Where(room.LinkRequirements.Contains).ToHashSet();
    if (listed.Count == 0 && seen.Count == 0) { return; }
    if (listed.SetEquals(seen)) { agree++; }
    else if (!allClear) { unclear++; }
    else if (seen.IsProperSubsetOf(listed))
    {
        missed++;
        Lead("LISTED: the file asks for tools that a flying Link does not need (pit, height, or too strict)", $"{room.Name}: {string.Join(" and ", listed.Except(seen))}");
    }
    else { extra++; }

    void Compare(string trip, Func<RequirementType[], bool> layoutAllows, Func<RequirementType[], bool> fileAllows)
    {
        var everythingElse = RequirementTypeExtensions.ALL.Except([.. tools, FAIRY]).ToArray();
        var needed = tools.Where(tool => !layoutAllows([KEY, .. tools.Where(t => t != tool)])).ToList();
        seen.UnionWith(needed);
        var gaps = needed.Where(tool => fileAllows([.. everythingElse, .. tools.Where(t => t != tool)])).ToList();
        if (gaps.Count > 0) { Lead("BLOCKS: blocks are in the way, but the file does not ask for the tool", $"{room.Name}: {trip} needs {string.Join(" and ", gaps)}"); }
    }
}

// A route that names an exit the room does not have never matches.
void CheckRoutes(Room room)
{
    var routes = room.LinkRequirements.ComplexRequirements.SelectMany(c => c.Routes ?? []).ToList();
    var absent = routes.SelectMany(r => r.From ?? []).Except(Entries(room)).Union(routes.SelectMany(r => r.To ?? []).Except(Exits(room))).ToList();
    if (absent.Count > 0) { Lead("ROUTE: names an exit that the room does not have", $"{room.Name}: {string.Join(", ", absent)}"); }
}

static bool NamesSide(Room room) => room.LinkRequirements.ComplexRequirements.SelectMany(c => c.Routes ?? [])
    .Any(r => (r.From ?? []).Concat(r.To ?? []).Any(d => d is Direction.EAST or Direction.WEST));

// Room.Mirror swaps the exits but copies the requirements unchanged, so check the copy too. The types are the ones that Mirror palaces use.
void CheckMirrored(Room room, bool hasDoor)
{
    mirrored = true;
    Room copy = room.Mirror<PalaceObject, Z2Randomizer.RandomizerCore.Enemy.EnemiesPalace125>();
    var layout = copy.TargetPalaceNumber == 7 ? Layout.Read<GreatPalaceObject>(copy) : Layout.Read<PalaceObject>(copy);
    if (hasDoor) { CheckDoor(copy, layout); }
    CheckBlocks(copy, layout);
    mirrored = false;
}

static IEnumerable<Direction> Exits(Room room) => Enum.GetValues<Direction>().Where(room.HasExitInDirection);
static IEnumerable<Direction> Entries(Room room) => Exits(room).Concat(room.IsDropZone ? [Direction.NORTH] : []).Distinct();
static IEnumerable<(Direction From, Direction To)> Trips(Room room) =>
    Entries(room).SelectMany(from => Exits(room).Where(to => to != from).Select(to => (from, to)));

static void Show(Room room, Layout layout)
{
    Console.WriteLine($"\n{room.Name}  exits: {string.Join(", ", Exits(room))}{(room.HasDrop ? " (pit)" : "")}{(room.IsDropZone ? "  drop zone" : "")}"
        + $"\nrequirements: {room.LinkRequirements}");
    for (int y = 0; y < Layout.Height; y++)
    {
        for (int x = 0; x < layout.Width; x++)
        {
            Console.Write(layout.Items.Any(i => i.AbsX == x && i.Y == y) ? (layout.Items.First(i => i.AbsX == x && i.Y == y).IsItem(Collectable.KEY) ? 'k' : 'i')
                : layout.Doors.Any(d => d.X == x && y >= d.Y && y < d.Y + 3) ? 'D'
                : layout.Breakable[x, y] ? 'G' : layout.Solid[x, y] ? '#'
                : layout.Elevators.Any(e => x == e || x == e + 1) ? 'e' : '.');
        }
        Console.WriteLine();
    }
}

// Small hand-made rooms with known answers. Runs every time, needs no ROM.
static void SelfTest()
{
    string[] wall = ["#####", "#####", "..G..", "..G..", "#####"];
    string[] floor = ["#####", "#...#", "#...#", "#GGG#", "#...#", "#...#"];
    string[] door = ["#####", "#####", "..D..", "..D..", "#####"];
    Check(!Try(wall, (0, 2), (4, 2)) && Try(wall, (0, 2), (4, 2), GLOVE), "a block wall needs only the glove");
    Check(!Try(floor, (1, 1), (1, 4), GLOVE, UPSTAB) && Try(floor, (1, 1), (1, 4), GLOVE, DOWNSTAB), "going down through blocks needs downstab");
    Check(!Try(floor, (1, 4), (1, 1), GLOVE, DOWNSTAB) && Try(floor, (1, 4), (1, 1), GLOVE, UPSTAB), "going up through blocks needs upstab");
    Check(!Try(door, (0, 2), (4, 2), GLOVE) && Try(door, (0, 2), (4, 2), KEY), "a locked door needs a key");

    static bool Try(string[] rows, (int X, int Y) from, (int X, int Y) to, params RequirementType[] have) =>
        Layout.Flood(rows[0].Length, rows.Length, (x, y) => rows[y][x] == '#' || rows[y][x] == 'D' && !have.Contains(KEY),
            (x, y) => rows[y][x] == 'G', [from], have).Contains(to);
    static void Check(bool ok, string what) { if (!ok) { throw new Exception($"Self test failed: {what}."); } }
}

sealed record Layout(int Width, bool[,] Solid, bool[,] Breakable, List<(int X, int Y)> Doors,
    List<SideviewMapCommand> Items, List<int> Elevators)
{
    public const int Height = 13;

    public static Layout Read<T>(Room room) where T : struct, Enum
    {
        var view = new SideviewEditable<T>(room.SideView);
        var solid = view.CreateSolidGrid();
        int width = solid.GetLength(0);
        var breakable = new bool[width, Height];
        foreach (var c in view.Commands.Where(c => c.IsSolid || c.IsPit)) // the last object drawn wins, as in CreateSolidGrid
        {
            for (int x = c.AbsX; x < Math.Min(width, c.AbsX + c.Width); x++)
            {
                for (int y = c.Y; y < Math.Min(Height, c.Y + c.Height); y++) { breakable[x, y] = c.IsBreakable; }
            }
        }
        return new(width, solid, breakable,
            [.. view.Commands.Where(c => c.IsLockedDoor()).TakeLast(1).Where(c => room.GetItemBit(c.Page)).Select(c => (c.AbsX, c.Y))], // the game keeps the last door only
            [.. view.Commands.Where(c => c.IsItem() && room.GetItemBit(c.Page))],
            [.. view.Commands.Where(c => c.IsElevator()).Select(c => c.AbsX)]);
    }

    public bool CanReach(Room room, Direction from, Direction to, RequirementType[] have)
    {
        var reached = Reach(room, from, have);
        return Spots(room, to, leaving: true).Any(reached.Contains);
    }

    public bool CanReach(Room room, Direction from, (int X, int Y) item, RequirementType[] have)
    {
        var reached = Reach(room, from, have);
        return Enumerable.Range(item.X - 1, 3).Any(x => reached.Contains((x, item.Y)) || reached.Contains((x, item.Y - 1)));
    }

    HashSet<(int X, int Y)> Reach(Room room, Direction from, RequirementType[] have) => Flood(Width, Height,
        (x, y) => Solid[x, y] && !Breakable[x, y] || !have.Contains(KEY) && Doors.Any(d => d.X == x && y >= d.Y && y < d.Y + 3),
        (x, y) => Breakable[x, y], Spots(room, from, leaving: false), have);

    // Where Link's head can be when he uses an exit. He is one column wide and two rows high.
    IEnumerable<(int X, int Y)> Spots(Room room, Direction exit, bool leaving)
    {
        var shaft = Elevators.SelectMany(x => new[] { x, x + 1 });
        return exit switch
        {
            Direction.WEST => Enumerable.Range(0, Height - 1).Select(y => (0, y)),
            Direction.EAST => Enumerable.Range(0, Height - 1).Select(y => (Width - 1, y)),
            Direction.NORTH => (room.IsDropZone && !leaving ? Enumerable.Range(16, 32) : shaft).Where(x => x < Width).Select(x => (x, 0)),
            _ => (room.HasDrop && leaving ? Enumerable.Range(0, Width) : shaft).Where(x => x < Width).Select(x => (x, Height - 2)),
        };
    }

    /// Every place Link's head can get to. Sideways he can break blocks with the glove, upwards also needs upstab, downwards downstab.
    public static HashSet<(int X, int Y)> Flood(int width, int height, Func<int, int, bool> wall, Func<int, int, bool> block,
        IEnumerable<(int X, int Y)> starts, RequirementType[] have)
    {
        bool Fits(int x, int y) => x >= 0 && x < width && y >= 0 && y + 1 < height && !wall(x, y) && !wall(x, y + 1);
        bool glove = have.Contains(GLOVE), up = glove && have.Contains(UPSTAB), down = glove && have.Contains(DOWNSTAB);
        var reached = starts.Where(s => Fits(s.X, s.Y) && !block(s.X, s.Y) && !block(s.X, s.Y + 1)).ToHashSet();
        var todo = new Queue<(int X, int Y)>(reached);
        while (todo.TryDequeue(out var p))
        {
            foreach (var (dx, dy, canBreak) in new[] { (-1, 0, glove), (1, 0, glove), (0, -1, up), (0, 1, down) })
            {
                int x = p.X + dx, y = p.Y + dy;
                if (!Fits(x, y)) { continue; }
                bool blocked = dy == 0 ? block(x, y) || block(x, y + 1) : block(x, dy < 0 ? y : y + 1);
                if ((canBreak || !blocked) && reached.Add((x, y))) { todo.Enqueue((x, y)); }
            }
        }
        return reached;
    }
}
