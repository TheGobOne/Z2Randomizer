using System;
using System.Threading.Tasks;

namespace Z2Randomizer.RandomizerCore.Sidescroll.Palace;

using Z2Randomizer.RandomizerCore.Sidescroll.Room;

/// <summary>
/// Builds a Great Palace with all six bosses of palaces 1 to 6. Two hubs lead to three bosses each: one up,
/// one down and one to the right. Behind the boss to the right, a gate stays closed until all three are dead.
/// Dark Link and Thunderbird follow the second gate.
/// </summary>
/// <remarks>
/// Asm/Gauntlet.s and <see cref="ROM.BuildGauntletBossBank"/> make the bosses work, and make them harder,
/// in the Great Palace. Asm/GuardianDoor.s runs the gates.
/// The palace ends in the vanilla Dark Link room. Dark Link fights in <see cref="DarkLinkRoomName"/>, and the
/// last room only plays the ending. Without Thunderbird he fights in the last room, as in every other palace style.
/// </remarks>
internal class GauntletPalaceGenerator(PalaceRooms bundledRooms) : PalaceGenerator
{
    internal const string DarkLinkRoomName = "Gauntlet Dark Link";

    /// <summary>Whether the room holds a palace 1 to 6 boss in the Great Palace.</summary>
    internal static bool IsGauntletBossRoom(Room room) =>
        room.TargetPalaceNumber == 7 && room.Boss is >= Boss.HORSEHEAD and <= Boss.BARBA;

    internal override Task<Palace> GeneratePalace(RandomizerProperties props, RoomPool rooms, Random r, int roomCount, int palaceNumber, int attempt)
    {
        Palace palace = new(palaceNumber, props.ShufflePalaceItems);

        Room Add(string name)
        {
            Room room = new(bundledRooms.GetRoomByName(name) ?? throw new ImpossibleException($"Missing room {name}."));
            palace.AllRooms.Add(room);
            return room;
        }

        static void Stack(Room top, Room bottom)
        {
            top.Down = bottom;
            bottom.Up = top;
        }

        Room last;
        Room Append(string name)
        {
            Room next = Add(name);
            last.Right = next;
            next.Left = last;
            return last = next;
        }

        // GauntletGate in GuardianDoor.s counts the boss rooms in the order they are added here.
        void AppendHub(string above, string below, string right)
        {
            Room hub = Append("GP 4 way refill room");
            hub.Enemies = [5, 0x6C, 0x80, 0x51, 0x85]; // only the fairy and the red jar of this room
            // The elevator command is $F1 $5p. Its low nibble p sets the car's start height: Y = $98 - 8p.
            // p = 12 puts the car level with the upper floor, so Link can walk across the gap.
            byte[] sideView = (byte[])hub.SideView.Clone();
            int elevator = Array.IndexOf(sideView, (byte)0xF1);
            if (elevator < 0 || sideView[elevator + 1] != 0x50) { throw new ImpossibleException("The Gauntlet hub has no elevator at the expected place."); }
            sideView[elevator + 1] = 0x5C;
            hub.SideView = sideView;
            Stack(Add(above), hub);
            Stack(hub, Add(below));
            Append(right);
            Append("Gauntlet Gate");
        }

        palace.Entrance = Add("Vanilla GP Entrance");
        palace.Entrance.IsRoot = true;
        last = Add("Gauntlet Connector");
        Stack(palace.Entrance, last);
        AppendHub("Gauntlet Horsehead", "Gauntlet Helmethead", "Gauntlet Rebonack");
        AppendHub("Gauntlet Carock", "Gauntlet Gooma", "Gauntlet Barba");
        if (!props.RemoveTbird)
        {
            Append(DarkLinkRoomName);
            palace.TbirdRoom = Append("thunderbird 1");
        }
        palace.BossRoom = Append("Vanilla Dark Link Room");

        palace.IsValid = palace.AllReachable(props)
            ? true
            : throw new ImpossibleException("The gauntlet has a room Link cannot reach.");
        return Task.FromResult(palace);
    }
}
