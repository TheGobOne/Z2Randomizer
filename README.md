# Gob Stuff, a Zelda II Randomizer fork

The Zelda II Randomizer shuffles the items, palaces, enemies and maps of Zelda II: The Adventure of Link for the NES, and writes a new ROM to play. Gob Stuff adds a boss rush Great Palace, guarded items and your own room pools. It also fixes bugs that the official version still has.

It is built on the `testing` branch of [initsu/Z2Randomizer](https://github.com/initsu/Z2Randomizer) (commit 7a1f654e). It is not an official release.

## Download and play

You need your own ROM of the original US game.

1. Download the newest `gob-stuff-beta-N` zip for your system from the [Releases page](https://github.com/TheGobOne/Z2Randomizer/releases): Windows, Linux (`linux-x64`), Apple Silicon Mac (`osx-arm64`) or Intel Mac (`osx-x64`).
2. Unzip it to a new folder. Do not use Program Files.
3. Start the app, choose your ROM and your options, then press Generate:
   - Windows: run `Z2Randomizer.exe`. If SmartScreen warns that the app is unrecognized, choose More info, then Run anyway. The beta is not code-signed.
   - Linux: open a terminal in the folder and run `./Z2Randomizer`.
   - Mac: open a terminal in the folder, run `xattr -dr com.apple.quarantine .`, then `./Z2Randomizer`. The app is not signed by Apple.

The Linux and Mac builds are new, and we have not tested them yet.

To bring over settings from beta 2 or the portable Z2R zip, close the app and copy the files from its `Settings` folder into the beta's settings folder: `%LOCALAPPDATA%\Z2Randomizer-gob-stuff` on Windows, `~/.local/share/Z2Randomizer-gob-stuff` on Linux, or `~/Library/Application Support/Z2Randomizer-gob-stuff` on Mac. Also copy your own `RoomPools`, `Rooms`, `Sprites` and `Music` folders into the new program folder. Do not copy `portable_mode.txt`. With that file, the app uses the `Settings` folder beside the program and copies nothing from your normal Z2R.

Do not use flag strings from other Z2R versions. They may not load, or may load with different options.

If you want the official version, get it from [Ellendar/Z2Randomizer](https://github.com/Ellendar/Z2Randomizer/releases/latest).

## Features and changes

### Features

- Gauntlet Great Palace: fight all six bosses from palaces 1 to 6 (Horsehead, Helmethead, Rebonack, Carock, Gooma and Barba) with harder patterns, double health and higher damage to unlock the blue gate to Dark Link and Thunderbird. It is very challenging. Have the Shield and Life spells and enough levels. Set GP Palace Style to Gauntlet. ([How it works](docs/gauntlet-research.md))
- Item Guardian and Boss Guardian: the key door in front of a palace item, or behind a palace boss, becomes a red door. No key opens it and Fairy cannot pass it. It opens when you defeat the enemy guarding it.
- Shuffle Item Guardians: any of the six bosses from palaces 1 to 6 can guard an item in any of those palaces.
- Fire Spell 50/50 Random/Dash: picks Pair With Random or Replace With Dash with an equal chance of each.
- Room pool files and room picker: put your pools in the `RoomPools` folder and pick one under Pool File on the Palaces tab. The Create custom rooms button opens a page where you click rooms to build or edit a pool.
- Gob's Rooms: a hand-picked room pool that comes with the app. Set Room Pool to Custom, then pick `Gob's Rooms.yaml`.
- Linux and Mac builds: release zips are built for Windows, Linux, Apple Silicon Mac and Intel Mac.

### Changes

- Close-range fireballs: stops the close-range trick that kept Barba, Helmethead's flying heads and energy ball shooters from firing when Link stood right next to them.
- Link Feet removed, Fairy Feet kept: leaving a passthrough area faces Link toward the side he left through, so turning around on the exit frame no longer skips tiles. Fairy is left unchanged.
- Dragon head at Palace 6: adds a dragon head statue at Palace 6's entrance so you can tell it apart from Palace 3 at the door.

The fork also has everything in initsu's testing build, such as Keys Per Palace, Locked Doors Block Fairy, Coastal Islands, custom rooms and the aaron% room pool, and pmcneill's Random (Euclidean, Per Palace) palace style. The [changelog](PatchNotes.md) lists them.

## Fixes

This part is for players and also for Ellendar and initsu. The bugs are sorted by how serious we think they are, with the most serious first. Each bug keeps its number, so the numbers are not in order.

### Bugs in 5.2.5 and in initsu's testing build

TheGobOne fixed these bugs in this fork. A bug is listed for a version only if we saw it in a run of that version or found it in its code.

- 5.2.5 is Ellendar's official release. The linked lines are the same in the newest [`main`](https://github.com/Ellendar/Z2Randomizer/commit/450c5503455718067873a4b7e6d54bf39696aa2c) (checked on 2026-12-27). We made the test seeds with 5.2.5, not with `main`.
- initsu's build is the `testing` branch. Unless a row says f58a434f or 7a1f654e, the links and runs are for [495c885e](https://github.com/initsu/Z2Randomizer/commit/495c885efea187152ebd97d87296a4a745aa5733), the newest commit when we checked on 2026-12-27. Since then `testing` moved to [7a1f654e](https://github.com/initsu/Z2Randomizer/commit/7a1f654e7e362393301bce0b77eb1fa1871a4efd). The bugs that it fixes are no longer listed. Also not listed: bugs 15, 17, 18 and 21 (left out as minor), and bugs 11 and 25 (the maintainers do not count them as bugs); they still happen in 7a1f654e. We ran bugs 12, 26 and 38 again in 7a1f654e, and they still happen there. For the other rows we compared the code: the code that causes the bug is the same in 7a1f654e.
- The links go to the lines that cause the bug, in that version. A dash means that we do not claim the bug for that version.
- Proof: "Run" means that we ran the code of that version and saw the bug. "Code" means that we only read the code.
- Fixed in: "Beta 2" means beta 2 or an earlier beta. "Beta 3", "Beta 5" and "Beta 6" mean that the fix is new or updated in that beta.

#### Critical: no seed, or a seed you cannot finish

| # | Bug | Lines in 5.2.5 | Lines in initsu's build | Proof | Fix | Fixed in |
|---|---|---|---|---|---|---|
| 45 | With Item Rooms Per Palace on Zero, shuffled palace items not mixed with the overworld, and Shuffle Starting Items on, seeds never finish (7a1f654e). | – | [RandomizerConfiguration.cs 1786-1794](https://github.com/initsu/Z2Randomizer/blob/7a1f654e7e362393301bce0b77eb1fa1871a4efd/RandomizerCore/RandomizerConfiguration.cs#L1786-L1794)<br>[RandomizerConfiguration.cs 1810](https://github.com/initsu/Z2Randomizer/blob/7a1f654e7e362393301bce0b77eb1fa1871a4efd/RandomizerCore/RandomizerConfiguration.cs#L1810) | Code | [4c219a6d](https://github.com/TheGobOne/Z2Randomizer/commit/4c219a6df201cf7662bafd8590acf761c9840192) | Beta 5 |

#### High: an option, a hint or the app does the wrong thing

| # | Bug | Lines in 5.2.5 | Lines in initsu's build | Proof | Fix | Fixed in |
|---|---|---|---|---|---|---|
| 26 | Different generated ROMs can show the same seed code. In 5.2.5 the ROM is turned into the text `System.Byte[]`, so the ROM never changes the code. In initsu's build the code uses the ROM from before the palace rooms are added, so changed rooms do not change it. | [Hyrule.cs 561](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Hyrule.cs#L561) | [Hyrule.cs 419](https://github.com/initsu/Z2Randomizer/blob/f58a434f1a00f22a126b343abe2e61affb772eef/RandomizerCore/Hyrule.cs#L419) | Run | [7763dae0](https://github.com/TheGobOne/Z2Randomizer/commit/7763dae04b5c3f5523f54b1589bb2399ca6f30cf)<br>[e547101d](https://github.com/TheGobOne/Z2Randomizer/commit/e547101dc9f06d9c2789cb709eb388efc16c4fee)<br>[c8c2eed0](https://github.com/TheGobOne/Z2Randomizer/commit/c8c2eed01cb0d5df703a466ae8bd048be06a994b) | Beta 2 to beta 4. Fixed again in beta 5, updated in beta 6. |
| 46 | Five bundled palace rooms have wrong tool or door rules (`easternShadow M3`, `eunosRooms M27`, `Vanilla P4 M17 (Mirrored)`, and `winterSolsticeGP M1`/`M5`) (7a1f654e). | – | [v4_0.json 2793](https://github.com/initsu/Z2Randomizer/blob/7a1f654e7e362393301bce0b77eb1fa1871a4efd/RandomizerCore/BundledRooms/v4_0.json#L2793)<br>[v4_0.json 2840](https://github.com/initsu/Z2Randomizer/blob/7a1f654e7e362393301bce0b77eb1fa1871a4efd/RandomizerCore/BundledRooms/v4_0.json#L2840)<br>[SGL2026.yaml 181](https://github.com/initsu/Z2Randomizer/blob/7a1f654e7e362393301bce0b77eb1fa1871a4efd/RandomizerCore/BundledRooms/SGL2026.yaml#L181) | Code | [42f28456](https://github.com/TheGobOne/Z2Randomizer/commit/42f2845648a2e255da28d956a06c517829be04c9) | Beta 5 |
| 27 | A settings file that cannot be read is replaced with the defaults, without a message. | [App.axaml.cs 86](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/App.axaml.cs#L86)<br>[App.axaml.cs 168](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/App.axaml.cs#L168) | [App.axaml.cs 86](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/App.axaml.cs#L86)<br>[App.axaml.cs 168](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/App.axaml.cs#L168) | Run (5.2.5) | [af1bf358](https://github.com/TheGobOne/Z2Randomizer/commit/af1bf3581d59ccb007af169601d6a4ba819bf6ff)<br>[c8c2eed0](https://github.com/TheGobOne/Z2Randomizer/commit/c8c2eed01cb0d5df703a466ae8bd048be06a994b) | Beta 2, updated in beta 6 |
| 12 | With Allow Difficulty Levels, Shuffle Starting Items can give two items when the limit is one. | [RandomizerConfiguration.cs 945-946](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/RandomizerConfiguration.cs#L945-L946)<br>[RandomizerConfiguration.cs 1612](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/RandomizerConfiguration.cs#L1612) | [RandomizerConfiguration.cs 1035-1036](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/RandomizerConfiguration.cs#L1035-L1036)<br>[RandomizerConfiguration.cs 1709](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/RandomizerConfiguration.cs#L1709) | Run | [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591)<br>[314800b8](https://github.com/TheGobOne/Z2Randomizer/commit/314800b8bf16627ffc409c5ecd159291c23249f3) | Beta 3 |
| 32 | A file name template without `.nes` can make the spoiler of one seed overwrite another. | [GenerateRomViewModel.cs 108](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L108) | [GenerateRomViewModel.cs 117](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L117) | Code | [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6)<br>[a4acd191](https://github.com/TheGobOne/Z2Randomizer/commit/a4acd191e2c566c0496e711ace38b0c82bf2fecd) | Beta 3, changed in beta 5 |
| 28 | The app closes without a message when it cannot make its folders. | [Program.cs 32](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI.Desktop/Program.cs#L32)<br>[DesktopFileService.cs 43-45](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/Desktop.Common/DesktopFileService.cs#L43-L45) | [Program.cs 30](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI.Desktop/Program.cs#L30)<br>[DesktopFileService.cs 45-47](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/Desktop.Common/DesktopFileService.cs#L45-L47) | Run (5.2.5) | [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591)<br>[3a41f2c9](https://github.com/TheGobOne/Z2Randomizer/commit/3a41f2c9e604e510e8074b18046d41ec66b56bb5) | Beta 3, changed in beta 5 |
| 29 | If the settings cannot be saved, no seed is made. | [GenerateRomViewModel.cs 76](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L76) | [GenerateRomViewModel.cs 75](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L75) | Code | [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591) | Beta 3 |

#### Medium: a small problem, or a problem in a tool

| # | Bug | Lines in 5.2.5 | Lines in initsu's build | Proof | Fix | Fixed in |
|---|---|---|---|---|---|---|
| 30 | Cancel in Choose ROM Save Folder clears the folder that was set. | [RandomizerViewModel.cs 102](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/ViewModels/RandomizerViewModel.cs#L102) | [RandomizerViewModel.cs 103](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/ViewModels/RandomizerViewModel.cs#L103) | Code | [b2dcc0db](https://github.com/TheGobOne/Z2Randomizer/commit/b2dcc0db01db74de5b7a2bb64cb1338fd0ba9205) | Beta 3 |
| 33 | The Random character sprite is replaced by its first pick, so the next seeds use the same sprite. | – | [GenerateRomViewModel.cs 100](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L100) | Code | [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591) | Beta 3 |
| 35 | The arrow keys do not move between the tabs of the app. | [MultiRowTabsPanel.cs 13](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/Views/MultiRowTabsPanel.cs#L13) | [MultiRowTabsPanel.cs 13](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/Views/MultiRowTabsPanel.cs#L13) | Run | [e6dcc3ee](https://github.com/TheGobOne/Z2Randomizer/commit/e6dcc3ee18592dbe9854f7684c9407180e2191e9) | Beta 3 |
| 31 | The error window does not say which music file is broken. | [Music.cs 313](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Music.cs#L313)<br>[GenerateRomViewModel.cs 176](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L176) | [Music.cs 315](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Music.cs#L315)<br>[GenerateRomViewModel.cs 187](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L187) | Code | [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591) | Beta 3 |
| 34 | The command line tool cannot read `Sample.json`, the example settings file. | [Sample.json 4](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Sample.json#L4)<br>[Sample.json 105](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Sample.json#L105) | [Sample.json 4](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CommandLine/Sample.json#L4)<br>[Sample.json 106](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CommandLine/Sample.json#L106) | Run | [381f5436](https://github.com/TheGobOne/Z2Randomizer/commit/381f5436300c2517b6b8d9a10b9b84d8dcbf4b15) | Beta 3 |
| 36 | The command line tool ignores Updated HUD and Beam Sprite. | [PlayerOptions.cs 22](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Models/PlayerOptions.cs#L22)<br>[PlayerOptions.cs 43](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Models/PlayerOptions.cs#L43) | [PlayerOptions.cs 22](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CommandLine/Models/PlayerOptions.cs#L22)<br>[PlayerOptions.cs 45](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CommandLine/Models/PlayerOptions.cs#L45) | Run | [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6) | Beta 3 |

#### Low: only sound, looks, text or a leftover file

| # | Bug | Lines in 5.2.5 | Lines in initsu's build | Proof | Fix | Fixed in |
|---|---|---|---|---|---|---|
| 19 | The laugh at game over plays wrong data. | [ROM.cs 421-440](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/ROM.cs#L421-L440)<br>[Init.s 117-118](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Asm/Init.s#L117-L118) | [ROM.cs 414-433](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/ROM.cs#L414-L433)<br>[Init.s 118-119](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Asm/Init.s#L118-L119) | Run | [d151507c](https://github.com/TheGobOne/Z2Randomizer/commit/d151507c34a4df863c71838326c1ace37d741ba7) | Beta 2 |
| 47 | With Change Palace Palettes on, the Great Palace entrance window and curtain colors write to the wrong color table. | [ROM.cs 43-44](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/ROM.cs#L43-L44) | [ROM.cs 37-38](https://github.com/initsu/Z2Randomizer/blob/7a1f654e7e362393301bce0b77eb1fa1871a4efd/RandomizerCore/ROM.cs#L37-L38) | Code | [f55ede57](https://github.com/TheGobOne/Z2Randomizer/commit/f55ede57536e970e86340de40e219fc62f6f2bb9) | Beta 5 |
| 38 | The spoiler has the wrong number of rooms for shortened vanilla palaces. | [RandomizerConfiguration.cs 998](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/RandomizerConfiguration.cs#L998) | [RandomizerConfiguration.cs 1119](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/RandomizerConfiguration.cs#L1119) | Run | [67ddea68](https://github.com/TheGobOne/Z2Randomizer/commit/67ddea680693d9349412286bb2bc5223454e719a)<br>[e0ac3883](https://github.com/TheGobOne/Z2Randomizer/commit/e0ac3883ae7be7d1598a1c34e0464dffdf23300b) | Beta 3, changed in beta 5 |
| 39 | Tooltip: "each enemy type will have between 50% and 150%" of its health. That is right only for Medium. Wide, for example, is 25% to 300%. | [Resources.resx 227](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/Lang/Resources.resx#L227)<br>[EnumTypes.cs 160-168](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/EnumTypes.cs#L160-L168) | [Resources.resx 249](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/Lang/Resources.resx#L249)<br>[EnumTypes.cs 204-216](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/EnumTypes.cs#L204-L216) | Code | [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6) | Beta 3 |
| 40 | Tooltip: Randomize (High) defense says 75% to 100% damage. The code uses 50% to 100%. | [Resources.resx 487](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/Lang/Resources.resx#L487)<br>[EnumTypes.cs 127](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/EnumTypes.cs#L127) | [Resources.resx 558](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/Lang/Resources.resx#L558)<br>[EnumTypes.cs 170](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/EnumTypes.cs#L170) | Code | [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6) | Beta 3 |
| 41 | Tooltip: the P-bag caves have "2 medium and 1 large" bags. They have 1 large and 2 extra-large. | [Resources.resx 341](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/Lang/Resources.resx#L341)<br>[Hyrule.cs 685-687](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Hyrule.cs#L685-L687) | [Resources.resx 375](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/Lang/Resources.resx#L375)<br>[Hyrule.cs 777-779](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Hyrule.cs#L777-L779) | Code | [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6) | Beta 3 |
| 42 | Tooltip: "0-2 of the path blocks on the east may be rocks". The code blocks a cave or a path, and never both. | [Resources.resx 537](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/Lang/Resources.resx#L537)<br>[EastHyrule.cs 723](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Overworld/EastHyrule.cs#L723)<br>[EastHyrule.cs 727](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Overworld/EastHyrule.cs#L727) | [Resources.resx 614](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/Lang/Resources.resx#L614)<br>[EastHyrule.cs 479](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Overworld/EastHyrule.cs#L479)<br>[EastHyrule.cs 483](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Overworld/EastHyrule.cs#L483) | Code | [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6) | Beta 3 |
| 37 | A file `internal.log` is left in the folder that the program was started from. | [nlog.config 6](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/nlog.config#L6) | [nlog.config 6](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/nlog.config#L6) | Run | [67ddea68](https://github.com/TheGobOne/Z2Randomizer/commit/67ddea680693d9349412286bb2bc5223454e719a) | Beta 3 |
| 44 | The README in the `Rooms` folder points to a guide that is not in the repository. | – | [README.txt 20](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Rooms/README.txt#L20) | Code | [b2dcc0db](https://github.com/TheGobOne/Z2Randomizer/commit/b2dcc0db01db74de5b7a2bb64cb1338fd0ba9205) | Beta 3 |

### How to repeat each bug

The numbers are the numbers in the tables. Use each flag string only in the version that it is given for. Generate Spoiler is on in the strings, except in 26 and 36, because most seeds are a different game without it. If your seed code is not the one here, you may have a different game. We also made each seed that has a code here with the unchanged command line tool of that version, and got the same code.

<details>
<summary>Show the steps and seeds</summary>

- Bug 12: 5.2.5: `yBABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrWmAMhAAsAHa`, seed 3 (seed code 5 O V Q 8 C). You start with the Candle and the Glove. initsu: `yBABvvyhALrSOEEssJmJaDBwUs++jaBZrbnXRBBDhAAsAHa`, seed 1 (seed code I Q 3 L P 2). You start with the Candle and the Boots. The limit is used twice: once for the shared items and once for the Candle and Cross. The tooltip says that the total "will never exceed the limit".
- Bug 19: Any seed. The sample table is in bank 6 of the ROM. Compare the samples that it points to (in the last bank) with the original game. The copies for $917F, $9183 and $9185 are too short (448 of 449 bytes, 277 of 321 and 277 of 385), so they end with other data: 1, 43 and 104 bytes are different. The sample for $9187 is right. The sample for $9189 is copied to $FD00, but the table says $FD40: 203 of 241 bytes are different. (The message of our fix says three samples. It leaves out $917F, where only the last byte is wrong.)
- Bug 26: 5.2.5: `RAABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrWmAMhAAsAHR`. initsu's 495c885e: `RAABvvyhALrSOEEssJmJaDBwUs++jaBZrbnXRBBDhAAsAHR`. In `PalaceRooms.json` we changed the fourth byte of the room data in every room that has it (XOR 0x08). The field is `sideviewData` in 5.2.5 and `sideview` in initsu's build. Seeds 1, 2 and 3 (here without the spoiler) gave different ROMs with the same codes as before. In both versions `romHash` is a byte array, and adding it to a text adds the words "System.Byte[]". In f58a434f we made the same change to `sideview`: seeds 1 and 2 of `AAABvvyhAKChiAAAACRSJCEAPAg!AABCAARAAAAAAAECA` gave different ROMs with the same codes.
- Bug 27: Close the app. Damage `Settings_v5_1.json`. It is in `%LOCALAPPDATA%\Z2Randomizer`, or in the `Settings` folder next to the program if there is a `portable_mode.txt` (our test had one). Then start the app and close it again. The file now has the default settings. A comment in the code already mentions this problem.
- Bug 28: Put a file with the name `Sprites` next to the program, in place of the folder. The app stops with an unhandled error and shows no window.
- Bug 29: The save comes before the `try` block that makes the seed, so nothing handles an error there, and no seed is made.
- Bug 30: `SelectSaveFolder()` returns null on Cancel, and `?? ""` turns that into an empty folder.
- Bug 31: The error text has the file name (we saw it in the command line tool). It is not a `UserFacingException`, so the app shows "Error Generating Seed" and "Please report this on the discord". The file name is only in the text from the Copy Error button and in the log file `z2r.log`.
- Bug 32: With the template `%g-%v-%s`, the names for seeds 1 and 2 are `Z2-5.2.5-1` and `Z2-5.2.5-2`. The code then cuts off what follows the last dot, so both spoilers get the name `Z2-5.2_spoiler.txt`. initsu's build has version 5.2.4 and gives the same spoiler name.
- Bug 33: The picked sprite is written over the setting itself.
- Bug 34: Start the tool with `-c Sample.json`. It stops with "The JSON value could not be converted" for `AttackEffectiveness`. With that value changed to `"VANILLA"`, it stops the same way for `ShuffleEnemyHP`, which is now a list of choices and not true or false. With both changed to `"VANILLA"`, 5.2.5 makes the seed. initsu's build (495c885e) then stops with "The method or operation is not implemented", because the file uses the room pool checkboxes. initsu fixed that error in f58a434f.
- Bug 35: Select the tab Presets and press the right arrow key. The focus stays on Presets. We started the app code of each version in a test program and sent it the keys: right, down and End did nothing, although there are tabs in those directions. The same test on our fixed code goes to the other tabs. In Avalonia, the UI library, a tab control moves with the arrow keys if its panel is an `INavigableContainer`. This panel is only a `Panel`.
- Bug 36: 5.2.5: `RAABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrWmAMhAAsAHR`. initsu: `RAABvvyhALrSOEEssJmJaDBwUs++jaBZrbnXRBBDhAAsAHR`. Make seed 1 twice with `-po`, once with `"UpdatedHud": false, "BeamSprite": "DEFAULT"` and once with `true` and `"FIRE"`. The two ROMs are the same. `ApplyOptionsToConfiguration` never reads the two values.
- Bug 37: Start the command line tool from an empty folder.
- Bug 38: 5.2.5: `RAABvvyhAsnE3RTamjRAWz4+#51hMFMVs1AFyAAWABuA`, seed 1 (seed code 8 J C M H P). initsu: `RAABvvyhALrSOEEssJmABFdeg+zNhuVvTtJAhiyAAWABuA`, seed 1 (seed code V L K E T F). `PalaceLengths` in the last part of the spoiler says 23 rooms for Palace 5 and 31 for the Great Palace. The palaces have 22 and 29. In our fork, `PalaceLengths` is the rolled length too, and a new line "Rooms" at each palace has the real number.
- Bug 39: Compare the text of the tooltip with the code on the other lines.
- Bug 40: Compare the text of the tooltip with the code on the other lines.
- Bug 41: Compare the text of the tooltip with the code on the other lines.
- Bug 42: Compare the text of the tooltip with the code on the other lines.
- Bug 44: There is no `docs/Rooms-File-Format.md`.
- Bug 45: In `7a1f654e`, `PalaceItemRoomCount.ZERO` sets every palace's maximum to 0, while unmixed palace items loop until the six palaces have 6 item rooms in total. Shuffle Starting Items lets that mix pass `CheckForFlagConflicts`, so `AssignPalaceItemCounts` never finishes. Introduced in `18d033e8` (not in 5.2.5 or `495c885e`).
- Bug 46: In `7a1f654e`, `easternShadow M3` allows Glove alone from the elevator, `eunosRooms M27` puts its Glove rule on an east exit that the room does not have, `Vanilla P4 M17 (Mirrored)` has no rules, and `winterSolsticeGP M1` and `M5` accept Glove or Downstab instead of both.
- Bug 47: `inWindows[6]` and `inCurtains[6]` point to `0x14027` and `0x1402B` instead of `0x14037` and `0x1403B`.

</details>

### Known limits

- Mario Mode seeds have the wrong hurt sound for Link. In beta 4, only some of them do.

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
