using System;
using System.Threading.Tasks;

namespace Z2Randomizer.RandomizerCore.Sidescroll.Palace;

using Z2Randomizer.RandomizerCore.Sidescroll.Room;

/// <summary>
/// Builds a Great Palace with all six bosses of palaces 1 to 6. The entrance leads down to a center hub with a hub on
/// each side. Each side hub leads to three bosses: one up, one down and one at the far end. Below the center hub, a gate
/// stays closed until all six are dead. Dark Link and Thunderbird follow the gate.
/// </summary>
/// <remarks>
/// Asm/Gauntlet.s and <see cref="ROM.BuildGauntletBossBank"/> make the bosses work, and make them harder,
/// in the Great Palace. Asm/GuardianDoor.s runs the gate.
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

        static void Join(Room left, Room right)
        {
            left.Right = right;
            right.Left = left;
        }

        Room AddHub(string hubName, string above, string below)
        {
            Room hub = Add(hubName);
            Stack(Add(above), hub);
            Stack(hub, Add(below));
            return hub;
        }

        Room center = AddHub("Gauntlet Center Hub", "Vanilla GP Entrance", "Gauntlet Gate");
        palace.Entrance = center.Up!;
        palace.Entrance.IsRoot = true;

        Room leftHub = AddHub("Gauntlet Hub", "Gauntlet Horsehead", "Gauntlet Helmethead");
        Join(Add("Gauntlet Rebonack"), leftHub);
        Join(leftHub, center);

        Room rightHub = AddHub("Gauntlet Hub", "Gauntlet Carock", "Gauntlet Gooma");
        Join(center, rightHub);
        Join(rightHub, Add("Gauntlet Barba"));

        palace.BossRoom = Add("Vanilla Dark Link Room");
        if (props.RemoveTbird)
        {
            Join(center.Down!, palace.BossRoom);
        }
        else
        {
            Room darkLink = Add(DarkLinkRoomName);
            palace.TbirdRoom = Add("thunderbird 1");
            Join(center.Down!, darkLink);
            Join(darkLink, palace.TbirdRoom);
            Join(palace.TbirdRoom, palace.BossRoom);
        }

        palace.IsValid = palace.AllReachable(props, allowMiniBossEnterGoingLeft: true)
            ? true
            : throw new ImpossibleException("The gauntlet has a room Link cannot reach.");
        return Task.FromResult(palace);
    }
}
