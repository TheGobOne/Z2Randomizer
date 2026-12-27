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
- Fire Spell 50/50 Random/Dash: Pair With Random or Replace With Dash, with an equal chance of each.
- Room pool files: put your pools in the `RoomPools` folder and pick one under Pool File on the Palaces tab. The Create custom rooms button opens a page where you click rooms to build a pool.
- Gob's Rooms: a hand-picked room pool that comes with the app. Set Room Pool to Custom, then pick `Gob's Rooms.yaml`.
- Dragon head at Palace 6: you can tell it from Palace 3 at the door.
- A Great Palace when unique rooms run out: with No Duplicate Rooms (By Layout), the app builds the remaining rooms by layout and enemy set. It tells you when it did this and how to avoid it. (Next beta)
- Betas next to your normal install: a beta keeps its settings in its own folder, shows its name in the title bar and does not check for updates.

The fork also has everything in initsu's testing build, such as Keys Per Palace, Locked Doors Block Fairy, Coastal Islands, custom rooms and the aaron% room pool, and pmcneill's Random (Euclidean, Per Palace) palace style. The [changelog](PatchNotes.md) lists them.

## Fixes

These fixes are in this fork and not in the official release 5.2.5. The name in brackets is the person who wrote the fix. "Next beta" means that the fix is in the code here, but not in beta 2.

Fixes that are already in an official release are in the [official changelog](https://github.com/Ellendar/Z2Randomizer/blob/main/PatchNotes.md). Fixes that only affect tests or build warnings are left out.

### Dev

Bugs that came with the development builds: initsu's testing build and the Gob Stuff betas.

Seeds and items:

- Seeds crashed with Bagu's Letter in the shuffle and the other quest items out of it. [TheGobOne]
- Some seeds with palaces that swap continents could not be beaten, because the Magic Key was needed at the wrong palace. [TheGobOne]
- The Random% preset always failed. [TheGobOne]
- With keys per palace, the vanilla Palace 4 had no place for a key before its first locked doors. [TheGobOne]
- A locked door that Link cannot reach could hide every item in a palace from the logic. [TheGobOne]
- With keys per palace, the Great Palace could get locked doors although keys do not carry over to it. [initsu]
- Keys Per Palace could put a new key in a bad spot in a room, such as over lava. [initsu]
- A custom room pool that cannot fill a palace now gets up to five more tries before you see an error. [TheGobOne]
- Locked Doors Block Fairy could need the Magic Key to get the Raft, and the Raft to get the Magic Key. The app now refuses that mix at once and says what to change. [TheGobOne, next beta]
- With a start inside a palace, some seeds could not be finished, because the logic did not check that palace's locked doors. [TheGobOne, next beta]
- Boss Rooms Exit to: More Palace did nothing in most Mirror palaces. [TheGobOne, next beta]
- Item Guardian could repeat an item room layout in one palace. [TheGobOne, next beta]
- No Duplicate Rooms did not see that some item rooms are copies: the miniboss item rooms [initsu] and Guardian Door Hall [TheGobOne, next beta].
- The check for enough item places counted places that do not change. [initsu]
- Two or more Carocks, Barbas or Thunderbirds in one palace did not work: the second one could start dead. [initsu]
- Rebonack started at the wrong place. [initsu]
- A start location other than North Palace lost its lives screen and music, and could ignore what you need to get there. [initsu]
- Raft docks and bridges between continents could have no water next to them. [initsu]
- Rivers, shorelines and island crossings on the overworld went wrong in some rare cases. [initsu]
- Some maps took very long to build. A slow seed went from 58 to 17 seconds. [TheGobOne, next beta]

In the game:

- Link's hurt sound played wrong data. Some Mario Mode seeds still have the wrong sound. [TheGobOne]

In the app and tools:

- The app crashed at startup without a settings file. initsu took this fix into the testing build. [TheGobOne]
- The Random character sprite kept its first pick for the next seeds. [TheGobOne, next beta]
- Options that do nothing with the Gauntlet or with Random (Euclidean, Per Palace) could still be changed. [TheGobOne, next beta]
- Long tooltips did not wrap. [TheGobOne]
- Disabled checkboxes did not show their tooltip. [TheGobOne]
- The Hints tab in the light theme and wiki links in the dark theme were hard to read. [TheGobOne, next beta]
- Lists, number boxes and text boxes had no name for screen readers. [TheGobOne, next beta]
- The spoiler listed the wrong number of rooms for a shortened vanilla palace. [TheGobOne, next beta]
- The app left an `internal.log` file in the folder it was started from. [TheGobOne, next beta]
- The browser version showed the wrong font. [initsu]
- The app did not show the hash of a custom room pool. [initsu]
- The room check report kept its scroll position after a reload. [initsu]
- The YAML library had a known security warning. [initsu]
- The README in the `Rooms` folder pointed to a guide that does not exist. It now lists the room file fields. [TheGobOne, next beta]
- The DumpRooms tool did not compile. [TheGobOne, next beta]

### Main

Bugs that are also in the official version, some of them from the original game.

Seeds and items:

- Many option mixes never finished, such as short Mirror palaces with more than one item room, or a Chaos Great Palace. They now build, or stop with an error. [TheGobOne]
- Palace 2 could keep its own Glove out of reach, and Palace 3 its Raft. [TheGobOne]
- When the overworld cannot be built, the seed now starts over up to three times before it fails. [TheGobOne, next beta]
- The two extra-large P-bags in the east became large ones with Include P-Bag Caves in Item Shuffle. [TheGobOne, next beta]
- Items you start with could appear again in the world. [TheGobOne, next beta]
- Random starting items could go over the Starting Item Limit, or replace a Candle or Cross that you chose. [TheGobOne, next beta]
- Prevent Spell Item Chains could still leave a chain. [TheGobOne, next beta]
- Starting spells changed the full item shuffle, so an item could lock itself, such as the Medicine in Mido. [initsu]
- Starting with quest items changed item places that are not shuffled. [initsu]
- Small items replaced other items with Shuffle Overworld Items off. [initsu]
- Items in towns and palaces could be placed twice, or overwrite items that should stay. [initsu]
- With a random number of item rooms, extra palace items went to the overworld even if another palace had room. [initsu]
- Some shuffle options stayed on when Shuffle Overworld Items was off. [initsu]
- The random attack power could never reach its highest value. [initsu]
- Some hashes changed each time the app started. [initsu]
- Different ROMs could show the same seed code. [TheGobOne]

Palaces and overworld:

- Reconstructed palaces could get only one side of a two-part room. [initsu]
- Chaos palaces could cut rooms off from the rest of the palace. [TheGobOne]
- Two-part rooms with a drop, and two-part rooms in Mirror palaces, were placed wrong. [initsu]
- Mirrored rooms with fewer than four screens, and mirrored rooms with energy ball shooters, were wrong. The room "benthicKing M13" also had overlapping parts. [initsu]
- Rooms with three screens had a broken scroll position when Link came in from the right. [initsu]
- Bridges and other crossings could run too far on the overworld. [initsu]
- Small locations could end up between a rock and a cave. [initsu]
- Vanilla-like mountains were placed badly on maps smaller than large. [Ellendar]

Hints:

- The Bagu and Upstab hints could be wrong. [TheGobOne, next beta]
- A hint could name a Candle or Cross that is not in the game. [TheGobOne, next beta]

In the game:

- The game locked up when Rebonack died off the screen and the item did not appear. [initsu]
- A hit from Rebonack on his last frame on the screen kept hurting Link. [initsu]
- Enemies that fall into a pit could still touch Link. [initsu]
- Boss health bars were not exact. [initsu]
- Stepping onto the long bridge sideways from the water with Boots started its encounter. [initsu]
- Music stuttered while an area loads. [initsu]
- The overworld lagged. [initsu]
- Link could skip an encounter tile by turning around at the screen edge (Link Feet). Fairy Feet still works. [TheGobOne]
- Part of a window near the top of the screen showed the wrong colors after Link turned around or was knocked back. [TheGobOne]
- The laugh at game over played wrong data. [TheGobOne]
- The last byte of another sound sample was overwritten. [jroweboy]
- Randomize Knockback made Link a little too fast at top speed. [TheGobOne, next beta]
- Dash, Dash Always On and Randomize Knockback could freeze Link's walking animation. [TheGobOne, next beta]
- With Instant Kill, a boss or enemy could have more health than one hit takes. [TheGobOne, next beta]
- After a fight with the harder Carock, shots of other bosses could curve. [TheGobOne, next beta]
- Playing the flute in the same moment as entering a town or cave could leave bad data behind with Flute Warp. [TheGobOne, next beta]
- The Kirby sprite had no picture for holding a Triforce. [initsu]

Custom music:

- Custom music for a palace clear was cut off, and the final palace clear and the ending had no custom music. jroweboy built the fix from TheGobOne's pull requests [467](https://github.com/Ellendar/Z2Randomizer/pull/467) and [469](https://github.com/Ellendar/Z2Randomizer/pull/469). [jroweboy, TheGobOne]
- The music went wrong when a boss or Dark Link has the same track as an encounter. [TheRealQuantam]

In the app and tools:

- A settings file that cannot be read was replaced without a word. The app now tells you and keeps the old file. [TheGobOne]
- No seed was made if the settings could not be saved. [TheGobOne, next beta]
- Cancel in Choose ROM Save Folder cleared the folder. [TheGobOne, next beta]
- A template for the output file name without `.nes` could make a spoiler overwrite another one. [TheGobOne, next beta]
- The error for a broken music file did not name the file. [TheGobOne, next beta]
- The app closed without a message if it could not write to its folder. [TheGobOne, next beta]
- The Random character sprite always gave Link. [initsu]
- The spoiler map showed wrong pictures for the trophy, medicine and child. [TheGobOne]
- Many tooltips had wrong ranges, lists or option names. [TheGobOne, next beta]
- The browser version could keep an old copy, or an error page, after an update. [initsu]
- The command line tool ignored the Updated HUD and Beam Sprite settings. [TheGobOne, next beta]

### Mario Mode

- The Tanooki gave the wrong spell in a full shuffle. [initsu]
- When the options do not fit in the game together with Mario Mode, the error now names the options to turn off. [TheGobOne]
- Both dash options could be turned on, although they do nothing in Mario Mode. [TheGobOne, next beta]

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
