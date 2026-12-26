Gob Stuff beta 2 is a test build of Zelda II Randomizer. It adds the Gauntlet Great Palace and a stronger enemy at every guarded item, and it fixes many option mixes that never finished generating. It is built on the `testing` branch of initsu/Z2Randomizer (commit 495c885e) and is not an official release.

## Install

1. Download `Z2Randomizer-gob-stuff-beta-2-Windows.zip` below and unzip it to a new folder. Do not use Program Files.
2. Run `Z2Randomizer.exe`. The title bar says `[gob-stuff-beta-2]`. If Windows SmartScreen warns that the app is unrecognized, choose More info, then Run anyway. The beta is not code-signed.

To keep your beta 1 settings, copy the `Settings` folder from beta 1 into the new folder. Also copy your own files from `RoomPools`, `Rooms` and `Music`. The beta does not change your normal Z2R settings, and it does not check for updates.

## New

- New Gauntlet style for the Great Palace. Fight all the previous bosses before unlocking Thunderbird and Dark Link. This is a very challenging setting and it is highly recommended to have Shield and Life spells and not be under leveled.
- New Normal Palace Style: Random (Euclidean, Per Palace). Each palace is one of Sequential, Random Walk, Vanilla-Weighted, Tower or Mirror.
- The Blue Iron Knuckle item guardian has been retired. A strong enemy blocks the way.
- Item Guardian and Boss Guardian work in every generated palace style. Tower palaces can now have a Boss Guardian.
- Continued to curate Gob's Room custom room YAML.

## Changed

- Link Feet no longer works: turning around at the screen edge as Link now puts you back on the side of the encounter tile that you left through. Fairy Feet still works.
- Mirror palaces have at least 10 rooms, or 12 with Item Guardian on, and at most 3 item rooms.
- Option mixes that cannot work now stop with an error. This can take more than a minute.

## Fixed

Seeds:

- Many option mixes never finished generating, such as short Mirror palaces with more than one item room, a Chaos Great Palace, or palaces that swap continents without an item shuffle.
- The Random% preset always failed.
- Seeds crashed with Bagu's Letter in the shuffle and the other quest items out of it.
- Some seeds with palaces that swap continents could not be beaten, because the Magic Key was needed at the wrong palace.
- Reconstructed palaces could get only one side of a two-part room.
- A custom room pool that cannot fill a palace now gets up to five more tries before you see an error.

In the game:

- Link's hurt sound and the laugh at game over played wrong data. Some Mario Mode seeds still have the wrong hurt sound.

In the program:

- A settings file that cannot be read was replaced without a word. The program now tells you and keeps the old file with `.bad` at the end of its name.
- The spoiler map showed wrong pictures for the trophy, medicine and child.
- Long tooltips now wrap.

## Already in beta 1

- Item Guardian and Boss Guardian on the Palaces tab. The key door in front of a palace item, or behind a palace boss, becomes a red door. No key opens it and Fairy cannot pass it. It opens when you kill the enemy that guards it.
- Fire Spell 50/50 Random/Dash: Pair With Random or Replace With Dash, with an equal chance of each.
- A dragon head above the entrance of Palace 6, so you can tell it from Palace 3 at the door.
- Your own room pools: files in the RoomPools folder, a Pool File drop-down and a Create custom rooms button on the Palaces tab.
- Gob's Rooms.yaml comes with the program. To use it, set Room Pool to Custom on the Palaces tab, then pick it under Pool File.

## Please test

- Set GP Palace Style to Gauntlet and play the Great Palace to the end. Each blue door should stay shut until the bosses before it are dead.
- Turn on Item Guardian and Boss Guardian, and play a few palaces in different palace styles. The red door should stay shut until the enemy that guards it is dead. No key should open it, and Fairy should not pass it.
- Tell us about any crash, any wrong graphics in a boss fight, and any seed you cannot finish.

## Things to know

- Flag strings from beta 1 load in beta 2, but the same seed and flags can give a different game. Flag strings from other Z2R versions may load with different options, so do not use them.
- The guardian options need a Normal Palace Style other than Vanilla or Vanilla Shuffle. They do not change the Great Palace.
- Mario Mode does not fit in the game with every option. Gauntlet and Mario Mode do not fit together with Flute Warp, Restart at Palaces on Game Over, Randomize Knockback, or Encounter Rate on Random. Mario Mode, Flute Warp and a guardian option often do not fit with Randomize Knockback or Encounter Rate on Random. The seed fails, and the program tells you which options you can turn off.
- With Item Rooms Per Palace on Random (Include Zero), some seeds take more than a minute to generate.

## Known issues

You do not need to report these:

- With Include P-Bag Caves in Item Shuffle on, the two extra-large P-bags become large ones.
- Boss Rooms Exit to: More Palace does nothing in Mirror palaces, unless Room Pool is Other.
- The Random character sprite picks one sprite and keeps it for the next seeds.
- Changing Normal Palace Style to Vanilla and back clears Item Guardian and Boss Guardian.

## Report a bug

Open an issue at https://github.com/TheGobOne/Z2Randomizer/issues. Include the beta name from the title bar, your flag string, the seed, what happened, and a screenshot if you can.
