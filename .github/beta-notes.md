Gob Stuff beta 5 is a test build of Zelda II Randomizer. It takes in initsu's newest key logic and palace fixes, corrects the rules of 26 palace rooms, and changes two Gauntlet bosses and the Great Palace colors. It is built on the `testing` branch of initsu/Z2Randomizer (up to commit 7a1f654e) with our fixes on top. It is not an official release.

## Install

Install steps, the Linux and Mac commands, and the settings copy are in [Download and play](https://github.com/TheGobOne/Z2Randomizer#download-and-play) in the README.

## Fixed in beta 5

Seeds and logic:

- With Locked Doors Block Fairy, vanilla palaces and the vanilla maps, you can start with the Raft. In beta 4 these seeds could not be made.
- With Keys Per Palace, a full-length Vanilla palace keeps its own keys and locked doors. Beta 4 added keys to them and opened a locked door near the entrance of Palace 4. A shortened Vanilla palace can still get an extra key.
- With Shuffle Small Items, keys in Vanilla palaces always stay keys. In beta 4 they did so only with Keys Per Palace.
- The rules of 26 palace rooms are corrected. Most of these rooms charged a small key for a trip that does not pass the locked door. Five asked for the wrong tools, and in two a key could end up behind blocks.
- In Mirror palaces, rules for the east or west side of a room pointed at the wrong side. Key logic could then count a locked door as open.
- Key logic counted the doors and keys of two linked rooms twice. They share one map, so they count once now.
- Key logic counted a second locked door in Palace 4 rooms 18 and 21 that the game never shows. The real door could also end up in the wrong place.

Game:

- With custom music, the game drops fewer frames in Barba's room and when you enter palace rooms. Some room entries still drop one frame, as with original music.

Settings, spoiler and files:

- Random Styles Allow Vanilla works with Random (Euclidean, Per Palace). In beta 4 it was grey there.
- The tick at Include P-Bag Caves in Item Shuffle stays when Shuffle Overworld Items is off. It is grey then and changes nothing.
- The spoiler shows the number of rooms in each palace.
- The Remove Magic Key error says what to change when every palace is Vanilla.
- The message for a folder that cannot be created or opened tells you to check your permissions. It no longer tells you to move the randomizer.
- The log file goes to the beta's settings folder.
- These tooltips say what the options do now: Starting Item Limit, Shuffle Small Items, Prevent Spell Item Chains, Locked Doors Block Fairy and Boss Rooms Exit to.

## Changed in beta 5

Bosses and colors:

- In the Gauntlet, Thunderbird moves about 25% faster than normal. In beta 4 he moved 50% faster. He still fires every 8 frames.
- In the Gauntlet, Gooma walks and swings his mace at the normal speed, and he does double damage (255 at most). In beta 4 he walked twice as fast and swung twice as often, with normal damage.
- With Change Palace Palettes on, every Great Palace room takes the palace's brick and curtain colors. This includes the six Gauntlet boss rooms, the room after Dark Link, and Zelda's room in the ending. Boss room windows keep their own colors.

Palaces and logic:

- With Boss Rooms Exit to: More Palace, Mirror palaces continue past the boss. If the room pool has no rooms that fit, the app adds built-in ones. In beta 4 some of these palaces led outside after the boss, for example with only vanilla rooms.
- With Item Guardian as well, many short and some medium Mirror palaces cannot be built that way. The seed then stops with an error that suggests Boss Rooms Exit to: Overworld. Beta 4 made these seeds, but the palaces led outside after the boss.
- Palaces can be shorter. The minimum is 7 rooms (8 in beta 4), and 8 rooms for Mirror palaces (10 in beta 4). Some option mixes with two item rooms or Item Guardian still need more.
- With Item Rooms Per Palace on Zero, and palace items that are shuffled but not mixed with the overworld, palaces 1 to 6 get one item room each. Beta 4 spread the six item rooms at random, for example 2, 2, 0, 0, 1, 1.
- With Locked Doors Block Fairy and Fairy or Magic Key logic, Vanilla palaces 1 to 5 need only their own small keys. In beta 4 they needed the Magic Key.
- With Fairy or Magic Key logic, a start inside a palace no longer counts on the small keys of that palace, except in the Vanilla palaces of the line above.
- With Keys Per Palace, a palace item is in logic when you can reach it in every order of opening doors. Beta 4 also asked for enough keys for every other door you could reach.
- The generator also checks that you can reach the boss of every palace.
- With Locked Doors Block Fairy on Random, Fairy or Magic Key logic and unshuffled overworld items, some seeds stop with an error about the Raft and the Magic Key. The error says that another seed with the same options may work. Beta 4 made these seeds.

App:

- Generate no longer changes the options on your screen. An option that does nothing with your other settings stays on screen, but it is left out of the flags.
- The ROM gets exactly the file name you set. Beta 4 added .nes when the name did not have it.
- The seed code no longer covers the palace rooms and the version of the app. Racers need the same beta, because the code does not show the difference.
- The example room pool Gob's Rooms.yaml no longer has the room aaron jam 4_4 P1_M4.

## Please test

- Set GP Palace Style to Gauntlet and play the Great Palace to the end. The blue door should stay shut until all six bosses are dead.
- Turn on Item Guardian and Boss Guardian, and play a few palaces in different palace styles. The red door should stay shut until the enemy that guards it is dead.
- Turn on Shuffle Item Guardians and fight the bosses that are not in their own palace. Tell us about any wrong graphics or colors.
- Turn on Change Palace Palettes and enter a Great Palace. Tell us about any room with the wrong colors.
- Fight Thunderbird and Gooma in the Gauntlet. Tell us if Thunderbird's speed or Gooma's damage feels wrong.
- Use Mirror palaces with Boss Rooms Exit to: More Palace, and play past the boss.
- Turn on No Duplicate Rooms (By Layout) and play the Great Palace.
- Tell us about any crash, any wrong graphics in a boss fight, and any seed you cannot finish.

## Things to know

- Flag strings from other Z2R versions and older betas may not load, or may load with different options. A beta 4 flag string loads, but the same seed can give a different game. Racers need the same beta.
- The guardian options need a Normal Palace Style other than Vanilla or Vanilla Shuffle. They do not change the Great Palace.
- Option mixes that cannot work stop with an error. This can take about a minute.
- With Locked Doors Block Fairy, some mixes need the Raft to reach the Magic Key and the Magic Key to reach the Raft. The app refuses them at once and says what to change.
- Locked Doors Block Fairy, Remove Magic Key and Vanilla as the Normal Palace Style cannot work together. The app refuses that mix.
- With Locked Doors Block Fairy and Fairy or Magic Key logic, spend the small keys of a Vanilla palace in that palace. They also open doors in other palaces, and the logic counts on them in their own palace.

## Known issues

You do not need to report these:

- Some different generated ROMs can show the same seed code.
- A few option mixes cannot build the Great Palace. The error says what you can change.
- In the Gauntlet's left hub, a rare Fairy cast at one exact elevator height can drop Link above Rebonack's ceiling. Walking right gets him stuck, and walking left leaves the palace.

## Report a bug

Open an issue at https://github.com/TheGobOne/Z2Randomizer/issues. Include the beta name from the title bar, your flag string, the seed, what happened, and a screenshot if you can.
