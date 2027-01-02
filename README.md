# Gob Stuff, a Zelda II Randomizer fork

The Zelda II Randomizer shuffles the items, palaces, enemies and maps of Zelda II: The Adventure of Link for the NES, and writes a new ROM to play. Gob Stuff adds a boss rush Great Palace, guarded items and your own room pools. It also fixes bugs that the official version still has.

It is built on the `testing` branch of [initsu/Z2Randomizer](https://github.com/initsu/Z2Randomizer) (commit a431e070). It is not an official release.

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

All bugs previously listed here have been fixed in initsu's `testing` branch as of [a431e070](https://github.com/initsu/Z2Randomizer/commit/a431e070), or marked as won't-fix or not bugs by the maintainers.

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
