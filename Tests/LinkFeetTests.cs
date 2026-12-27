using System.Reflection;
using Desktop.Common;
using Z2Randomizer.RandomizerCore;

namespace Z2Randomizer.Tests;

[TestClass]
public class LinkFeetTests
{
    [TestMethod]
    public async Task ExitTurnsLinkTowardTheSideHeLeftThroughButNotFairy()
    {
        var rom = new ROM(new byte[VanillaRom.Size], true);
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug), null!, null) { ROMData = rom };
        var engine = (js65.Assembler)typeof(Hyrule).GetMethod("CreateAssemblyEngine", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(hyrule, [true])!;
        // This patch hooks the exit code right before, so apply both.
        rom.FixSideviewTransitions(engine);
        rom.PreventLinkFeet(engine);

        var result = await rom.ApplyAsm(engine);

        Assert.IsTrue(result.success, string.Join("\n", result.messages));
        byte[] Bank7(int address, int length) => result.romdata.AsSpan(0x1C010 + address - 0xC000, length).ToArray();
        // $E177 is the page change for left exits, and $E17D is the rest of the vanilla exit code.
        var hook = Bank7(0xE177, 8);
        Assert.AreEqual(0x20, hook[2]); // jsr
        Assert.AreEqual(0xEA, hook[5]); // nop
        CollectionAssert.AreEqual(new byte[] { 0, 0 }, hook[..2]);
        CollectionAssert.AreEqual(new byte[] { 0, 0 }, hook[6..]);
        CollectionAssert.AreEqual(new byte[]
        {
            0xA5, 0x13,       // lda FairyState
            0xD0, 0x0A,       // bne to the lda #$00: Fairy keeps the direction the player holds
            0xA5, 0xC8,       // lda LinkOffscreenBits
            0x29, 0x04,       // and #$04
            0x4A, 0x4A,       // lsr, lsr
            0x69, 0x01,       // adc #$01
            0x85, 0x5F,       // sta LinkFacingDirection
            0xA9, 0x00,       // lda #$00
            0x85, 0x13,       // sta FairyState
            0x60,             // rts
        }, Bank7(hook[3] | hook[4] << 8, 19));
    }

    [TestMethod]
    public async Task ALeftExitEntersAOnePageRoomOfTheGreatPalaceFromTheRight()
    {
        var rom = new ROM(new byte[VanillaRom.Size], true);
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug), null!, null) { ROMData = rom };
        var engine = (js65.Assembler)typeof(Hyrule).GetMethod("CreateAssemblyEngine", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(hyrule, [true])!;
        rom.FixSideviewTransitions(engine, onePageRooms: true);

        var result = await rom.ApplyAsm(engine);

        Assert.IsTrue(result.success, string.Join("\n", result.messages));
        byte[] Bank7(int address, int length) => result.romdata.AsSpan(0x1C010 + address - 0xC000, length).ToArray();
        var hook = Bank7(0xCFC2, 5);
        CollectionAssert.AreEqual(new byte[] { 0x29, 0x03, 0x20 }, hook[..3]); // and #$03 (the entry page), jsr
        CollectionAssert.AreEqual(new byte[]
        {
            0xD0, 0x10,       // bne to the lda #$01: a later page is always entered from the right
            0xAE, 0x07, 0x07, // ldx WorldNumber
            0xE0, 0x05,       // cpx #$05
            0xD0, 0x0B,       // bne to the sta with A = 0: not the Great Palace
            0x98,             // tya
            0x29, 0x03,       // and #$03
            0xF0, 0x04,       // beq to the lda #$01: exit slot 0 is the left exit
            0xA9, 0x00,       // lda #$00
            0xF0, 0x02,       // beq to the sta
            0xA9, 0x01,       // lda #$01
            0x8D, 0x01, 0x07, // sta EntryFacing
            0x60,             // rts
        }, Bank7(hook[3] | hook[4] << 8, 24));
    }
}
