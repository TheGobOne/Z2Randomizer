using CrossPlatformUI.Presets;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Sidescroll;

namespace Z2Randomizer.Tests;

/// <summary>
/// The game's fireball routine at bank 4 $9BE5 drops the shot when Link is closer than $14 pixels. Barba, Helmethead's
/// flying heads and the energy ball shooters use it. The hook in Asm/Bosses.s gives them the nearest aim instead, so Link cannot stop the shots by standing close.
/// The routine also drops a shot when the enemy does not face Link, so a flying head now turns to Link first.
/// </summary>
[TestClass]
public class FireballAimTests
{
    private const int Bank4 = 0x10010;
    private const int Hook = 0x9C06;

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [Timeout(60000)]
    [DataRow(false)]
    [DataRow(true)]
    public async Task ShotAtACloseLinkIsNotDropped(bool gauntlet)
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
            CollectionAssert.AreEqual(new byte[] { 0x4A, 0x4A, 0x4A, 0xC9, 0x08, 0xB0, 0x2F }, hook[3..]); // the game's last 3 lsr, then the cmp #$08 and bcs that drop the shot
            CollectionAssert.AreEqual(new byte[]
            {
                0xE9, 0x14,       // sbc #$14, as in the original game
                0xB0, 0x02,       // bcs to the lsr: Link is far enough away
                0xA9, 0x00,       // lda #$00: the nearest aim
                0x4A,             // lsr
                0x60,             // rts
            }, At(hook[1] | hook[2] << 8, 8));

            // A flying head turns to Link before its shot. Barba keeps the game's call, so he still drops a shot when he faces away.
            var head = At(0xBD6F, 3);
            Assert.AreEqual(0x20, head[0]); // jsr
            CollectionAssert.AreEqual(new byte[]
            {
                0x18,             // clc
                0x20, 0x91, 0xDC, // jsr $dc91: face Link
                0x4C, 0xE5, 0x9B, // jmp $9be5: the game's fireball routine
            }, At(head[1] | head[2] << 8, 7));
            CollectionAssert.AreEqual(new byte[] { 0x20, 0xE5, 0x9B }, At(0xB195, 3));
        }
    }
}
