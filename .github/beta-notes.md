Gob Stuff beta 7 is a test build of Zelda II Randomizer. The title bar says `[gob-stuff-beta-7]`. It decorates the Gauntlet center hub so you can spot it at a glance, fixes a room requirement bug in `Tetris Block Clips`, fixes custom guardian pool exclusions, hardens settings recovery, and fixes several bugs in the command-line tool and desktop app. It is built on the `testing` branch of initsu/Z2Randomizer (up to commit 4d58446e) with our fixes on top. It is not an official release.

## Install

Install steps, the Linux and Mac commands, and the settings copy are in [Download and play](https://github.com/TheGobOne/Z2Randomizer#download-and-play) in the README.

## Changed in beta 7

- The Gauntlet center hub now has curtains, a steel floor, and two inward-facing bird-knight statues so you can tell it apart from the two side hubs at a glance.
- The room picker now defaults to saving `My Room Pool.yaml` instead of `CustomRoomPool.yaml` and warns that files in your user settings `RoomPools` folder override files with the same name beside the app.

## Fixed in beta 7

- Under Keys Per Palace, `Tetris Block Clips` now requires the Glove with Jump or Upstab to reach its floor key instead of counting the Glove or Fairy alone.
- Boss health bars now stop at 8 extra segments and randomized boss health caps at 2x, so custom config files with Wide boss health cannot corrupt screen memory.
- Custom room pools with excluded or disabled rooms no longer bring those rooms back when Item Guardian or Shuffle Item Guardians adds fallback rooms.
- Damaged settings files with explicit `null` sections now keep their defaults instead of crashing the desktop app on startup.
- Turning off Shuffle Palace Items now clears Mix Overworld and Palace Items instead of leaving it turned on.
- Saved custom room pool names now match in the dropdown regardless of uppercase or lowercase spelling.
- Command-line tool (`Z2R`): config files (`-c`) now print a flag string that rebuilds the same ROM, `"Sprite": "Random"` picks a random sprite instead of always using Link, failed builds return a non-zero exit code, forward-slash ROM paths save to the ROM folder on Windows, and broken JSON config files print a clear error instead of a stack trace.

## Please test

- Set GP Palace Style to Gauntlet and check that the center hub stands out clearly from the two side hubs, with both statues facing inward toward the elevator.
- Test custom room pools with excluded rooms alongside Item Guardian and Shuffle Item Guardians to confirm excluded rooms stay out.
- Tell us about any crash, any wrong graphics in a boss fight, and any seed you cannot finish.

## Things to know

- Flag strings from other Z2R versions and older betas may not load, or may load with different options. A beta 6 flag string loads, and most seeds stay the same unless they hit `Tetris Block Clips` under Keys Per Palace or an excluded guardian room. Racers need the same beta.
- The guardian options need a Normal Palace Style other than Vanilla or Vanilla Shuffle. They do not change the Great Palace.
- Option mixes that cannot work stop with an error. This can take about a minute.
- With Locked Doors Block Fairy, some mixes need the Raft to reach the Magic Key and the Magic Key to reach the Raft. The app refuses them at once and says what to change.
- Locked Doors Block Fairy and Remove Magic Key cannot work together when both palace styles are Vanilla, or when Keys Per Palace is off. The app refuses those mixes.
- With Locked Doors Block Fairy and Fairy or Magic Key logic, spend the small keys of a Vanilla palace in that palace. They also open doors in other palaces, and the logic counts on them in their own palace.

## Known issues

You do not need to report these:

- A few option mixes cannot build the Great Palace. The error says what you can change.
- In the Gauntlet's left hub, a rare Fairy cast at one exact elevator height can drop Link above Rebonack's ceiling. Walking right gets him stuck, and walking left leaves the palace.

## Report a bug

Open an issue at https://github.com/TheGobOne/Z2Randomizer/issues. Include the beta name from the title bar, your flag string, the seed, what happened, and a screenshot if you can.
