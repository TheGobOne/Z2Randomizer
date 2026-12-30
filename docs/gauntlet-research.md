# Gauntlet Great Palace: research note

Goal: a Great Palace style with Horsehead, Helmethead, Rebonack, Carock, Gooma and Barba, all harder,
followed by Dark Link and Thunderbird. The harder bosses must appear only in the gauntlet.

Result: it works in the Great Palace. Mapping a private bank copy, only in gauntlet boss rooms, solves both the
cross-bank problem and the gauntlet-only rule.

Status: all six bosses are built and were fought in Mesen. "Simulated" means the vanilla ROM's own code was run in a 6502 simulator (py65) with the boss and Link held at a
fixed distance.

## Layout

```
                Entrance
                   |
   Horsehead       |       Carock
       |           |          |
Rebonack - Hub - Center - Hub - Barba
       |           |          |
   Helmethead      |        Gooma
                   |
                  Gate - Dark Link - Thunderbird - ending
```

- The center and both hubs are the room "Gauntlet Hub": one screen, a level floor, a red jar in the dragon head and a
  fairy opposite it. `FairyInit` centers her to the pixel. The floor is at row 10, because an elevator car stops
  there without an offset. The walls of the shaft keep Link from stepping off the car above the floor and falling down
  the shaft.
- Vanilla puts Link on the left side of a room when its entry page is 0. In a one-screen room both sides are page 0, so
  `FixSideviewTransitions` also looks at the exit: a left exit in the Great Palace enters page 0 from the right.
- The gate is a blue door, in a one-screen room with its own fairy and red jar and a statue of Thunderbird. It opens
  when all six bosses are dead. Keys, the Magic Key and Fairy do not open it.
- With Remove Thunderbird, the gate leads to the normal Dark Link room, with the fight and the ending.

## Gates

The gate is a guardian door (`GuardianDoor.s`) with table id `$40 + n`. It opens when the n rooms of `GauntletMaps`
are cleared. The door code tests each boss room's item bit for page 1, where the boss is. In the bit table at `$06C0`,
that bit clears when Link gets the boss's drop, which is also when the screen unlocks. Page 0's bit is no use: only
Carock, Rebonack and Barba clear it, when they die. The bits survive death and game over.

The gate shares its only screen with the jar and the fairy, and taking either one clears that screen's bit. So the gate
keeps its own state in the bit of page 3, which its room does not have (`CheckDoorBit`, `GATE_PAGE`). A guardian door
opens only where the player can see it. That range ends at screen column `$F0`, because in a one-screen room the camera
never brings the door closer.

## Dark Link before Thunderbird

Dark Link's code counts its steps in `$63`: 0 waits for Link, 1 to 3 are the fight, 4 is his end, 5 to 7 are the Triforce
scene, and the last step sets `GameEvent` (`$076C`) to 3, which ends the game. `Gauntlet.s` changes two entries of the
step table at `$97CE` and his init pointer at `$948B`:

- In the room "Gauntlet Dark Link", step 5 unlocks the screen, restores the palette, the controls and the palace theme,
  and clears the page 0 item bit. When that bit is clear, he does not appear again.
- In the palace's last room, step 0 jumps to step 5, so only the Triforce scene plays.

Changing table entries leaves the steps' own code alone. Mario mode, stat tracking and the pause menu patch that code.

## Design

1. When the ROM is built, copy bank 4 into a free 16 KB bank. Bank 4 holds all six bosses. Copy it after the normal
   patches are applied, so the copy includes the fixes in `Bosses.s`.
2. Edit the bosses in the copy only. Palaces 1 to 6 keep using the original bank 4.
3. In gauntlet boss rooms, map the copy while enemies run. Enemy code runs from two places: the enemy loop
   (`$D504 jsr $D5A7`) and the room-drawing code that spawns enemies (`$D132 jsr $D625`), which runs their init code.
   Leave `CurrentPrgBank` (`$0769`) alone, because other code reads it to find the palace's own bank.
4. When any Great Palace room loads, copy its enemy tables to RAM. Vanilla copies `$2A1` bytes from `$9400`
   (palaces 1, 2, 5 and the Great Palace) or `$A900` (palaces 3, 4, 6) to `$6D00` once per palace entry.
   Loading the boss's own table lets Horsehead and Rebonack both stay enemy `$20`.
5. Bank 7 code that asks "is this the Great Palace?" and then jumps into the palace bank needs a hook. `$DD2E` was one:
   the dying boss's sparks are at `$9764` in bank 5 and `$9A46` in bank 4. Without the hook, Rebonack's death froze the game.

6. Song numbers mean different songs in the Great Palace. The bosses request `$08`, which is the boss theme in palaces 1
   to 6 and the credits theme here. The copy skips the request (`0x1322C` and `0x13EA5`: `A9 08 85 EB`), so
   the palace theme keeps playing, as it does for Thunderbird. The normal boss theme is not in the Great Palace's song
   table, and all eight song slots are taken.

Enemy IDs also clash outside the tables. `FixedTbirdExplosionHandler` and `DarkenThunderbirdRoomIfLoaded` in
`Bosses.s` treat any enemy `$22` in the Great Palace as Thunderbird. Carock and the flying heads are also `$22`, so both
return early when `IsGauntletRoom` (in `Gauntlet.s`) says the room is a gauntlet boss room.

Thunderbird and Dark Link keep using bank 5, so they need no port.

Constraints:

- Always switch through `SwapPRG`. It updates the bank shadows that the audio interrupt restores from.
- `SwapPRG` maps 8 KB banks 2N and 2N+1, so the copy needs an even-aligned pair such as `$10` and `$11`. Reserve it
  before custom music takes from the pool of 12.
- Do not patch an address that another `.s` file also patches. The winner is not always the later file.

Evidence:

- With bank 4 mapped and the world number set to 5 (Great Palace), all eight boss forms ran 700 frames with RAM
  identical to their home palace (simulated, one setup per boss).
- No boss form called a bank switch inside the enemy loop while attacking, taking damage, dying or dropping an item
  (simulated, vanilla code).

## Boss edits

These bytes change in the private copy. ROM offsets are for the original bank 4, header included.

| Boss | Request | Edit | Simulated result |
|---|---|---|---|
| Horsehead, Helmethead | Move 2x | `0x13A64`: `08 F8 08` to `10 F0 10` | 1023 to 2046 px, 357 to 713 px |
| Horsehead | Swing 2x | `0x13C36`: `0F` to `07`, `0x13BD1`: `10` to `08`, `0x13BF1` and `0x13C11`: `07` to `03` | See below |
| Helmethead | Spit 3x (2x, then 50% more after playtesting) | `0x13AED`: `A5 12 29 7F` to `jsr HelmetSpit` and `EA` | Every 43 frames instead of 128 |
| Helmethead | Helmets off at the start | `0x13B13`: `F0 4F` to `EA EA`, `0x13B1B`: `A9 10` to `A9 04` | First helmet at the start, second 16 frames later |
| Flying heads | Join the fight about 1 second after release | `0x13B47` (wait `$1E` in `$0504` instead of the launch), `0x13B55` (drift toward Link, table `$BCE7`), `0x13D0F` (`C0 03` to `C0 00`), `0x13D3F` (`95 71` to `EA EA`) | Flying 58 to 60 frames after release, on screen the whole time |
| Flying heads | Spit 2x | `0x13D79`: `BD 01 04` to `jsr HeadSpit` | A chance to spit every 64 frames instead of 128 |
| Gooma | Double health and damage only | None. He walks and swings as in palace 5 since 2026-12-29. Before, both were 2x | See "Double damage" |
| Rebonack, unhorsed | Swords 2x | `0x11DF9` `18` to `0C`, `0x11DD0` `3F` to `1F` | 54 to 100 swords |
| Carock | Harder Carock, beams 3x | `0x12EAB`: `C9 E8 D0 05 A9 02 20 D3 AE` to `jsr CarockFire` (shots at timer `$E8`, `$E0` and `$D8`) and six `EA`; `BuffCarock.s` in the copy, with its 50/50 fast beam branch `F0 10` replaced by `EA EA` | Three beams per 49 frames instead of one, 8 frames apart, all at speed `$30`. Harder Carock: wave shots, random high or low, teleports to the side away from Link |
| Barba | Rise, sink and bob 2x, stay up longer (`$D0` frames) and fire twice per surfacing | 14 small edits + 8-byte window helper, listed below | Cycle of about 303 frames (up 208 frames, 2 volleys 128 frames apart) |
| Hub statue | Always the red jar | `$A53B` in bank 5: `A9 30 95` to `jmp $A541` | Vanilla drops a jar or a Red Fokka by RNG bit 7. The 50/50 jar option patches that check at `$A536`. Bank 5 holds only the one Great Palace in this ROM |

All edits except the routines (`HeadSpit`, `HelmetSpit`, `CarockFire`) and the head release were applied together in one
image. The flying-head, Carock and Barba cycle results were measured separately.

Horsehead needs the three timer edits. In Mesen, with only the speed and `0x13C36` changed, he stepped out of his own
reach and swung 0.74x as often. With all of them he moved 2.2x as far and swung 2.1x as often (5 runs of 4,000 frames).
A flying head used to arc away from Link, bounce three times off the right edge of the screen, wait, climb and then fly in from
the edge at 0.4 px per frame. It was on screen for about 70 frames, then absent for 4 to 5 seconds (measured: released at frame 502,
back on screen at 792). Now it appears over Helmethead, waits 30 frames, climbs 2 px per frame and
starts its sine flight about 58 frames after release (measured 560 for a release at 502; the second head follows 16 frames later).
It drifts toward Link at 0.4 px per frame while it waits and climbs, and stays on screen. The old bounce states are skipped, not removed.

Helmethead uses the same walking code. His speed doubles (8 to 16) but he covers only 1.4x the distance
(681 to 954 px in about 3,100 frames), because the shared walk-length edit makes each walk shorter.

`HeadSpit`, `HelmetSpit` and `CarockFire` go into the copy's first run of unused (`$FF`) bytes, found by scanning the bank's
free ranges (the `FREE "PRG4"` lines in `FreeSpace.s`) from the top. Fixed addresses (`$BF60`, `$BFE0`) failed with Hard
Bosses plus Mario mode or guardian doors, because Harder Carock and the guardian code fill the end of the bank.

Without Hard Bosses, `BuffCarock.s` is assembled a second time into a scratch copy of bank 4. That scratch assembly
leaves out `FreeSpace.s`, because its free ranges include bytes the main build has already used (the Helmethead check at
`$888A`). It may only use free bytes from the `PRG4` lines in `FreeSpace.s` that are still `$FF`, and the build stops when the code doesn't fit. Bank 4 itself stays vanilla, so palace 4 keeps its Carock.

```
HeadSpit:                CarockFire:
    lda $0401,x              cmp #$E8
    asl a                    beq @Fire
    rts                      cmp #$E0
                             beq @Fire
                             rts
                         @Fire:
                             lda #$02
                             jmp $AED3

HelmetSpit:              ; Z set when the frame counter is a multiple of 43
    lda $12
    sec
@Loop:
    sbc #43
    bcs @Loop
    cmp #(256 - 43)
    rts
```

Barba edits: `0x1316A` `D6 2A D6 2A D6 2A` to `E9 06 95 2A EA EA`; `0x131DE` `F6 2A F6 2A` to `69 04 95 2A`;
`0x13172` `A0` to `D0`; `0x131E9` `60` to `30`; `0x13181` `D0 0D` to `EA EA`; `0x13189` `20` to `10`;
`0x13193`, `0x132C1`, `0x13336` `E9 30 C9 30` to `jsr BarbaFireWindow; nop` (`and #$7F; sec; sbc #$18; cmp #$18; rts`);
`0x1319D`, `0x132CA`, `0x1333F` `30` to `18`; `0x131A3` `90 29` to `EA EA`; `0x132CB`, `0x13340` `4A` to `EA`.

What the player will notice:

- Rebonack throws swords only after he loses his horse. The mounted form has no projectile, so it does not change.
- Barba rises and sinks at 2x speed, stays up for about 3.5 seconds, and fires a second volley of fireballs about 2.1 seconds after the first before sinking.
- Horsehead's swing and Rebonack's swords come out at 1.8x to 1.9x, because the waits between attacks
  are partly random or on a separate timer.

## Double damage

Damage is looked up at `$E326` (ROM `0x1E336`, `B9 AE E2`). A hook there doubles the value and caps it at 255. A
second hook at `$E461` (ROM `0x1E471`, `20 0D E3`) marks projectile hits, so spit can double without doubling
Helmethead's body contact. The final value is doubled, so this also works with randomized damage tables.

`Flags` and `Active` are two RAM bytes, not yet chosen. Set both on room load: `$80` for Horsehead (all contact),
`$40` for Helmethead (projectiles only), `$00` for every other room.

```
DamageLookup:            ProjectileDamage:
    lda $E2AE,y              pha
    bit Active               lda Flags
    bpl @Done                asl a
    asl a                    sta Active
    bcc @Done                pla
    lda #$FF                 jsr $E30D
@Done:                       php
    rts                      lda Flags
                             sta Active
                             plp
                             rts
```

Simulated at Life levels 1, 4 and 8: Horsehead 48/32/12 became 96/64/24, both kinds of spit doubled exactly, and
Helmethead's body contact did not change. Horsehead's body and mace share one damage value, so both double.

In Gooma's room (`GAUNTLET_GOOMA_ROW`) all damage doubles, as in Horsehead's. In Mesen at Life 8 his hits took 96 where they
took 48. By the vanilla table, Life 1 to 8: 224/160/128/112/96/80/64/48 become 255/255/255/224/192/160/128/96.

In Carock's room (`GAUNTLET_CAROCK_ROW`) the same projectile mark gives 1.5x: damage + damage / 2, capped at 255. His body
contact is not changed. In Mesen at Life 7, his beams hit for 42 where they hit for 28, and a touch still took 28.

## Full health and overhealth

The boss bar has 8 segments, and vanilla health fills it. The overhealth code recolors those same 8 segments, so
double health is the most the bar can show.

| Boss | Vanilla | Gauntlet | Overhealth segments |
|---|---|---|---|
| Horsehead | 32 | 64 | 8 |
| Helmethead | 48 | 96 | 8 |
| Rebonack, mounted | 72 | 144 | 8 |
| Rebonack, unhorsed | 48 | 96 | 8 |
| Carock | 16 | 32 | 8 |
| Gooma | 144 | 255 (limit) | about 6 |
| Barba | 192 | 255 (limit) | about 2 |
| Thunderbird | 192 | 192, and he takes half damage | 8 |

Health is one byte, so 255 is the limit. Rebonack's value must also pass `FixRebonackHorseKillBug`.

Thunderbird can't get more health: 192 (`$C0`) or more also means that he can't be hit until Link casts Thunder. So he
takes half damage, rounded up, and his bar counts 12 health per segment, not 24. The hook is in bank 7 at `$E72F`, where
all damage to enemies is subtracted. Carock and the flying heads share his enemy type `$22`, so the hook skips gauntlet
boss rooms. One-hit-KO mode keeps his vanilla damage and bar. In Mesen at Attack 8 a hit took 12 where it took 24, the bar
went from 8 overhealth segments through 8 normal ones to empty, and he died at 0 and dropped his key. Hits on Horsehead,
Helmethead and Carock (reflected beams) did the same damage as before.

Measured in Mesen over about 3,100 frames, vanilla speeds against gauntlet speeds:

| Boss | What | Vanilla | Gauntlet |
|---|---|---|---|
| Helmethead | His own shots (2x setting) | 23 | 47 |
| Helmethead | His own shots, 2x setting against the final one (1,984 frames) | 31 | 46 |
| Flying heads | Shots per head-frame | 7 in 998 | 35 in 2,331 (2.1x) |
| Carock | Beams | 61 | 122 |
| Barba | Movement | 567 | 1,278 |
| Barba | Fireballs | 48 | 90 |

Damage at Life 1: Horsehead contact 48 to 96. Helmethead's spit is 192 against 96 for the same class in Carock's room,
and his body contact stays 48. Rebonack hits are 96. Carock's beams were 96 and are now 144 (calculated from the Life 7 measurement, not measured at Life 1). Gooma's hit is 224 and
doubles to the limit of 255. Barba's fireball hits for 224 and is not doubled.

## Known limit

Mario mode with a flute warp option and the Gauntlet does not build: bank 7 runs out of space. The assembler could not
place about 210 bytes even without Thunderbird's overhealth (seed 1, Visited Towns). The rest of 32 combinations of Mario mode,
custom music, guardians, keys per palace and flute warp build. The seed fails with an error that names the options.

Other options with Mario mode, counted on 2026-12-27 with random walk palaces:

| Great Palace | Option | Seeds built |
|---|---|---|
| Gauntlet | Randomize Knockback | 0 of 16 |
| Gauntlet | Encounter Rate on Random | 1 of 12 |
| Gauntlet | Restart at Palaces on Game Over | 64 of 70. All 6 failures also had Randomize Boss Item Drop on. |
| Sequential | Flute Warp, Randomize Knockback and Item Guardian | 0 of 26 |
| Sequential | Flute Warp and Randomize Knockback | 10 of 10 |

## Choices this note makes

- "2x faster" for Rebonack and Carock means they shoot twice as often. The alternative is shots that fly twice as
  fast. In 32 simulated tests of Carock's doubled beam, it skipped Link's shield 6 times when he walked into it.
- Carock fires three beams each time he appears. The alternative is a cycle that is twice as fast, which also halves
  the time he can be hit.
- Carock's beams do 1.5x damage, as asked. The alternative is 2x, as with Helmethead's spit.
- Barba's fireballs come twice as often at vanilla speed. Doubling their speed overflows; 1.25x to 1.4x is possible.
- The six gauntlet bosses always have 2x vanilla health, even when the boss health option is on.
- Dark Link keeps the seed's normal behavior and health. Thunderbird is always aggressive (as with the Aggressive
  Thunderbird option) and spits twice as fast: his spit mask in bank 5 at `$A3FA` is `$07`, not `$0F`, so he tries
  every 8 frames, not every 16. He skips a try when all the shot slots are in use. In the same 224 frames in Mesen, with
  Link mid-screen, he spat 18 times in 27 tries. The aggressive option gave 14 and his normal first phase gave 7.
  He also moves 25% faster (50% was tried first, and 2x was too fast in playtesting). His movement code, `$A436` to
  `$A46B`, runs once a frame, and twice on every 4th one. It changes his vertical speed every 4th frame and picks a
  sideways speed every 32nd, so it now counts its own runs (frame * 1.25, kept in `$03`) and not frames. He flies the
  vanilla path in four fifths of the time. In Mesen he covered 1.86 px a frame against 1.50 (1.24x), in the same area
  (x `$1EB` to `$20F`, y `$28` to `$68`; vanilla speed `$1EC` to `$20F`, `$29` to `$69`).

## Work needed

Assembly:

- The bank switch, the per-room table load, the two damage hooks, `HeadSpit` and `CarockFire`.
- Helmethead and Gooma share enemy `$21`. `Bosses.s` tells them apart with `MapNumber == HelmetRoom`, which is
  palace 2's room. The copy needs the gauntlet's Helmethead room number.
- Boss sprites. `OverwriteSpriteCHRBank` handles only Horsehead and Rebonack, and only in worlds 3 and 4.
- Floor and wall checks use the mapped bank's tile limits. The copy needs the Great Palace values at `$83D9`:
  `4B 85 D1` to `4C 88 C5`. Done.

C#, small edits in about ten files plus one new generator:

- `PalaceStyle.GAUNTLET`, added at the end of the enum so existing flag strings still parse. Exclude it from normal
  palaces. `DefaultWeight(0)` keeps it out of Random.
- A generator with a fixed layout and a fixed palace length.
- Six boss rooms built from Great Palace tiles. Barba comes up at X `$18`, `$6B` and `$B8` in palace 6. Rebonack's room
  must leave enemy slot 3 free.
- `Palace.RandomizeEnemies` must skip gauntlet rooms, or it would read boss IDs as Great Palace enemies.
- `Room.IsMiniBossCompatibleWithPalace` rejects these bosses in palace 7, and throws for Carock and Gooma.
- Carock needs the Reflect requirement. That rule is currently attached to palace 4 only.
- The bank 4 copy step, the reserved bank pair, and tests.

`PalaceRoomRomWriter` and `Palace.AssignMapNumbers` should need no changes. The rooms stay in the Great Palace group,
and enemy bytes are written as they are.

## Boss rooms

All six rooms are dead ends with three pages. The boss's arena is page 1, and each room has its own tiles and palette. With Change
Palace Palettes on, they take the colors of the palace (since 2026-12-30):

| Boss | Room |
|---|---|
| Horsehead | A ruined roof under a blue sky, with statues on the tall pillars |
| Helmethead | A dark crypt with a steel ceiling and teal drapes |
| Rebonack | A throne hall with gold pillars and purple drapes |
| Carock | A purple hall with green pillars and white drapes |
| Gooma | A grey dungeon with dragon heads and purple drapes |
| Barba | A cave with three lava pits |

Horsehead and Carock have an elevator down, Helmethead and Gooma an elevator up. The elevator is hidden while the boss
locks the screen and returns at the unlock. Link enters Rebonack's room from the right, so his
init code at `0x12FB2` starts him at `$00E0` and he rides in from the left. At his own `$0220` Link would walk into him
unseen on the way in, and could downstab him there. The screen lock looks at the boss's page, and `P346CallScrollCheck`
in `Bosses.s` looks one page to the left of Rebonack's. The copy looks one page to the right.

Barba's pits are two tiles wide, as wide as Barba, because Link has to jump back over them. The copy's table at `0x13127`
puts him at X `$28`, `$78` and `$C8`, so the pits, the pillars and the roof are centered on the screen. A boss drops his
item in the middle of the screen, which is a pit here, so the copy's item routine (`0x1299F`) moves it to X `$A8`.

Object `1x` (a red strip) is solid, so it can't be on the floor of an arena. None of the six rooms sets `is_boss_room`,
because a palace may have only one.
`Room.IsMiniBossCompatibleWithPalace` allows Gooma and Carock when the room's target palace is 7 and the palace is 7.
`Palaces.cs` copies palace 4's boss requirements to the Carock room (Reflect) and palace 5's to the Gooma room.

Sprite banks: Horsehead and Helmethead 0x2C, Rebonack and Barba 0x64, Carock 0x54, Gooma 0x5C. That number is the
palace's sprite bank 4. `LoadGauntletSpriteBanks` loads banks 1 to 6 of the palace, because Gooma's legs and mace and
Carock's beams are outside banks 4 and 5. Bank 0 holds Link (or Mario) and bank 7 the custom items. Helmethead and Gooma
share enemy `$21`; `HelmetHeadGoomaFix` in `Bosses.s` tells them apart by map number. The copy reads the target out of
the `jsr` in its own bank and patches the map number to the gauntlet's Helmethead room.

## Thunderbird's statue

The statue in the gate room is room object 4, which the Great Palace does not use. `DrawThunderbirdStatue` in `ROM.cs`
draws Thunderbird's sprites over the dark brick wall into CHR bank `0x7F`, which is empty in the game. That bank replaces
the room's first background bank, and it keeps the four tiles of the dragon head. The statue's 15 blocks are codes `$51`
to `$5F` of the brick palette, so it has the color of the palace. Those codes come after the first solid one, so the
solid check at `$8516` skips them and Link walks past the statue.

The room objects are drawn before the game sets the graphics banks. `DrawStatue` therefore leaves a flag in `$070A`, and
`LoadGauntletSpriteBanks` reads it. Mario mode writes a background bank register whenever it changes Mario's sprites. It
writes bank 1's now, because bank 0 is the statue's.

## Downstab

Rebonack can't be downstabbed, mounted or on foot, but the item he drops can. The hook at `$E6F3` sends a downstab to `$E654`, the game's own shield
block, which plays the clink and bounces Link. Mario mode replaces the code at `$E6F3` and reuses the bytes after it, so
the hook is left out there and a stomp still hurts Rebonack. When you add a hook, search `Asm/z2mario` as well as `Asm`.

## Checked in Mesen (two wings)

A script played the game with button presses only, in a seed with Instant Kill.

- One run from the entrance to the ending: all six bosses, the gate, Dark Link, Thunderbird and the Triforce scene.
- The gate stays shut with all bosses alive, also after Link takes the jar or the fairy and comes back, and with only
  Barba alive and five keys. It opens when all six are dead, and is still open when Link comes back from Dark Link's room.
- Link enters the one-screen hubs on the correct side from the left, the right, above and below, and rides or walks out
  of all four sides. The fairy heals and the statue drops the red jar.
- Rebonack rides in from the left as soon as his first wait ends, also after Link dies and returns, and with Hard Bosses
  and Mario Mode. His room stays empty and open when Link comes back after the fight.
- Rebonack can't be hit while he waits off the screen. A downstab takes the item he drops.
- Barba comes up in all three pits. The script beat him at the middle and the right one. The item he drops can be taken,
  and Link can jump back over the lava.
- After a death, Link returns on the side he came in from: left in Barba's room, right in Rebonack's. Continue after a
  game over starts at the entrance.
- With Remove Thunderbird, one run from the entrance through all six bosses and the gate to Dark Link and the ending.
- With shuffled palace colors, all six boss rooms have the palace's colors and stay readable (three seeds, 2026-12-30), and
  Thunderbird's statue takes the palace's color.
- The statue also looks right in Mario Mode, after the pause menu and on a second visit.
- Rebonack's downstab block with real jump and down input: 17 downstabs mounted and 36 on foot, all blocked.

Not played in this layout: Mario Mode past Rebonack's entry (only the hub and the gate room with the gate shut), and Hard
Bosses past Rebonack.

## Checked in Mesen (older layout with two gates)

A script walked Link through the rooms and killed each boss through the boss's own collision code.

- Entrance to Barba's room in one run, then Barba to the Triforce scene and the end of the game in a second run. Both with
  the plain gauntlet, boss item drops, Mario mode, and Mario mode combined with Hard Bosses, guardians and boss item drops.
- Gate 1 stays closed with all bosses alive, with 3 keys, with the Magic Key and with Fairy. Gate 2 stays closed with only
  Carock alive and with only Gooma alive. Each opens when its last boss is cleared.
- Bosses stay dead when Link returns, including Dark Link and Thunderbird. The screen does not lock again.
- Link can go back from gate 2 to hub 2 over the lava in Barba's room with normal jumps.
- About 3 seconds after Barba dies, the game gives Link the key wherever he stands, from any of the three pits.
- Dying in the Dark Link fight restarts his room. After a game over the cleared bosses stay cleared.
- With Remove Thunderbird, gate 2 leads to the Dark Link fight and the ending.

The two sections below are about the first layout, a straight line of rooms. The boss results still apply.

## Checked in Mesen (Horsehead and Rebonack)

- The route entrance, elevator, connector, Horsehead, Rebonack, Thunderbird. Thunderbird and Dark Link appear normally.
- Both bosses die, drop a key or item, unlock the screen when it is picked up, and let Link leave to the right.
- The copy was mapped in every enemy loop run in a gauntlet room. The next room gets the normal table back.
- Music from the front door on: palace theme through both fights, silence when a boss dies, palace theme again after each key.
- Damage per Horsehead hit at Life 1: 48 to 96. Health doubles, and the bar shows it as overhealth.
- Rebonack throws 1.8x as many swords (111 to 200 throws in 4,000 frames).
- The same fights with: boss item drops, harder bosses, horizontal Great Palace bars, random boss health, one-hit KO,
  no Thunderbird, exit to palace, guardian doors, vanilla rooms, other palace styles, and three more seeds.

## Checked in Mesen (all six bosses)

- Spawn health: Horsehead `$40`, Helmethead `$60`, Rebonack `$90` mounted and `$60` on foot, Carock `$20`, Gooma and
  Barba `$FF` (the cap). With one-hit KO the doubling is skipped on purpose: `$20`, `$30`, `$E3` and `$30`, `$10`,
  `$90`, `$C0`.
- Horsehead, Helmethead, Gooma and Barba die, drop the key and unlock the screen in the test script. Rebonack does so
  in the older script. Carock takes damage only from a reflected beam, so his kill was tested with Reflect and his
  health at 1. Carock's key was collected on the plain gauntlet, with guardian doors, with one-hit KO, and with Hard
  Bosses plus guardian doors (a crouching test Link missed the key there, a standing one took it).
- Room changes seen: 4 to 5, 5 to 6, 6 to 7, 7 to 8, 8 to 9. Barba to Thunderbird was seen with the screen unlock
  forced by the script. The Thunderbird room (map 2, Dark Link is map 1) shows Thunderbird with his own sprites.
- Carock fires 33 beams in 2,400 frames at vanilla speed and 66 in the gauntlet, with and without Hard Bosses (which
  adds `BuffCarock.s`). Those counts predate the gauntlet's own Harder Carock. With it, 83 of 83 shots flew at speed
  `$30`, in pairs 8 frames apart, and 39 of them weaved over 18 pixels, with and without Hard Bosses. With a third
  shot, 105 of 105 were fast, in threes 8 frames apart, and 57 weaved. Gooma's 2x speed was removed on 2026-12-29. Barba moves 2.25x as far and
  shoots 1.9x as many fireballs. Helmethead shoots 3x as often and the flying heads about 2.1x. Helmethead's speed is
  2x but he covers only 1.4x the ground, because the walk-length edit is shared with Horsehead.
- Downstabs sent into the hit routine do no damage to Rebonack in either form, and normal stabs still do. Downstabs still
  hurt Horsehead and Gooma.
- Helmethead's body blocks every hit and only his head takes damage, as in vanilla. He dies with both heads already out.
- Thunderbird's room has the same sprite banks after Barba's room as when it is entered directly.
- The flying heads die without freezing the game, so the `$22` guard in `FixedTbirdExplosionHandler` works.
- Option sets that generated and booted: boss item drops, Hard Bosses, wide boss health, one-hit KO, no Thunderbird,
  exit to palace, guardian doors, vanilla rooms, random palace styles, Mario mode, three more seeds, and two sets that
  combine Mario or guardians with Hard Bosses (18 in all). All six bosses spawned at the planned health on the one-hit
  KO, Mario, wide boss health, no-Thunderbird and both combined sets.
- Mario mode: Horsehead (4 to 5) and Gooma (8 to 9) lead on to the next room. Helmethead and Carock die but the script
  did not reach the next room.

## Not yet known

- Whether a player can beat Rebonack in Mario mode. The test script could not hit past his shield with normal attacks.
- How hard Helmethead is with normal play. The walk-up test Link landed no hit in about 2,700 frames at the final spit
  rate and two at the 2x rate. The kill was seen with Link held beside him at head height.
- How hard the whole palace is. No script fought all the bosses with normal attacks.
