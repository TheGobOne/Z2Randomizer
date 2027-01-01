# Gob Stuff, a Zelda II Randomizer fork

The Zelda II Randomizer shuffles the items, palaces, enemies and maps of Zelda II: The Adventure of Link for the NES, and writes a new ROM to play. Gob Stuff adds a boss rush Great Palace, guarded items and your own room pools. It also fixes bugs that the official version still has.

It is built on the `testing` branch of [initsu/Z2Randomizer](https://github.com/initsu/Z2Randomizer) (commit 4d58446e). It is not an official release.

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
- initsu's build is the `testing` branch. The links and runs are for [495c885e](https://github.com/initsu/Z2Randomizer/commit/495c885efea187152ebd97d87296a4a745aa5733), the newest commit when we checked on 2026-12-27. Since then `testing` moved to [4d58446e](https://github.com/initsu/Z2Randomizer/commit/4d58446e4b39451f8fac9cb95f9da3a245c71277). Bugs that it fixed, or that the maintainers marked as won't-fix or not bugs, are no longer listed. For the remaining rows, the code that causes the bug is the same in 4d58446e.
- The links go to the lines that cause the bug, in that version. A dash means that we do not claim the bug for that version.
- Proof: "Run" means that we ran the code of that version and saw the bug. "Code" means that we only read the code.
- Fixed in: "Beta 3" means that the fix is new in beta 3.

#### Critical: crashes or makes a seed unbeatable

| # | Bug | Lines in 5.2.5 | Lines in initsu's build | Proof | Fix | Fixed in |
|---|---|---|---|---|---|---|
| 48 | **NEW** Every seed without a custom room pool crashes with a null reference error. | – | [Hyrule.cs 419](https://github.com/initsu/Z2Randomizer/blob/4d58446e4b39451f8fac9cb95f9da3a245c71277/RandomizerCore/Hyrule.cs#L419) | Run | [e547101d](https://github.com/TheGobOne/Z2Randomizer/commit/e547101dc9f06d9c2789cb709eb388efc16c4fee) (kept in merge [b9a68d45](https://github.com/TheGobOne/Z2Randomizer/commit/b9a68d45b826feda3d32c78d38f458153c47d930)) | Beta 6 |

#### High: an option, a hint or the app does the wrong thing

| # | Bug | Lines in 5.2.5 | Lines in initsu's build | Proof | Fix | Fixed in |
|---|---|---|---|---|---|---|
| 49 | **NEW** In `Tetris Block Clips`, the room's top-level Fairy rule bypasses its `KEY` rule, so Keys Per Palace counts the floor key as reachable with Fairy alone even though Fairy cannot pick up keys. | – | [v5_0.json 10-21](https://github.com/initsu/Z2Randomizer/blob/4d58446e4b39451f8fac9cb95f9da3a245c71277/RandomizerCore/BundledRooms/v5_0.json#L10-L21) | Run | [4aec6ee7](https://github.com/TheGobOne/Z2Randomizer/commit/4aec6ee7e4eb109fe8a8e2066d9a200b8587cc31)<br>[793dc519](https://github.com/TheGobOne/Z2Randomizer/commit/793dc519010f18a66aa44232dae701f8bdad1680) | Beta 7 |
| 12 | With Allow Difficulty Levels, Shuffle Starting Items can give two items when the limit is one. | [RandomizerConfiguration.cs 945-946](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/RandomizerConfiguration.cs#L945-L946)<br>[RandomizerConfiguration.cs 1612](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/RandomizerConfiguration.cs#L1612) | [RandomizerConfiguration.cs 1035-1036](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/RandomizerConfiguration.cs#L1035-L1036)<br>[RandomizerConfiguration.cs 1709](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/RandomizerConfiguration.cs#L1709) | Run | [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591)<br>[314800b8](https://github.com/TheGobOne/Z2Randomizer/commit/314800b8bf16627ffc409c5ecd159291c23249f3) | Beta 3 |

#### Medium: a small problem, or a problem in a tool

| # | Bug | Lines in 5.2.5 | Lines in initsu's build | Proof | Fix | Fixed in |
|---|---|---|---|---|---|---|
| 50 | **NEW** In the command line tool, generating from a JSON config file (`-c`) can produce a ROM that does not match the flag string it prints. Passing both `-f` and `-c` also generates from `-c` while putting `-f` in the output file name. | [Program.cs 66](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Program.cs#L66)<br>[Program.cs 107-110](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Program.cs#L107-L110) | [Program.cs 64](https://github.com/initsu/Z2Randomizer/blob/4d58446e4b39451f8fac9cb95f9da3a245c71277/CommandLine/Program.cs#L64)<br>[Program.cs 105-108](https://github.com/initsu/Z2Randomizer/blob/4d58446e4b39451f8fac9cb95f9da3a245c71277/CommandLine/Program.cs#L105-L108) | Run | [4aec6ee7](https://github.com/TheGobOne/Z2Randomizer/commit/4aec6ee7e4eb109fe8a8e2066d9a200b8587cc31) | Beta 7 |
| 51 | **NEW** The command line tool accepts `"Sprite": "Random"` in player options (`-po`) but always writes vanilla Link. | [PlayerOptionsService.cs 44](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/PlayerOptionsService.cs#L44)<br>[PlayerOptionsService.cs 92](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/PlayerOptionsService.cs#L92) | [PlayerOptionsService.cs 36](https://github.com/initsu/Z2Randomizer/blob/4d58446e4b39451f8fac9cb95f9da3a245c71277/CommandLine/PlayerOptionsService.cs#L36)<br>[PlayerOptionsService.cs 89](https://github.com/initsu/Z2Randomizer/blob/4d58446e4b39451f8fac9cb95f9da3a245c71277/CommandLine/PlayerOptionsService.cs#L89) | Run | [4aec6ee7](https://github.com/TheGobOne/Z2Randomizer/commit/4aec6ee7e4eb109fe8a8e2066d9a200b8587cc31) | Beta 7 |
| 31 | The error window does not say which music file is broken. | [Music.cs 313](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Music.cs#L313)<br>[GenerateRomViewModel.cs 176](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L176) | [Music.cs 315](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/RandomizerCore/Music.cs#L315)<br>[GenerateRomViewModel.cs 187](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CrossPlatformUI/ViewModels/GenerateRomViewModel.cs#L187) | Code | [09b2534d](https://github.com/TheGobOne/Z2Randomizer/commit/09b2534dcca0d0cf93a8af833f932e98d0365591) | Beta 3 |
| 34 | The command line tool cannot read `Sample.json`, the example settings file. | [Sample.json 4](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Sample.json#L4)<br>[Sample.json 105](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Sample.json#L105) | [Sample.json 4](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CommandLine/Sample.json#L4)<br>[Sample.json 106](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CommandLine/Sample.json#L106) | Run | [381f5436](https://github.com/TheGobOne/Z2Randomizer/commit/381f5436300c2517b6b8d9a10b9b84d8dcbf4b15) | Beta 3 |
| 36 | The command line tool ignores Updated HUD and Beam Sprite. | [PlayerOptions.cs 22](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Models/PlayerOptions.cs#L22)<br>[PlayerOptions.cs 43](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Models/PlayerOptions.cs#L43) | [PlayerOptions.cs 22](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CommandLine/Models/PlayerOptions.cs#L22)<br>[PlayerOptions.cs 45](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CommandLine/Models/PlayerOptions.cs#L45) | Run | [e7ea6891](https://github.com/TheGobOne/Z2Randomizer/commit/e7ea6891e8491dda69bc983b79074f17af5b0bf6) | Beta 3 |

### How to repeat each bug

The numbers are the numbers in the tables. Use each flag string only in the version that it is given for. Generate Spoiler is on in the strings, except in 36, because most seeds are a different game without it. If your seed code is not the one here, you may have a different game. We also made each seed that has a code here with the unchanged command line tool of that version, and got the same code.

<details>
<summary>Show the steps and seeds</summary>

- Bug 48: initsu (`4d58446e`): generate any seed whose Room Pool is not Custom (for example, `RoomPoolOption: "V5_0"`, seed 5). `Hyrule.cs` line 419 calls `roomPool!.GetDeterministicHash()`, which throws `NullReferenceException` because `roomPool` is `null` whenever a custom pool is not loaded. `CalculateHash` already ignores `null`, so `roomPool?.GetDeterministicHash()` fixes it. (Our fork was never hit by this because merge `b9a68d45` kept `CalculateRomHash()` from `e547101d` instead of taking line 419, which is why GitHub's diff for `b9a68d45` does not show the line.)
- Bug 49: initsu (`4d58446e`): `Tetris Block Clips` (`v5_0.json` lines 10 to 21) puts `"GLOVE"` and `"FAIRY"` at the top level alongside its `KEY` rule. Because `Requirements.AreSatisfiedBy` checks top-level entries first and returns `true`, `KeyIsAccessible` returns `true` for Fairy alone (and never evaluates the `KEY` entry). Verified in Mesen: Fairy flies over the floor key without picking it up, and without Glove Link cannot break the blocks to reach it, while Glove alone can reach the key via running 3-tile jumps. Moving `"GLOVE"` and `"FAIRY"` into a `target: "EXIT"` entry and requiring `"GLOVE"` for `target: "KEY"` fixes it.
- Bug 50: initsu (`827d07cb`, identical `CommandLine/` to `4d58446e`): the command line tool has two mismatches between `-c` (JSON config file) and `-f` (flag string). First, when you generate with `-c`, the tool does not normalize the loaded config through `CopyThroughFlags()` like the desktop app does. Hidden or disabled options in the JSON (such as `IncludeV4_0Rooms: null`, `IncludeV5_0Rooms: null`, `IncludeVanillaRooms: null` when `RoomPoolOption` is `"V5_0"`) still draw random numbers during generation, so regenerating later with `-f` and the flag string that `-c` printed produces a different ROM (verified on seed 5: `-c` printed `AAABvvyhAKChiAAAACRaqCEAPAg!AAAAAAAAAAAAACiA`, and running `-f` with that exact string and seed 5 differed by 7,512 bytes). Second, if you pass both `-f` and `-c`, the tool builds the ROM from `-c` but puts the `-f` flag string in the saved ROM file name.
- Bug 51: with custom sprites in the `Sprites` folder, run the command line tool with `-po` set to `"Sprite": "Random"`. `PlayerOptionsService` accepts `"Random"` (`CharacterSprite.RANDOM`, whose `Patch` is `null`) and passes it straight to `configuration.Sprite` without picking a concrete sprite, so every run writes vanilla Link (verified on 3 runs with 89 custom sprites).
- Bug 12: 5.2.5: `yBABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrWmAMhAAsAHa`, seed 3 (seed code 5 O V Q 8 C). You start with the Candle and the Glove. initsu: `yBABvvyhALrSOEEssJmJaDBwUs++jaBZrbnXRBBDhAAsAHa`, seed 1 (seed code I Q 3 L P 2). You start with the Candle and the Boots. The limit is used twice: once for the shared items and once for the Candle and Cross. The tooltip says that the total "will never exceed the limit".
- Bug 31: The error text has the file name (we saw it in the command line tool). It is not a `UserFacingException`, so the app shows "Error Generating Seed" and "Please report this on the discord". The file name is only in the text from the Copy Error button and in the log file `z2r.log`.
- Bug 34: Start the tool with `-c Sample.json`. It stops with "The JSON value could not be converted" for `AttackEffectiveness`. With that value changed to `"VANILLA"`, it stops the same way for `ShuffleEnemyHP`, which is now a list of choices and not true or false. With both changed to `"VANILLA"`, 5.2.5 makes the seed. initsu's build (495c885e) then stops with "The method or operation is not implemented", because the file uses the room pool checkboxes. initsu fixed that error in f58a434f.
- Bug 36: 5.2.5: `RAABvvyhAsnE3RTamjRis7G8Pt+@vnAXLXrWmAMhAAsAHR`. initsu: `RAABvvyhALrSOEEssJmJaDBwUs++jaBZrbnXRBBDhAAsAHR`. Make seed 1 twice with `-po`, once with `"UpdatedHud": false, "BeamSprite": "DEFAULT"` and once with `true` and `"FIRE"`. The two ROMs are the same. `ApplyOptionsToConfiguration` never reads the two values.

</details>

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
