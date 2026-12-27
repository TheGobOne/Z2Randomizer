using CrossPlatformUI.Presets;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Sidescroll;

namespace Z2Randomizer.Tests;

/// <summary>
/// The game's fireball routine at bank 4 $9BE5 drops the shot when Link is closer than $14 pixels. Barba's hook (Asm/Bosses.s)
/// gives him the nearest aim instead, so Link cannot stop his fireballs by standing at the edge of his pit.
/// The flying heads of Helmethead share the routine and keep the original check.
/// </summary>
[TestClass]
public class BarbaFireTests
{
    private const int Bank4 = 0x10010;
    private const int Hook = 0x9C06;

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [Timeout(60000)]
    [DataRow(false)]
    [DataRow(true)]
    public async Task OnlyBarbaAimsAtACloseLink(bool gauntlet)
    {
        var config = VanillaRomTestInputs.ClonePreset(nameof(StandardPreset));
        config.Seed = "1";
        if (gauntlet)
        {
            config.RoomPoolOption = RoomPoolOption.V5_0;
            config.NormalPalaceStyle = PalaceStyle.RANDOM_WALK;
            config.GpStyle = PalaceStyle.GAUNTLET;
        }

        var (_, rom) = await VanillaRomTestInputs.Generate(config);

        // The Gauntlet runs its bosses from a copy of bank 4, so check both.
        foreach (int bank in gauntlet ? new[] { Bank4, ROM.PrgRomOffs + ROM.GauntletRomBanks[0] * 0x2000 } : new[] { Bank4 })
        {
            byte[] At(int address, int length) => rom.AsSpan(bank + address - 0x8000, length).ToArray();
            var hook = At(Hook, 10);
            Assert.AreEqual(0x20, hook[0]); // jsr to the routine below
            CollectionAssert.AreEqual(new byte[] { 0xEA, 0xEA, 0xEA, 0xC9, 0x08, 0xB0, 0x2F }, hook[3..]); // 3 nop, then the cmp #$08 and bcs that drop the shot
            CollectionAssert.AreEqual(new byte[]
            {
                0xE9, 0x14,       // sbc #$14, as in the original game
                0xB0, 0x0A,       // bcs to the shifts: Link is far enough away
                0x48,             // pha
                0xB5, 0xA1,       // lda EnemyType,x
                0xC9, 0x22,       // cmp #$22: carry is clear only for Barba. The flying heads are $22
                0x68,             // pla, which keeps the carry
                0xB0, 0x02,       // bcs to the shifts: a flying head keeps the original check
                0xA9, 0x00,       // lda #$00: Barba uses the nearest aim
                0x4A, 0x4A, 0x4A, 0x4A, // lsr x4
                0x60,             // rts
            }, At(hook[1] | hook[2] << 8, 19));
        }
    }
}
