using System.Text;
using System.Text.Json;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Sidescroll;
using Z2Randomizer.RandomizerCore.Sidescroll.Palace;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;

var vanillaRoomData = new VanillaRoomData(File.ReadAllBytes(args[0]));
StringBuilder sb = new StringBuilder("[");
foreach (var palaceGroup in Enum.GetValues<PalaceGrouping>())
{
    for (byte map = 0; map <= VanillaRoomData.LastMap; map++)
    {
        byte[] sideView;
        byte[] enemies;
        try
        {
            sideView = vanillaRoomData.ReadSideview(palaceGroup, map);
            enemies = vanillaRoomData.ReadEnemies(palaceGroup, map);
        }
        catch (FormatException exception)
        {
            Console.WriteLine($"Skipping {palaceGroup} map {map}. {exception.Message}");
            continue;
        }

        bool hasItem = false;
        try
        {
            SideviewEditable<PalaceObject> sideviewEditable = new(sideView);
            hasItem = sideviewEditable.HasItem();
        }
        catch (Exception)
        {
            Console.WriteLine("Malformed room breaks parsing. Group: " + palaceGroup + " Map: " + map);
        }

        var room = new Room
        {
            ItemPresenceBits = [vanillaRoomData.ReadItemBits(palaceGroup, map)],
            Connections = vanillaRoomData.ReadConnections(palaceGroup, map),
            Enabled = true,
            Enemies = enemies,
            Group = RoomGroup.V5_0,
            Author = "",
            IsBossRoom = false,
            HasDrop = false,
            HasItem = hasItem,
            TargetPalaceNumber = palaceGroup == PalaceGrouping.PalaceGp ? 7 : null,
            LinkedRoomName = null,
            IsDropZone = false,
            IsEntrance = false,
            Name = "",
            SideView = sideView,
        };
        sb.Append(room.Serialize() + ",");
    }
}
sb[sb.Length - 1] = ']';
using var rooms = JsonDocument.Parse(sb.ToString());
using var file = File.Create("Rooms.dump");
using var writer = new Utf8JsonWriter(file, new() { Indented = true });
rooms.WriteTo(writer);
