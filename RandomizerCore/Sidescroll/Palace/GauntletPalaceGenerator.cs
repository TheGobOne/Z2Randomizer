using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Z2Randomizer.RandomizerCore.Sidescroll.Palace;

using Z2Randomizer.RandomizerCore.Sidescroll.Room;

/// <summary>
/// Builds a Great Palace that is one straight line: the entrance, each boss in
/// <see cref="BossRoomNames"/>, Thunderbird, then Dark Link.
/// </summary>
/// <remarks>
/// The bosses come from palaces 1 to 6. Asm/Gauntlet.s and <see cref="ROM.BuildGauntletBossBank"/>
/// make them work, and make them harder, in the Great Palace.
/// </remarks>
internal class GauntletPalaceGenerator(PalaceRooms bundledRooms) : PalaceGenerator
{
    /// <summary>The bosses in the order of their palaces.</summary>
    internal static readonly string[] BossRoomNames =
    [
        "Gauntlet Horsehead", "Gauntlet Helmethead", "Gauntlet Rebonack",
        "Gauntlet Carock", "Gauntlet Gooma", "Gauntlet Barba",
    ];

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

        palace.Entrance = Add("Vanilla GP Entrance");
        palace.Entrance.IsRoot = true;
        Room last = Add("Gauntlet Connector");
        palace.Entrance.Down = last;
        last.Up = palace.Entrance;

        void Append(Room next)
        {
            last.Right = next;
            next.Left = last;
            last = next;
        }

        foreach (string name in BossRoomNames) { Append(Add(name)); }
        if (!props.RemoveTbird)
        {
            palace.TbirdRoom = Add("thunderbird 1");
            Append(palace.TbirdRoom);
        }
        palace.BossRoom = Add("Vanilla Dark Link Room");
        Append(palace.BossRoom);

        palace.IsValid = palace.AllReachable(props)
            ? true
            : throw new ImpossibleException("The gauntlet has a room Link cannot reach.");
        return Task.FromResult(palace);
    }
}
