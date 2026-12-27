# Gob Stuff, a Zelda II Randomizer fork

The Zelda II Randomizer shuffles the items, palaces, enemies and maps of Zelda II: The Adventure of Link for the NES, and writes a new ROM to play. Gob Stuff adds a boss rush Great Palace, guarded items and your own room pools. It also fixes bugs that the official version still has.

It is built on the `testing` branch of [initsu/Z2Randomizer](https://github.com/initsu/Z2Randomizer) (commit 495c885e). It is not an official release.

## Download and play

You need your own ROM of the original US game.

1. Download the newest `gob-stuff-beta-N` zip from the [Releases page](https://github.com/TheGobOne/Z2Randomizer/releases). The betas are for Windows.
2. Unzip it to a new folder. Do not use Program Files.
3. Run `Z2Randomizer.exe`, choose your ROM and your options, then press Generate.

Do not use flag strings from other Z2R versions. They may not load, or may load with different options.

If you want the official version, get it from [Ellendar/Z2Randomizer](https://github.com/Ellendar/Z2Randomizer/releases/latest).

## Only in this fork

- Gauntlet Great Palace: fight all the previous bosses before you unlock Thunderbird and Dark Link. It is very challenging. Have the Shield and Life spells and enough levels. Set GP Palace Style to Gauntlet. ([How it works](docs/gauntlet-research.md))
- Item Guardian and Boss Guardian: the key door in front of a palace item, or behind a palace boss, becomes a red door. No key opens it and Fairy cannot pass it. It opens when you kill the strong enemy that guards it.
- Shuffle Item Guardians: any of the six bosses from palaces 1 to 6 can guard an item in any of those palaces. (Next beta)
- Fire Spell 50/50 Random/Dash: Pair With Random or Replace With Dash, with an equal chance of each.
- Room pool files: put your pools in the `RoomPools` folder and pick one under Pool File on the Palaces tab. The Create custom rooms button opens a page where you click rooms to build a pool.
- Gob's Rooms: a hand-picked room pool that comes with the app. Set Room Pool to Custom, then pick `Gob's Rooms.yaml`.
- Dragon head at Palace 6: you can tell it from Palace 3 at the door.
- A Great Palace when unique rooms run out: with No Duplicate Rooms (By Layout), the app builds the remaining rooms by layout and enemy set. It tells you when it did this and how to avoid it. (Next beta)
- Betas next to your normal install: a beta keeps its settings in its own folder, shows its name in the title bar and does not check for updates.

The fork also has everything in initsu's testing build, such as Keys Per Palace, Locked Doors Block Fairy, Coastal Islands, custom rooms and the aaron% room pool, and pmcneill's Random (Euclidean, Per Palace) palace style. The [changelog](PatchNotes.md) lists them.

## Fixes

This part is for players and also for Ellendar and initsu. The bugs are sorted by what you notice.

### Bugs in 5.2.5 and in initsu's testing build

TheGobOne fixed these bugs in this fork. A bug is listed for a version only if we saw it in a run of that version or found it in its code.

- 5.2.5 is Ellendar's official release. The linked lines are the same in the newest [`main`](https://github.com/Ellendar/Z2Randomizer/commit/450c5503455718067873a4b7e6d54bf39696aa2c) (checked on 2026-12-27). We made the test seeds with 5.2.5, not with `main`.
- initsu's build is the `testing` branch at [495c885e](https://github.com/initsu/Z2Randomizer/commit/495c885efea187152ebd97d87296a4a745aa5733), the newest commit when we checked on 2026-12-27.
- The links go to the lines that cause the bug, in that version. "Not claimed" means that we do not claim the bug for that version.
- Proof: "Run" means that we ran the code of that version and saw the bug. "Code" means that we only read the code.
- Fixed in: "Beta 2" means beta 2 or an earlier beta. "Next beta" means that the fix is in the code here, but not in a beta yet.

#### Seeds that fail or cannot be finished

- **1.** Seeds with short Mirror palaces and two item rooms can search for a palace without end.<br>Lines in 5.2.5: [Palaces.cs 202](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Sidescroll/Palace/Palaces.cs#L202)<br>Lines in initsu's build: [Palaces.cs 257](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Sidescroll/Palace/Palaces.cs#L257)<br>Proof: Run. Fix: [f223f0fc](https://github.com/TheGobOne/Z2Randomizer/commit/f223f0fcc5ba5ec80c7f8fe0a8f8d54511a4b05a). Fixed in: Beta 2.

- **2.** With overworld and palace items mixed, Bagu's Letter in the shuffle and the other town quest items out of it, every seed stops with an error.<br>Lines in 5.2.5: not claimed<br>Lines in initsu's build: [WestHyrule.cs 824](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Overworld/WestHyrule.cs#L824), [Hyrule.cs 812-815](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L812-L815)<br>Proof: Run. Fix: [af1bf358](https://github.com/TheGobOne/Z2Randomizer/commit/af1bf3581d59ccb007af169601d6a4ba819bf6ff). Fixed in: Beta 2.

- **3.** The Random% preset stops every seed with an error.<br>Lines in 5.2.5: not claimed<br>Lines in initsu's build: [RoomPoolConfigs.cs 78-97](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Sidescroll/Room/RoomPoolConfigs.cs#L78-L97), [PalaceGenerator.cs 44](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Sidescroll/Palace/PalaceGenerator.cs#L44)<br>Proof: Run. Fix: [d59c393d](https://github.com/TheGobOne/Z2Randomizer/commit/d59c393d9754003aca6289d8973b1e793a2b926c). Fixed in: Beta 2.

- **4.** With Keys Per Palace, seeds with a vanilla Palace 4 never finish.<br>Lines in 5.2.5: not claimed<br>Lines in initsu's build: [Palaces.cs 145](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Sidescroll/Palace/Palaces.cs#L145), [Palaces.cs 158](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Sidescroll/Palace/Palaces.cs#L158)<br>Proof: Run. Fix: [311889b7](https://github.com/TheGobOne/Z2Randomizer/commit/311889b72d8621b8bb81f25472d29919b0c7bdc7). Fixed in: Beta 2.

- **5.** With Keys Per Palace and palace items that are not shuffled, some seeds never finish.<br>Lines in 5.2.5: not claimed<br>Lines in initsu's build: [Palaces.cs 145](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Sidescroll/Palace/Palaces.cs#L145), [Palace.cs 1451-1454](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Sidescroll/Palace/Palace.cs#L1451-L1454)<br>Proof: Run. Fix: [311889b7](https://github.com/TheGobOne/Z2Randomizer/commit/311889b72d8621b8bb81f25472d29919b0c7bdc7). Fixed in: Beta 2.

- **6.** With Palaces Can Swap Continents, Keys Per Palace and Locked Doors Block Fairy, the Magic Key can be locked inside Palace 6.<br>Lines in 5.2.5: not claimed<br>Lines in initsu's build: [Hyrule.cs 731](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L731), [Hyrule.cs 4010-4015](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L4010-L4015)<br>Proof: Run. Fix: [af1bf358](https://github.com/TheGobOne/Z2Randomizer/commit/af1bf3581d59ccb007af169601d6a4ba819bf6ff). Fixed in: Beta 2.

- **7.** Locked Doors Block Fairy with all other options at their defaults never finishes.<br>Lines in 5.2.5: not claimed<br>Lines in initsu's build: [Hyrule.cs 4018-4021](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L4018-L4021), [RandomizerConfiguration.cs 1854](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/RandomizerConfiguration.cs#L1854)<br>Proof: Run. Fix: [717c2651](https://github.com/TheGobOne/Z2Randomizer/commit/717c265120fd91faa64415d836e12fc40a5641ff). Fixed in: Next beta.

- **8.** With Remove Thunderbird and a Great Palace in the Sequential, Random Walk or Tower style, seeds do not finish.<br>Lines in 5.2.5: [CoordinatePalaceGenerator.cs 127](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Sidescroll/Palace/CoordinatePalaceGenerator.cs#L127)<br>Lines in initsu's build: [CoordinatePalaceGenerator.cs 136](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Sidescroll/Palace/CoordinatePalaceGenerator.cs#L136)<br>Proof: Run. Fix: [5d3e53b7](https://github.com/TheGobOne/Z2Randomizer/commit/5d3e53b7ff08b13dcc58ddf45b9ef90acb2e4b33). Fixed in: Next beta.

#### Items and options

- **9.** Palace items you start with are still in the palaces when palace items are shuffled apart from the overworld items.<br>Lines in 5.2.5: [Hyrule.cs 834](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Hyrule.cs#L834)<br>Lines in initsu's build: [Hyrule.cs 948](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L948)<br>Proof: Run. Fix: [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591). Fixed in: Next beta.

- **10.** With Allow Difficulty Levels and a start with both the Candle and the Cross, the Cross is still in the world.<br>Lines in 5.2.5: [Hyrule.cs 619-622](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Hyrule.cs#L619-L622)<br>Lines in initsu's build: [Hyrule.cs 693-696](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L693-L696)<br>Proof: Run. Fix: [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591). Fixed in: Next beta.

- **11.** With Allow Difficulty Levels, Shuffle Starting Items can give two items when the limit is one.<br>Lines in 5.2.5: [RandomizerConfiguration.cs 945-946](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/RandomizerConfiguration.cs#L945-L946), [RandomizerConfiguration.cs 1612](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/RandomizerConfiguration.cs#L1612)<br>Lines in initsu's build: [RandomizerConfiguration.cs 1035-1036](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/RandomizerConfiguration.cs#L1035-L1036), [RandomizerConfiguration.cs 1709](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/RandomizerConfiguration.cs#L1709)<br>Proof: Run. Fix: [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591), [314800b8](https://github.com/TheGobOne/Z2Randomizer/commit/314800b8bf16627ffc409c5ecd159291c23249f3). Fixed in: Next beta.

- **12.** Prevent Spell Item Chains can leave a chain.<br>Lines in 5.2.5: [Hyrule.cs 1127](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Hyrule.cs#L1127)<br>Lines in initsu's build: [Hyrule.cs 1284](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L1284)<br>Proof: Run. Fix: [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591). Fixed in: Next beta.

- **13.** With Include P-Bag Caves in Item Shuffle, the item pool gets three large P-bags. It should get one large and two extra-large.<br>Lines in 5.2.5: [Hyrule.cs 674](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Hyrule.cs#L674), [Hyrule.cs 678](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Hyrule.cs#L678)<br>Lines in initsu's build: [Hyrule.cs 766](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L766), [Hyrule.cs 770](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L770)<br>Proof: Run. Fix: [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591). Fixed in: Next beta.

- **14.** With Instant Kill, some bosses and enemies can survive a hit.<br>Lines in 5.2.5: [StatRandomizer.cs 700](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/StatRandomizer.cs#L700), [ROM.cs 1938](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/ROM.cs#L1938)<br>Lines in initsu's build: [StatRandomizer.cs 822](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/StatRandomizer.cs#L822), [ROM.cs 1829](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/ROM.cs#L1829)<br>Proof: Run. Fix: [314800b8](https://github.com/TheGobOne/Z2Randomizer/commit/314800b8bf16627ffc409c5ecd159291c23249f3). Fixed in: Next beta.

- **15.** Boss Rooms Exit to: More Palace is turned off for Mirror palaces when Room Pool is a fixed pool with newer rooms, such as "Vanilla, v4.0 & v5.0".<br>Lines in 5.2.5: not claimed<br>Lines in initsu's build: [RandomizerConfiguration.cs 1375-1379](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/RandomizerConfiguration.cs#L1375-L1379)<br>Proof: Run. Fix: [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591), [314800b8](https://github.com/TheGobOne/Z2Randomizer/commit/314800b8bf16627ffc409c5ecd159291c23249f3). Fixed in: Next beta.

#### Link, the screen and sound

- **16.** Dash Always On freezes Link's walking picture when he speeds up.<br>Lines in 5.2.5: [Hyrule.cs 304](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Hyrule.cs#L304)<br>Lines in initsu's build: [Hyrule.cs 312](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L312)<br>Proof: Run. Fix: [314800b8](https://github.com/TheGobOne/Z2Randomizer/commit/314800b8bf16627ffc409c5ecd159291c23249f3). Fixed in: Next beta.

- **17.** Randomize Knockback makes Link walk a little too fast.<br>Lines in 5.2.5: [Recoil.s 62](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Asm/Recoil.s#L62)<br>Lines in initsu's build: [Recoil.s 62](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Asm/Recoil.s#L62)<br>Proof: Run. Fix: [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591). Fixed in: Next beta.

- **18.** The laugh at game over plays wrong data.<br>Lines in 5.2.5: [ROM.cs 421-440](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/ROM.cs#L421-L440), [Init.s 117-118](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Asm/Init.s#L117-L118)<br>Lines in initsu's build: [ROM.cs 414-433](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/ROM.cs#L414-L433), [Init.s 118-119](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Asm/Init.s#L118-L119)<br>Proof: Run. Fix: [d151507c](https://github.com/TheGobOne/Z2Randomizer/commit/d151507c34a4df863c71838326c1ace37d741ba7). Fixed in: Beta 2.

- **19.** Link's hurt sound plays wrong data.<br>Lines in 5.2.5: [ROM.cs 2536](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/ROM.cs#L2536)<br>Lines in initsu's build: [Init.s 90](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Asm/Init.s#L90)<br>Proof: Run. Fix: [5d93e6f1](https://github.com/TheGobOne/Z2Randomizer/commit/5d93e6f17ea7a805568b9f87147387069383daa6). Fixed in: Beta 2.

#### Hints

- **20.** The hint for Bagu can name the wrong part of a map that is not 75 rows high.<br>Lines in 5.2.5: [CustomTexts.cs 704-748](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/CustomTexts.cs#L704-L748)<br>Lines in initsu's build: [CustomTexts.cs 704-748](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/CustomTexts.cs#L704-L748)<br>Proof: Run. Fix: [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591). Fixed in: Next beta.

- **21.** The Upstab hint gives only a direction when the Downstab hint names the town.<br>Lines in 5.2.5: [CustomTexts.cs 663](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/CustomTexts.cs#L663)<br>Lines in initsu's build: [CustomTexts.cs 661](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/CustomTexts.cs#L661)<br>Proof: Run. Fix: [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591). Fixed in: Next beta.

- **22.** A hint or a person in a town can name a Candle that is not in the game.<br>Lines in 5.2.5: [Hyrule.cs 361](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Hyrule.cs#L361), [Hyrule.cs 375](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Hyrule.cs#L375)<br>Lines in initsu's build: [Hyrule.cs 392](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L392), [Hyrule.cs 409](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L409)<br>Proof: Run. Fix: [67ddea68](https://github.com/TheGobOne/Z2Randomizer/commit/67ddea680693d9349412286bb2bc5223454e719a), [50ad2e6d](https://github.com/TheGobOne/Z2Randomizer/commit/50ad2e6d1c3e1f1c7a378777dfbbb8666f12d1a4). Fixed in: Next beta.

#### The app, spoiler and tools

- **23.** The seed code does not depend on the ROM, so different ROMs can show the same code.<br>Lines in 5.2.5: [Hyrule.cs 561](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Hyrule.cs#L561)<br>Lines in initsu's build: [Hyrule.cs 635](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L635)<br>Proof: Run. Fix: [7763dae0](https://github.com/TheGobOne/Z2Randomizer/commit/7763dae04b5c3f5523f54b1589bb2399ca6f30cf). Fixed in: Beta 2.

- **24.** A settings file that cannot be read is replaced with the defaults, without a message.<br>Lines in 5.2.5: [App.axaml.cs 86](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/App.axaml.cs#L86), [App.axaml.cs 168](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/App.axaml.cs#L168)<br>Lines in initsu's build: [App.axaml.cs 86](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/App.axaml.cs#L86), [App.axaml.cs 168](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/App.axaml.cs#L168)<br>Proof: Run (5.2.5). Fix: [af1bf358](https://github.com/TheGobOne/Z2Randomizer/commit/af1bf3581d59ccb007af169601d6a4ba819bf6ff). Fixed in: Beta 2.

- **25.** The app closes without a message when it cannot make its folders.<br>Lines in 5.2.5: [Program.cs 32](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI.Desktop/Program.cs#L32), [DesktopFileService.cs 43-45](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/Desktop.Common/DesktopFileService.cs#L43-L45)<br>Lines in initsu's build: [Program.cs 30](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI.Desktop/Program.cs#L30), [DesktopFileService.cs 45-47](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/Desktop.Common/DesktopFileService.cs#L45-L47)<br>Proof: Run (5.2.5). Fix: [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591). Fixed in: Next beta.

- **26.** If the settings cannot be saved, no seed is made.<br>Lines in 5.2.5: [GenerateRomViewModel.cs 76](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L76)<br>Lines in initsu's build: [GenerateRomViewModel.cs 75](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L75)<br>Proof: Code. Fix: [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591). Fixed in: Next beta.

- **27.** Cancel in Choose ROM Save Folder clears the folder that was set.<br>Lines in 5.2.5: [RandomizerViewModel.cs 102](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/ViewModels/RandomizerViewModel.cs#L102)<br>Lines in initsu's build: [RandomizerViewModel.cs 103](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/ViewModels/RandomizerViewModel.cs#L103)<br>Proof: Code. Fix: [b2dcc0db](https://github.com/TheGobOne/Z2Randomizer/commit/b2dcc0db01db74de5b7a2bb64cb1338fd0ba9205). Fixed in: Next beta.

- **28.** The error window does not say which music file is broken.<br>Lines in 5.2.5: [Music.cs 313](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Music.cs#L313), [GenerateRomViewModel.cs 176](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L176)<br>Lines in initsu's build: [Music.cs 315](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Music.cs#L315), [GenerateRomViewModel.cs 187](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L187)<br>Proof: Code. Fix: [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591). Fixed in: Next beta.

- **29.** A file name template without `.nes` can make the spoiler of one seed overwrite another.<br>Lines in 5.2.5: [OutputFilenameFormatter.cs 35](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/OutputFilenameFormatter.cs#L35), [GenerateRomViewModel.cs 108](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L108)<br>Lines in initsu's build: [OutputFilenameFormatter.cs 35](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/OutputFilenameFormatter.cs#L35), [GenerateRomViewModel.cs 117](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L117)<br>Proof: Code. Fix: [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6). Fixed in: Next beta.

- **30.** The Random character sprite is replaced by its first pick, so the next seeds use the same sprite.<br>Lines in 5.2.5: not claimed<br>Lines in initsu's build: [GenerateRomViewModel.cs 100](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L100)<br>Proof: Code. Fix: [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591). Fixed in: Next beta.

- **31.** The command line tool ignores Updated HUD and Beam Sprite.<br>Lines in 5.2.5: [PlayerOptions.cs 22](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Models/PlayerOptions.cs#L22), [PlayerOptions.cs 43](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Models/PlayerOptions.cs#L43)<br>Lines in initsu's build: [PlayerOptions.cs 22](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CommandLine/Models/PlayerOptions.cs#L22), [PlayerOptions.cs 45](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CommandLine/Models/PlayerOptions.cs#L45)<br>Proof: Run. Fix: [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6). Fixed in: Next beta.

- **32.** A file `internal.log` is left in the folder that the program was started from.<br>Lines in 5.2.5: [nlog.config 6](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/nlog.config#L6)<br>Lines in initsu's build: [nlog.config 6](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/nlog.config#L6)<br>Proof: Run. Fix: [67ddea68](https://github.com/TheGobOne/Z2Randomizer/commit/67ddea680693d9349412286bb2bc5223454e719a). Fixed in: Next beta.

- **33.** The spoiler has the wrong number of rooms for shortened vanilla palaces.<br>Lines in 5.2.5: [RandomizerConfiguration.cs 998](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/RandomizerConfiguration.cs#L998)<br>Lines in initsu's build: [RandomizerConfiguration.cs 1119](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/RandomizerConfiguration.cs#L1119)<br>Proof: Run. Fix: [67ddea68](https://github.com/TheGobOne/Z2Randomizer/commit/67ddea680693d9349412286bb2bc5223454e719a). Fixed in: Next beta.

- **34.** Tooltip: "each enemy type will have between 50% and 150%" of its health. That is right only for Medium. Wide, for example, is 25% to 300%.<br>Lines in 5.2.5: [Resources.resx 227](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/Lang/Resources.resx#L227), [EnumTypes.cs 160-168](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/EnumTypes.cs#L160-L168)<br>Lines in initsu's build: [Resources.resx 249](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/Lang/Resources.resx#L249), [EnumTypes.cs 204-216](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/EnumTypes.cs#L204-L216)<br>Proof: Code. Fix: [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6). Fixed in: Next beta.

- **35.** Tooltip: Randomize (High) defense says 75% to 100% damage. The code uses 50% to 100%.<br>Lines in 5.2.5: [Resources.resx 487](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/Lang/Resources.resx#L487), [EnumTypes.cs 127](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/EnumTypes.cs#L127)<br>Lines in initsu's build: [Resources.resx 558](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/Lang/Resources.resx#L558), [EnumTypes.cs 170](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/EnumTypes.cs#L170)<br>Proof: Code. Fix: [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6). Fixed in: Next beta.

- **36.** Tooltip: the P-bag caves have "2 medium and 1 large" bags. They have 1 large and 2 extra-large.<br>Lines in 5.2.5: [Resources.resx 341](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/Lang/Resources.resx#L341), [Hyrule.cs 685-687](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Hyrule.cs#L685-L687)<br>Lines in initsu's build: [Resources.resx 375](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/Lang/Resources.resx#L375), [Hyrule.cs 777-779](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L777-L779)<br>Proof: Code. Fix: [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6). Fixed in: Next beta.

- **37.** Tooltip: "0-2 of the path blocks on the east may be rocks". The code blocks a cave or a path, and never both.<br>Lines in 5.2.5: [Resources.resx 537](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/Lang/Resources.resx#L537), [EastHyrule.cs 723](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Overworld/EastHyrule.cs#L723), [EastHyrule.cs 727](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Overworld/EastHyrule.cs#L727)<br>Lines in initsu's build: [Resources.resx 614](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/Lang/Resources.resx#L614), [EastHyrule.cs 479](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Overworld/EastHyrule.cs#L479), [EastHyrule.cs 483](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Overworld/EastHyrule.cs#L483)<br>Proof: Code. Fix: [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6). Fixed in: Next beta.

- **38.** The DumpRooms tool does not compile.<br>Lines in 5.2.5: not claimed<br>Lines in initsu's build: [Program.cs 48](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/DumpRooms/Program.cs#L48)<br>Proof: Run. Fix: [b2dcc0db](https://github.com/TheGobOne/Z2Randomizer/commit/b2dcc0db01db74de5b7a2bb64cb1338fd0ba9205). Fixed in: Next beta.

- **39.** The README in the `Rooms` folder points to a guide that is not in the repository.<br>Lines in 5.2.5: not claimed<br>Lines in initsu's build: [README.txt 20](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Rooms/README.txt#L20)<br>Proof: Code. Fix: [b2dcc0db](https://github.com/TheGobOne/Z2Randomizer/commit/b2dcc0db01db74de5b7a2bb64cb1338fd0ba9205). Fixed in: Next beta.

### How to repeat each bug

The numbers are the numbers in the list. Use each flag string only in the version that it is given for. Generate Spoiler is on in the strings, except in 23 and 31, because most seeds are a different game without it. If your seed code is not the one here, you may have a different game. We also made each seed that has a code here with the unchanged command line tool of that version, and got the same code.

<details>
<summary>Show the steps and seeds</summary>

1. 5.2.5: `RAABvvyhAsnE3RTamjRzs7G8Xt+@vnAXLXrWmAMhAAsADZ`, seed 2. initsu: `RAABvvyhALrSOEEssJmNaDBwWs++jaBZrbnXRBBDhAAsADZ`, seed 1. Each was still running after 5 minutes. This is common: of seeds 1 to 20, 7 in 5.2.5 and 12 in initsu's build were still running after 6 seconds, and the others had finished. The options are Mirror palaces, Short length and two item rooms. In both seeds Palace 1 gets 9 rooms. A Mirror layout with 9 rooms has no place for two item rooms when the boss room is a dead end, and the lower limit in the code is 8.
2. initsu: `RAABvvyhALrSOEEssJmJaDBwUs++jaBZrbnXRBAQAABVAPy`, any seed (we ran 1 to 6). The error is "Item locations must match number of items". Bagu's place follows the option for the other quest items, and the item list follows the option for the letter.
3. initsu: choose the Random% preset, any seed. The error is "The method or operation is not implemented". The preset uses the room pool checkboxes, and `PotentialRoomPools` has no case for them.
4. initsu: `RAABvvyhALrSOEEssJmAaDBwUs++jaBZrbnXRBBDhAAsAHZ`, seed 1. It was still running after 5 minutes. The vanilla Palace 4 starts with two locked doors and has no place for a key before them, so it is refused each time, and the loop has no limit. If all palaces are vanilla, the seeds finish, because the option is then off.
5. initsu: `RAABvvyhALrSOEEssJmPaDBwUs++jaBZrbiaAEEPAACqAeh`, seed 3. It was still running after 5 minutes. Palace 2 has its own Glove here. It is accepted (`Palaces.cs`) although Link can need the Glove to get to the Glove, so the items can never be placed. Our fix has several parts. We put two of them alone in initsu's code. With only the check for the Glove, seeds 3, 6 and 8 finish. With only the change in `Palace.cs`, seed 8 finishes, and 3 and 6 do not. That change is for a locked door that Link cannot get to yet: the whole palace then counts as having no items.
6. initsu: `AAABvvyhALRqJRAAAAmETEiADhH+AAAAACqAAAAAAAAAqZ`, seed 1189 (seed code F 1 4 J F U). The spoiler shows the Magic Key in Palace 6. No key can be reached in that palace, Fairy cannot pass the doors, and small keys from other palaces do not work there. The rule "Palace 6 needs the Magic Key" is set for a place on the map, and the swap moves only the palace. Blocking Rooms In Any Palace is off here. We ran seeds 1 to 1,400. The rule was at another palace in 1,160 of them. In 59 of those the Magic Key was in Palace 6, and in 5 of the 59 there is no way to reach it: seeds 680, 731, 962, 1189 and 1222.
7. initsu: `AAABvvyhAKChiAAAACRAAqByQ#AAAAAAAAAAAAABRy`, seed 1. It was still running after 5 minutes. Every palace needs the Magic Key. The key is in New Kasuto in the east, and the Raft you need to get there is in Palace 3. This fork refuses the mix and says what to change.
8. 5.2.5: `AAABvvyhAsxTOJAoaJmGTvR634g+vwsLkT4LuhSdAAKRBcA`, seed 1. initsu: `AAABvvyhALt3kTALsjKBmqqO@OY+!UssOMVs2AhiyAAnAFuA`, seed 1. Seed 1 did not finish in 5 minutes in either version. With the Standard preset, seeds 1 and 2 in each of the three styles did not finish in 10 seconds with Remove Thunderbird on, and all of them finished with it off. Before the fix, none of 2,000 palaces per style was valid in our test with the v5.0 room pool and a short Great Palace. The palace check needs a Thunderbird room, which this option does not place.
9. 5.2.5: `ZAABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrSmAMhAAsAHZ`, seed 1 (seed code 3 4 5 5 A D). You start with the Candle and the Glove. The spoiler also has the Candle at "Palace 2 (4)" and the Glove at "Palace 4 (6)". initsu: `ZAABvvyhALrSOEEssJmJaDBwUs++jaBZrbnGRBBDhAAsAHZ`, seed 1 (seed code R G Q 8 W L). The spoiler also has the Glove at "Ocean Palace (Palace 5)" and the Candle at "Three Eye Rock Palace (Palace 2)".
10. 5.2.5: `RhABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrWmAMhAAsAHa`, seed 1 (seed code C A 1 I H J). The spoiler has a Cross at "Spell Tower". initsu: `RhABvvyhALrSOEEssJmJaDBwUs++jaBZrbnXRBBDhAAsAHa`, seed 1 (seed code 2 D R F R B). The spoiler has a Cross at "Sunken Pbag Cave". The `return` after the first item (the Candle) also skips the second one.
11. 5.2.5: `yBABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrWmAMhAAsAHa`, seed 3 (seed code 5 O V Q 8 C). You start with the Candle and the Glove. initsu: `yBABvvyhALrSOEEssJmJaDBwUs++jaBZrbnXRBBDhAAsAHa`, seed 1 (seed code I Q 3 L P 2). You start with the Candle and the Boots. The limit is used twice: once for the shared items and once for the Candle and Cross. The tooltip says that the total "will never exceed the limit".
12. 5.2.5: `RAABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrWmCQhAAsAHZ`, seed 4 (seed code 4 X 9 X K V). The spoiler has the Trophy at "Mido Wizard". initsu: `RAABvvyhALrSOEEssJmJaDBwUs++jaBZrbnXREGPAACqAeh`, seed 1 (seed code C O O U G J). The spoiler has the Water at "Ruto Wizard". Both wizards want an item themselves. The list of places to swap with includes the wizards, so a spell item can go to a wizard that was checked before.
13. 5.2.5: `AAABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrWEAMhAAsAHZ`, seed 1 (seed code Q T G 9 X P). initsu: `AAABvvyhALrSOEEssJmJaDBwUs++jaBZrbnVRBBDhAAsAHZ`, seed 1 (seed code L M H U N L). Shuffle Small Items is off here, so the bags keep their size. Both games have three large P-bags and no extra-large one. The spoiler writes "P BAG" for each size, so we read the sizes from the item list of the program (`GetAllCollectables()` of all locations). With Shuffle Small Items on, the sizes are rolled again later. All three caves are read from the address of the west cave (0x4FE2, a large bag). The two east caves are at 0x8ECC and 0x8FB3, and hold extra-large bags. So the shuffle gets three copies of the west item.
14. 5.2.5: `RAABvvyhAsnE3RTamjRis7G8Pt++OnAXOwrWmAMhAAsAHZ`, seed 1 (seed code 7 4 S S N B). initsu: `RAABvvyhALrSOEEssJmJaDBwUs++9aBZ59nXRBBDhAAsAHZ`, seed 1 (seed code 3 C U W N P). Barba has 255 health (ROM offset 0x12952), and one hit does 192. In 5.2.5 the same seed also has a Fokkeru with 228 health (0x1544E). In initsu's build, seed 6 has a Fokkeru with 193 health. The options are Instant Kill with high boss and enemy health. The tooltip says "All sword attacks will instantly kill all enemies".
15. initsu: `RAABvvyhALrSOEEssJmNbDFwUs++jaBZrbnXRBBDhAAsAMZ`, any seed (we ran 1, 2 and 3). `BossRoomsExitToPalace` in the last part of the spoiler is false for every palace. The check looks at the room checkboxes, and a fixed room pool does not set them. So the option works if the v4.0 or v5.0 checkbox was already on.
16. 5.2.5: `AAABvvyhAmLCEAAAAKAAhHA+7AAAAAAAAAAAAAJLGA`, seed 1 (seed code S 4 P N V 1). initsu: `AAABvvyhAKChiAAAACRAAJByQ#AAAAAAAAAAAABAqZ`, seed 1 (seed code 2 4 I L 5 Q). Hold left in North Palace, let go, then hold right. Link slides with the same picture for 98 of the 120 frames that we recorded. Without the option the longest is 8 frames. The table of walking speeds at $93B7 has 5 entries, one for each 8 steps of speed. Above speed $27 the game reads past the table and waits up to 173 frames. The Dash spell sets the same top speed in `DashSpell.s`, but we did not run that.
17. 5.2.5: `AAABvvyhAmLCEAAAAKAAhHA+7AAAAAAAAAAAAAAbGA`, seed 1 (seed code J 4 M F 1 S). initsu: `AAABvvyhAKChiAAAACRAAJByQ#AAAAAAAAAAAAADRy`, seed 1 (seed code T V F O S O). Hold right. At top speed Link changes between speed 24 and 25 each frame, and the original stays at 24. In 120 frames he walked 166 pixels, not 162. The original code at $9402 stops adding speed when Link is at the top. The patch sends that case to the code that adds speed.
18. Any seed. The sample table is in bank 6 of the ROM. Compare the samples that it points to (in the last bank) with the original game. The copies for $917F, $9183 and $9185 are too short (448 of 449 bytes, 277 of 321 and 277 of 385), so they end with other data: 1, 43 and 104 bytes are different. The sample for $9187 is right. The sample for $9189 is copied to $FD00, but the table says $FD40: 203 of 241 bytes are different. (The message of our fix says three samples. It leaves out $917F, where only the last byte is wrong.)
19. Any seed. The sample is 193 bytes at $F300 in bank 7 (ROM offset 0x1F310). In 5.2.5, 25 of the bytes ($F340 to $F358) are code for the elevator boss fix. In initsu's build that code has moved, but the whole sample is marked as free space, and 192 or 193 of the bytes are different in each of our test ROMs. The comment two lines above says "allow code in the ganon laugh sfx but not the hurt sfx". Our fix is for initsu's build. Some Mario Mode seeds in this fork still have the wrong sound. initsu moved the 5.2.5 code away in [de47a9aa](https://github.com/initsu/Z2Randomizer/commit/de47a9aa).
20. 5.2.5: `RAABvvyhAsnE4ZTamjRis7G8Pt+@vnAXLXrWmAMhAAsAHZ`, seed 8 (seed code T 7 L N 5 O). Bagu is at row 17, column 34 of a map with 44 rows and 44 columns. That is the east part, and the hint says north. initsu: `RAABvvyhALrSOXEssJmJaDBwUs++jaBZrbnXRBBDhAAsAHZ`, seed 10 (seed code K M 1 H W P). He is at row 26, column 18. That is the center, and the hint says west. The limits 25 and 50 for rows, and 21 and 42 for columns, fit only the full map size.
21. 5.2.5: `RAABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrWmAthABLAHZ`, seed 10 (seed code 8 4 8 X X U). The hints are "NEW KASUTO HAS THE DOWN STAB" and "GO EAST TO FIND THE UP STAB". The spoiler has Downstab at "Granny's Basement" and Upstab at "Spell Tower", which are both in New Kasuto. initsu: `RAABvvyhALrSOEEssJmJaDBwUs++jaBZrbnXRBVPAAEqAeh`, seed 26 (seed code S L T L M B). The hints are "MIDO HAS THE DOWN STAB" and "GO EAST TO FIND THE UP STAB". Upstab is with the Upstab Guy. The third value for `GenerateHelpfulHint` is `useTownSpecificHints`. The Downstab line a little above it gives "Helpful Hints is Towns Separate". The Upstab line gives "spells are in the shuffle".
22. 5.2.5: `RhABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrWmAMhABLAHa`, seed 14 (seed code C P 4 N W F). initsu: `RhABvvyhALrSOEEssJmJaDBwUs++jaBZrbnXRBBDhABLAHa`, seed 1 (seed code B E D X 7 K). You start with the Candle, and none is in the world. Both games have the hint "NABOORU HAS THE CANDLE", and the text at the fountain in Nabooru is "YOU GOT THE CANDLE". The spoiler has a "P BAG" there in 5.2.5 and a "BLUE JAR" in initsu's build. With Allow Difficulty Levels all texts are written before the starting items are taken out.
23. 5.2.5: `RAABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrWmAMhAAsAHR`. initsu: `RAABvvyhALrSOEEssJmJaDBwUs++jaBZrbnXRBBDhAAsAHR`. In `PalaceRooms.json` we changed the fourth byte of the room data in every room that has it (XOR 0x08). The field is `sideviewData` in 5.2.5 and `sideview` in initsu's build. Seeds 1, 2 and 3 (here without the spoiler) gave different ROMs with the same codes as before. `romHash` is a byte array, and adding it to a text adds the words "System.Byte[]".
24. Close the app. Damage `Settings_v5_1.json`. It is in `%LOCALAPPDATA%\Z2Randomizer`, or in the `Settings` folder next to the program if there is a `portable_mode.txt` (our test had one). Then start the app and close it again. The file now has the default settings. A comment in the code already mentions this problem.
25. Put a file with the name `Sprites` next to the program, in place of the folder. The app stops with an unhandled error and shows no window.
26. The save comes before the `try` block that makes the seed, so nothing handles an error there, and no seed is made.
27. `SelectSaveFolder()` returns null on Cancel, and `?? ""` turns that into an empty folder.
28. The error text has the file name (we saw it in the command line tool). It is not a `UserFacingException`, so the app shows "Error Generating Seed" and "Please report this on the discord". The file name is only in the text from the Copy Error button and in the log file `z2r.log`.
29. With the template `%g-%v-%s`, the names for seeds 1 and 2 are `Z2-5.2.5-1` and `Z2-5.2.5-2`. The code then cuts off what follows the last dot, so both spoilers get the name `Z2-5.2_spoiler.txt`. initsu's build has version 5.2.4 and gives the same spoiler name.
30. The picked sprite is written over the setting itself.
31. 5.2.5: `RAABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrWmAMhAAsAHR`. initsu: `RAABvvyhALrSOEEssJmJaDBwUs++jaBZrbnXRBBDhAAsAHR`. Make seed 1 twice with `-po`, once with `"UpdatedHud": false, "BeamSprite": "DEFAULT"` and once with `true` and `"FIRE"`. The two ROMs are the same. `ApplyOptionsToConfiguration` never reads the two values.
32. Start the command line tool from an empty folder.
33. 5.2.5: `RAABvvyhAsnE3RTamjRAWz4+#51hMFMVs1AFyAAWABuA`, seed 1 (seed code 8 J C M H P). initsu: `RAABvvyhALrSOEEssJmABFdeg+zNhuVvTtJAhiyAAWABuA`, seed 1 (seed code V L K E T F). `PalaceLengths` in the last part of the spoiler says 23 rooms for Palace 5 and 31 for the Great Palace. The palaces have 22 and 29.
34. Compare the text of the tooltip with the code on the other lines.
35. Compare the text of the tooltip with the code on the other lines.
36. Compare the text of the tooltip with the code on the other lines.
37. Compare the text of the tooltip with the code on the other lines.
38. `dotnet build DumpRooms`. The error is CS0200, because `Room.ElevatorScreen` is read only.
39. There is no `docs/Rooms-File-Format.md`.

</details>

### Fixes by initsu, jroweboy and Ellendar

These fixes are in initsu's testing build, so this fork has them too. The descriptions are our short versions of the commits. We did not test these bugs ourselves, except the startup crash.

#### Items and options

| What was fixed | By | Commit |
|---|---|---|
| Starting spells changed the full item shuffle, so an item could lock itself, such as the Medicine in Mido. | initsu | [f1d5a0f2](https://github.com/initsu/Z2Randomizer/commit/f1d5a0f2acebc6d633cd4aa677309e41da339d0f) |
| The check for enough item places counted places that do not change. | initsu | [a1ccfded](https://github.com/initsu/Z2Randomizer/commit/a1ccfdedd2af3d19c2399544c68c3418099e3e15) |
| Starting with quest items changed item places that are not shuffled. | initsu | [b8a9e9ad](https://github.com/initsu/Z2Randomizer/commit/b8a9e9ad94dab6c1eaf4f8c8ad58b577a81a277d) |
| Small items replaced other items with Shuffle Overworld Items off. | initsu | [1c0df486](https://github.com/initsu/Z2Randomizer/commit/1c0df486b655e3ae2cc4d4111fccdc1919d0e207) |
| Items in towns and palaces could be placed twice, or overwrite items that should stay. | initsu | [e4a823af](https://github.com/initsu/Z2Randomizer/commit/e4a823af9e1f2d1c4b900f65840e0373eade2f5a) |
| With a random number of item rooms, extra palace items went to the overworld even if another palace had room. | initsu | [805128d6](https://github.com/initsu/Z2Randomizer/commit/805128d69e228cd663adfe315b45f8f1758e6ea9) |
| Some shuffle options stayed on when Shuffle Overworld Items was off. | initsu | [b77ab0e9](https://github.com/initsu/Z2Randomizer/commit/b77ab0e902b6999c3f4e5d7df0ddf808ea4132fd) |
| The random attack power could never reach its highest value. | initsu | [9a09647b](https://github.com/initsu/Z2Randomizer/commit/9a09647bbfbb9bb7439913c1b9e54c449b68e6d0) |
| The Tanooki gave the wrong spell in a full shuffle (Mario Mode). | initsu | [c3739c2b](https://github.com/initsu/Z2Randomizer/commit/c3739c2bead2a126e008d587f71e59f7f1847495) |

#### Palaces and the overworld

| What was fixed | By | Commit |
|---|---|---|
| With keys per palace, the Great Palace could get locked doors although keys do not carry over to it. | initsu | [59d7c9e6](https://github.com/initsu/Z2Randomizer/commit/59d7c9e6e059b605cf6ee11367972851c17eecf9) |
| Keys Per Palace could put a key in a V5.0 room that should not get one. | initsu | [7f633729](https://github.com/initsu/Z2Randomizer/commit/7f6337298f7f470b3a26703052fd5713870dfa29) |
| No Duplicate Rooms did not see that the miniboss item rooms are copies. | initsu | [dc9cad4e](https://github.com/initsu/Z2Randomizer/commit/dc9cad4e7dd22373cd127aad3edf2bf72a51486f) |
| Reconstructed palaces could get only one side of a two-part room. | initsu | [5f494d96](https://github.com/initsu/Z2Randomizer/commit/5f494d96e68fb7cc6df7665129daa64b7791fe8e) |
| Two-part rooms with a drop, and two-part rooms in Mirror palaces, were placed wrong. | initsu | [14fc60ab](https://github.com/initsu/Z2Randomizer/commit/14fc60ab54d7fe0520bea8eaea6e853a501c4bb2), [1dc92d17](https://github.com/initsu/Z2Randomizer/commit/1dc92d17ff36d044df6802a71435b368dcc56717) |
| Mirrored rooms with fewer than four screens or with energy ball shooters were wrong. The room "benthicKing M13" had overlapping parts. | initsu | [25b0fec6](https://github.com/initsu/Z2Randomizer/commit/25b0fec61ca1e6c730d08090faf70cc66f4cafad), [b6625367](https://github.com/initsu/Z2Randomizer/commit/b66253675fdb0e82e9aa8250d530e128aa006e1c), [5e8319e8](https://github.com/initsu/Z2Randomizer/commit/5e8319e8f2b8ec767c6350989ea18b58ac9ac950) |
| Rooms with three screens had a broken scroll position when Link came in from the right. | initsu | [97b71418](https://github.com/initsu/Z2Randomizer/commit/97b71418f8f325ddc93cab7c5ebc803c4314b852) |
| Raft docks and bridges between continents could have no water next to them. | initsu | [cb305eb2](https://github.com/initsu/Z2Randomizer/commit/cb305eb2d62a0565ad6b6a8d9a0c2fc00fb28171) |
| Rivers, shorelines and island crossings went wrong in some rare cases. | initsu | [931b65a9](https://github.com/initsu/Z2Randomizer/commit/931b65a974a06c11069118daa017f1bb13c7f518) |
| Bridges and other crossings could run too far. | initsu | [0b3f7a85](https://github.com/initsu/Z2Randomizer/commit/0b3f7a85a3f5fbbce7ca4bd113f7f7dd3140e98f), [e61580f6](https://github.com/initsu/Z2Randomizer/commit/e61580f6565af5cb691456e010bbca97dbf8b995) |
| Small locations could end up between a rock and a cave. | initsu | [0dc8920a](https://github.com/initsu/Z2Randomizer/commit/0dc8920a09e90a6a2f6bca7f5b3a049017b68d90) |
| Vanilla-like mountains were placed badly on maps smaller than large. | Ellendar | [4d17c291](https://github.com/initsu/Z2Randomizer/commit/4d17c29140c58df26086b2700fad67199e16685f) |
| Stepping onto the long bridge sideways from the water with Boots started its encounter. | initsu | [9c1878f9](https://github.com/initsu/Z2Randomizer/commit/9c1878f9c67feb25a163c0db66da5e2d8fe720e1) |
| The overworld has less lag. | initsu | [e32cad5e](https://github.com/initsu/Z2Randomizer/commit/e32cad5e8d465b33e99ef62b67c47144c1cb6783) |

#### Bosses, Link and sound

| What was fixed | By | Commit |
|---|---|---|
| Two or more Carocks, Barbas or Thunderbirds in one palace did not work. | initsu | [57b661fe](https://github.com/initsu/Z2Randomizer/commit/57b661fe6ed465fe17da9b239541e3982e9ee126) |
| Rebonack started at the wrong place. | initsu | [c49b3c82](https://github.com/initsu/Z2Randomizer/commit/c49b3c82919f586e4b05be9101431de0517bd198) |
| The game locked up when Rebonack died off the screen and the item did not appear. | initsu | [e3c445ce](https://github.com/initsu/Z2Randomizer/commit/e3c445cebbc04a5ed358238896d3bc40f8dee2f9) |
| A hit from Rebonack on his last frame on the screen kept hurting Link. | initsu | [91a607f6](https://github.com/initsu/Z2Randomizer/commit/91a607f6a30219b62f7740ff0f4a0b4e7a5f3269) |
| Enemies that fall into a pit could still touch Link. | initsu | [dd72b58c](https://github.com/initsu/Z2Randomizer/commit/dd72b58c888fcccf2c192e2adcec900cd7fff28e) |
| Boss health bars were not exact. | initsu | [73bd347f](https://github.com/initsu/Z2Randomizer/commit/73bd347f09a3501d0c5427b8e101aa99be66665b) |
| A start location other than North Palace lost its lives screen and music, and could ignore what you need to get there. | initsu | [7f470a1a](https://github.com/initsu/Z2Randomizer/commit/7f470a1a02499109493b5dcd3cc768a3472c2769) |
| The Kirby sprite had no picture for holding a Triforce. | initsu | [c2cc6e9b](https://github.com/initsu/Z2Randomizer/commit/c2cc6e9b29e638b361189548ae3b18bd252fc9de) |
| Music stuttered while an area loads. | initsu | [ef1ea3ea](https://github.com/initsu/Z2Randomizer/commit/ef1ea3ea63b8315741ab493d249fbc009a1ea063) |
| The last byte of a sound sample was overwritten. | jroweboy | [b35eaa10](https://github.com/initsu/Z2Randomizer/commit/b35eaa10a979822bea1e43d949830515062eff4f) |
| The final palace clear had no custom music. jroweboy's work on the palace clear music also uses TheGobOne's pull requests [467](https://github.com/Ellendar/Z2Randomizer/pull/467) and [469](https://github.com/Ellendar/Z2Randomizer/pull/469). | jroweboy, TheGobOne | [42608fce](https://github.com/initsu/Z2Randomizer/commit/42608fced651e630cb6ac9e9f49c3fefd3ba3cc4) |

#### The app

| What was fixed | By | Commit |
|---|---|---|
| The app crashed at startup without a settings file. | TheGobOne | [a18c7484](https://github.com/initsu/Z2Randomizer/commit/a18c74841f44b773b4b81000d85322e8430b2da9) |
| The Random character sprite always gave Link. | initsu | [2a2d070a](https://github.com/initsu/Z2Randomizer/commit/2a2d070a1e39ba7a7875bf1b8320570d13adbd5b) |
| The browser version showed the wrong font. | initsu | [cec9cbdc](https://github.com/initsu/Z2Randomizer/commit/cec9cbdc58c6b5bdc90e04e720de4a9dc41bbceb) |
| The browser version could keep an old copy, or an error page, after an update. | initsu | [9d7b4748](https://github.com/initsu/Z2Randomizer/commit/9d7b47481ca6379dc936c31ac6146fb5814fb7d4) |
| The app did not show the hash of a custom room pool. | initsu | [5c41bd67](https://github.com/initsu/Z2Randomizer/commit/5c41bd6795902c2ae9e390f168679935444b8e67) |
| The room check report kept its scroll position after a reload. | initsu | [5d734b12](https://github.com/initsu/Z2Randomizer/commit/5d734b12721da0aa3eabd59cc6a148db500fc4ba) |
| Some hashes changed each time the app started. | initsu | [dd054167](https://github.com/initsu/Z2Randomizer/commit/dd0541671bb6e1d42b0857aa693f5b18dfe53037) |
| The YAML library had a known security warning. | initsu | [4bf537ea](https://github.com/initsu/Z2Randomizer/commit/4bf537eaea1472874b528d21b32aeef2a9b8f6a0) |

### Other changes

These are improvements, precautions, and fixes for our own bugs and for a fault of the original game. Some of the commits describe a fault. We did not prove any of them in 5.2.5 or in initsu's build, so we do not claim that.

| What changed | Commit | Fixed in |
|---|---|---|
| Link can no longer skip an encounter tile by turning around at the screen edge (Link Feet). Fairy Feet still works. | [d12d1fe6](https://github.com/TheGobOne/Z2Randomizer/commit/d12d1fe6646f549950f6f7a75d181c510e02f98b) | Beta 2 |
| A window near the top of the screen keeps its colors after Link turns around or is knocked back. The original game has this fault too. | [0aa4c706](https://github.com/TheGobOne/Z2Randomizer/commit/0aa4c706e6f61f59403a228212f5f88dd3ee89a0) | Beta 2 |
| A custom room pool that cannot fill a palace gets up to five more tries before you see an error. | [d59c393d](https://github.com/TheGobOne/Z2Randomizer/commit/d59c393d9754003aca6289d8973b1e793a2b926c) | Beta 2 |
| When the overworld cannot be built, the seed starts over up to three times before it fails. | [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591) | Next beta |
| Maps build faster. | [b2dcc0db](https://github.com/TheGobOne/Z2Randomizer/commit/b2dcc0db01db74de5b7a2bb64cb1338fd0ba9205) | Next beta |
| Chaos palaces have an extra check that every room stays connected. | [311889b7](https://github.com/TheGobOne/Z2Randomizer/commit/311889b72d8621b8bb81f25472d29919b0c7bdc7), [af1bf358](https://github.com/TheGobOne/Z2Randomizer/commit/af1bf3581d59ccb007af169601d6a4ba819bf6ff) | Beta 2 |
| The logic checks the locked doors of a palace that you start in. | [836088ab](https://github.com/TheGobOne/Z2Randomizer/commit/836088abce472767335aac726839f78974ffe5e6) | Next beta |
| Item Guardian no longer repeats an item room layout in one palace, and No Duplicate Rooms knows that Guardian Door Hall is a copy. Both bugs were ours. | [b2dcc0db](https://github.com/TheGobOne/Z2Randomizer/commit/b2dcc0db01db74de5b7a2bb64cb1338fd0ba9205) | Next beta |
| Shots of other bosses never use the wave of the harder Carock. Flute Warp cleans up the stack when an area loads in the same moment. Both are precautions: we have not seen either go wrong in a game. | [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6), [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591) | Next beta |
| When the options do not fit in the game together with Mario Mode, the error names the options to turn off. | [d59c393d](https://github.com/TheGobOne/Z2Randomizer/commit/d59c393d9754003aca6289d8973b1e793a2b926c) | Beta 2 |
| Options that do nothing with your other choices are turned off, such as Dash Always On in Mario Mode. | [b2dcc0db](https://github.com/TheGobOne/Z2Randomizer/commit/b2dcc0db01db74de5b7a2bb64cb1338fd0ba9205) | Next beta |
| Long tooltips wrap, and disabled checkboxes show their tooltip. | [d59c393d](https://github.com/TheGobOne/Z2Randomizer/commit/d59c393d9754003aca6289d8973b1e793a2b926c) | Beta 2 |
| The Hints tab in the light theme and wiki links in the dark theme are easier to read. | [67ddea68](https://github.com/TheGobOne/Z2Randomizer/commit/67ddea680693d9349412286bb2bc5223454e719a), [b2dcc0db](https://github.com/TheGobOne/Z2Randomizer/commit/b2dcc0db01db74de5b7a2bb64cb1338fd0ba9205) | Next beta |
| Lists, number boxes and text boxes have names for screen readers. | [b2dcc0db](https://github.com/TheGobOne/Z2Randomizer/commit/b2dcc0db01db74de5b7a2bb64cb1338fd0ba9205) | Next beta |
| The spoiler map draws the trophy, medicine and child from the item pictures in the ROM. | [b55c00ee](https://github.com/TheGobOne/Z2Randomizer/commit/b55c00ee882817d01080afecdc134fcee38cb083) | Beta 2 |

Fixes that are already in an official release are in the [official changelog](https://github.com/Ellendar/Z2Randomizer/blob/main/PatchNotes.md).

### Known limits

- Some Mario Mode seeds still have the wrong hurt sound for Link.

## Build it yourself

You need Git and the .NET 10 SDK.

```powershell
git clone --recurse-submodules https://github.com/TheGobOne/Z2Randomizer.git
cd Z2Randomizer
dotnet publish CrossPlatformUI.Desktop/CrossPlatformUI.Desktop.csproj -c Release -o build
```

Then run `build\Z2Randomizer.exe`. `dotnet test Tests/Tests.csproj` runs the tests. [CommandLine/README.txt](CommandLine/README.txt) explains the command line tool.

## Help and links

- [Report a bug in a beta](https://github.com/TheGobOne/Z2Randomizer/issues/new). Include the beta name from the title bar, your flag string, the seed and a screenshot if you can.
- [What the options do](https://github.com/Ellendar/Z2Randomizer/wiki/Flags-Reference)
- [FAQ](https://github.com/Ellendar/Z2Randomizer/blob/main/FAQ.md)
- [Discord](https://discord.com/invite/BsK47Nsrde)

## Credits

Digshake ([Twitch](https://www.twitch.tv/digshake)) made the Zelda II Randomizer. The original source is on [Bitbucket](https://bitbucket.org/digshake/z2randomizer/src/master/). Ellendar ([Twitch](https://www.twitch.tv/ellendar)) maintains the official version. initsu makes the development builds that this fork is built on.

[Thanks.md](Thanks.md) names the people who helped with the randomizer. [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) lists the components in the desktop app and their licenses.
