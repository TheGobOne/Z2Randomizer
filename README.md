# Gob Stuff, a Zelda II Randomizer fork

The Zelda II Randomizer shuffles the items, palaces, enemies and maps of Zelda II: The Adventure of Link for the NES, and writes a new ROM to play. Gob Stuff adds a boss rush Great Palace, guarded items and your own room pools. It also fixes bugs that the official version still has.

It is built on the `testing` branch of [initsu/Z2Randomizer](https://github.com/initsu/Z2Randomizer) (commit 86555670). It is not an official release.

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

Bugs marked with a commit under Fix are fixed in this fork. A bug is listed for a version only if we saw it in a run of that version or found it in its code.

- 5.2.5 is Ellendar's official release. The linked lines are the same in the newest [`main`](https://github.com/Ellendar/Z2Randomizer/commit/450c5503455718067873a4b7e6d54bf39696aa2c) (checked on 2026-12-27). We made the test seeds with 5.2.5, not with `main`.
- initsu's build is the `testing` branch. Row 34 links to [495c885e](https://github.com/initsu/Z2Randomizer/commit/495c885efea187152ebd97d87296a4a745aa5733) (and the same code is in [86555670](https://github.com/initsu/Z2Randomizer/commit/865556708152c7f6551e7b2b25303ca09b7989ea)). Rows 52 and 53 link directly to `86555670`. Bugs that `testing` fixed, or that the maintainers marked as won't-fix or not bugs, are no longer listed.
- The links go to the lines that cause the bug, in that version. A dash means that we do not claim the bug for that version.
- Proof: "Run" means that we ran the code of that version and saw the bug. "Code" means that we only read the code.
- Fixed in: "Beta 3" means that the fix is new in beta 3.

#### High: an option, a hint or the app does the wrong thing

| # | Bug | Lines in 5.2.5 | Lines in initsu's build | Proof | Fix | Fixed in |
|---|---|---|---|---|---|---|
| 52 | **NEW** A palace or town can never hold two Heart Containers or two Magic Containers, because the reachability check counts locations instead of containers and rejects any layout that puts two in the same place. | [Hyrule.cs 1525-1559](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/RandomizerCore/Hyrule.cs#L1525-L1559) | [ReachabilitySimulation.cs 251-294](https://github.com/initsu/Z2Randomizer/blob/865556708152c7f6551e7b2b25303ca09b7989ea/RandomizerCore/ReachabilitySimulation.cs#L251-L294) | Run | - | - |

#### Medium: a small problem, or a problem in a tool

| # | Bug | Lines in 5.2.5 | Lines in initsu's build | Proof | Fix | Fixed in |
|---|---|---|---|---|---|---|
| 53 | **NEW** Starting at Great Palace fails at random when Shuffle GP or Palaces Can Swap Continents is set to Random, and the error message does not name those options. | - | [RandomizerConfiguration.cs 1225-1226](https://github.com/initsu/Z2Randomizer/blob/865556708152c7f6551e7b2b25303ca09b7989ea/RandomizerCore/RandomizerConfiguration.cs#L1225-L1226)<br>[Hyrule.cs 2005](https://github.com/initsu/Z2Randomizer/blob/865556708152c7f6551e7b2b25303ca09b7989ea/RandomizerCore/Hyrule.cs#L2005) | Run | - | - |
| 34 | The command line tool cannot read `Sample.json`, the example settings file. | [Sample.json 4](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Sample.json#L4)<br>[Sample.json 105](https://github.com/Ellendar/Z2Randomizer/blob/5.2.5/CommandLine/Sample.json#L105) | [Sample.json 4](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CommandLine/Sample.json#L4)<br>[Sample.json 106](https://github.com/initsu/Z2Randomizer/blob/495c885efea187152ebd97d87296a4a745aa5733/CommandLine/Sample.json#L106) | Run | [381f5436](https://github.com/TheGobOne/Z2Randomizer/commit/381f5436300c2517b6b8d9a10b9b84d8dcbf4b15) | Beta 3 |

### How to repeat each bug

<details>
<summary>Show the steps</summary>

- Bug 52: In `ReachabilitySimulation.UpdateGettableItems` (`Hyrule.cs` in 5.2.5), `heartContainerGetLocations` and `magicContainerGetLocations` store each `Location` once instead of counting each container collected there. When a multi-item palace or a two-check town gets two Heart Containers or two Magic Containers, the second container is ignored, `IsEverythingReachable` thinks Link is short by one container, and the generator rejects the item shuffle and retries. Across 200 Max Rando preset seeds (avg 6.3 multi-item places per seed) and 200 Max Rando seeds with 2 item rooms per palace and 1 starting Heart and Magic Container (avg 11.0 multi-item places per seed), 0 of 400 seeds placed two Heart Containers or two Magic Containers in the same palace or town, while 79 of 400 doubled up other minor items. Counting containers directly from the collected items instead of tracking locations fixes it (note: this changes generated seeds for mixed pools and multi-item palaces).
- Bug 53: Start from the built-in Great Palace Ready preset in `86555670` and set Shuffle GP to Random (`g7+zg#GreMKSOBaJjJmKTBh6rAx+#Kmn5njWaAEAGARKRBeA`). Seeds 5, 7, 9, 10 and 11 fail with "Great Palace can not be in the West with the current settings." Setting both Shuffle GP and Palaces Can Swap Continents to Random (`g7+zg#GreOKSOBaJjJmKTBh6rAx+#Kmn5njWaAEAGARKRBeA`) fails 8 of the first 12 seeds. Both options are rolled without checking for a Great Palace start, and the error does not tell the player which options caused it.
- Bug 34: Start the tool with `-c Sample.json`. It stops with "The JSON value could not be converted" for `AttackEffectiveness`. With that value changed to `"VANILLA"`, it stops the same way for `ShuffleEnemyHP`, which is now a list of choices and not true or false. With both changed to `"VANILLA"`, 5.2.5 makes the seed. initsu's build (495c885e) then stops with "The method or operation is not implemented", because the file uses the room pool checkboxes. initsu fixed that error in f58a434f.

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
