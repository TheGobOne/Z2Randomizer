Gob Stuff beta 5 is a test build of Zelda II Randomizer. It fixes the bugs found in our full test, adds the Great Palace colors, and changes the speed of two Gauntlet bosses. It is built on the `testing` branch of initsu/Z2Randomizer (up to commit 7a1f654e) with our fixes on top. It is not an official release.

## Install

Install steps, the Linux and Mac commands, and the settings copy are in [Download and play](https://github.com/TheGobOne/Z2Randomizer#download-and-play) in the README.

## Fixed in beta 5

Seeds that did not finish or could not be made:

- Mirror palaces of 8 or 9 rooms could need a second item room that had no place in the layout. Such a palace now gets at most one item room.
- Mirror palaces have the right minimum size again: 8 rooms, 10 with two item rooms, or 12 with Item Guardian. The v4.0, v5.0 and SGL 2026 room pools, which have a layout at 8 rooms, keep 8.
- With Item Rooms Per Palace on Zero, seeds could fail to finish. Each palace now gets one item room when its items have no other place.
- With Remove Thunderbird and a Sequential, Random Walk or Tower Great Palace, seeds could still fail to finish.
- With Keys Per Palace, Vanilla palaces are checked by their own keys and doors, so Palace 4 can be finished.
- With Keys Per Palace, two linked rooms share one map. Linked rooms no longer get new keys, and a shared map counts once.
- With Keys Per Palace, Palace 4 rooms 18 and 21 counted two locked doors each. Palace 4 now has 7 doors and 6 keys with the vanilla room pool.
- With Keys Per Palace, small keys are charged only for trips through the locked door in 14 rooms. Two walled-in bags no longer turn into small keys, and five rooms ask for the right tools.
- In Mirror palaces, a route that named east or west pointed at the wrong side of a mirrored room. A locked door could pass for free.
- A random option no longer rolls a mix where the Raft and the Magic Key block each other. The seed picks another mix.
- With Boss Rooms Exit to: More Palace, the setting no longer changes while the palace is built. A Mirror palace that cannot be built ends with an error that suggests Boss Rooms Exit to Overworld.
- Bagu's Letter is no longer shuffled without the other quest items.
- The Random% preset works again.

Game:

- Link keeps his original hurt sound, also in Mario Mode.
- With custom music, the game drops fewer frames in Barba's room and when walking into palace rooms. Some palace room entries still drop one frame, as with original music.

Settings, spoiler and files:

- The spoiler gives the real number of rooms in each palace, also for shortened vanilla palaces.
- The spoiler's name matches the ROM's name. Two seeds named Z2-5.2.5-1 and Z2-5.2.5-2 no longer overwrite each other's spoiler.
- The Raft error says that another seed with the same options may work.
- The Remove Magic Key error explains the case with all palaces on Vanilla.
- The Mario Mode error names every option that takes space.
- The P-Bag Caves tick stays when Shuffle Overworld Items is off. It is grey then and changes nothing.
- The message for a folder that cannot be created or opened no longer names Documents or Program Files, and no longer tells you to move the randomizer.
- The log file goes to the beta's settings folder.
- Tooltips follow the code:
  - Start Items Limit explains the low limits.
  - Shuffle Small Items says that keys stay keys in Vanilla palaces and with Keys Per Palace.
  - Prevent Spell Item Chains says that Mirror and Water do not count when they are not shuffled.
  - Boss Rooms Exit says which Mirror palaces fail with Item Guardian.

## Changed in beta 5

- In the Gauntlet, Thunderbird moves about 25% faster than a normal Great Palace boss. In beta 4 he moved 50% faster. He still fires every 8 frames.
- In the Gauntlet, Gooma moves and swings at the normal speed. His room does double damage, up to the limit of 255. In beta 4 he moved and swung twice as fast.
- With Change Palace Palettes on, every Great Palace room takes the palace's brick and curtain colors. This includes the six Gauntlet boss rooms, the room after Dark Link, and Zelda's room in the ending. Boss room windows keep their own colors.
- Generate no longer changes the options on your screen. An option that does nothing with your other settings stays on screen, but it is left out of the flags. An option mix that cannot work stops with an error that says what to change.
- Random Styles Allow Vanilla works with Random (Euclidean, Per Palace). It is still grey with the fixed palace styles.
- Mirror palaces exit to the overworld after the boss only when the room pool has only vanilla rooms, as in 5.2.5. A palace with no layout past the boss ends with the error above.
- The seed code is different from beta 4. With Share Seed Across Difficulty on, the first four characters match in every difficulty.

## Please test

- Set GP Palace Style to Gauntlet and play the Great Palace to the end. The blue door should stay shut until all six bosses are dead.
- Turn on Item Guardian and Boss Guardian, and play a few palaces in different palace styles. The red door should stay shut until the enemy that guards it is dead.
- Turn on Shuffle Item Guardians and fight the bosses that are not in their own palace. Tell us about any wrong graphics or colors.
- Turn on Change Palace Palettes and enter a Great Palace. Tell us about any room with the wrong colors.
- Fight Thunderbird and Gooma in the Gauntlet. Tell us if Thunderbird's speed or Gooma's damage feels wrong.
- Play Mario Mode and listen to Link's hurt sound. Tell us if it is wrong.
- Turn on No Duplicate Rooms (By Layout) and play the Great Palace.
- Tell us about any crash, any wrong graphics in a boss fight, and any seed you cannot finish.

## Things to know

- Flag strings from other Z2R versions, including beta 1 to beta 4, may not load in beta 5, or may load with different options. A beta 4 flag string loads but can give a different game. Racers need the same beta.
- The guardian options need a Normal Palace Style other than Vanilla or Vanilla Shuffle. They do not change the Great Palace.
- Mario Mode does not fit in the game with every option. With the Gauntlet, it does not fit with Flute Warp or Randomize Knockback, often not with Encounter Rate on Random, and sometimes not with Restart at Palaces on Game Over. Without the Gauntlet, it does not fit with Flute Warp, Randomize Knockback and Item Guardian all on. The seed fails, and the app tells you which options you can turn off.
- Option mixes that cannot work stop with an error. This can take about a minute.
- With Locked Doors Block Fairy, some mixes needed the Raft to reach the Magic Key and the Magic Key to reach the Raft. The app now refuses them at once and says what to change.
- Locked Doors Block Fairy, Remove Magic Key and Vanilla as the Normal Palace Style cannot work together. The app refuses that mix.
- If you start inside a palace with Fairy or Magic Key logic, spend its small keys there. They also open doors in other palaces, and the logic counts on you having them.

## Known issues

You do not need to report these:

- Some different generated ROMs can show the same seed code.
- A few option mixes cannot build the Great Palace. The error says what you can change.
- With Locked Doors Block Fairy, vanilla palaces and the vanilla maps, starting with the Raft is not enough: the River Devil blocks the way to the Magic Key, and the Flute is inside a palace. Start with the Magic Key.
- In the Gauntlet's left hub, a rare Fairy cast at one exact elevator height can drop Link above Rebonack's ceiling. Walking right gets him stuck, and walking left leaves the palace.

## Report a bug

Open an issue at https://github.com/TheGobOne/Z2Randomizer/issues. Include the beta name from the title bar, your flag string, the seed, what happened, and a screenshot if you can.
