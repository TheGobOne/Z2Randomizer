Gob Stuff beta 2 is a test build of Zelda II Randomizer. It adds the Gauntlet Great Palace and a stronger enemy at every guarded item. It is built on the `testing` branch of initsu/Z2Randomizer (commit 495c885e) and is not an official release.

## Install

1. Download `Z2Randomizer-gob-stuff-beta-2-Windows.zip` below and unzip it to a normal folder, not Program Files.
2. Run `Z2Randomizer.exe`. The title bar says `[gob-stuff-beta-2]`. If Windows SmartScreen warns that the app is unrecognized, choose More info, then Run anyway. The beta is not code-signed.

The beta keeps its settings in a `Settings` folder beside the program, so it does not change your normal Z2R settings. To keep your beta 1 settings, copy the `Settings` folder from beta 1 into the new folder. Also copy your own files from `RoomPools`, `Rooms` and `Music`. The beta does not check for updates. To update, download the next beta.

## New since beta 1

- New Gauntlet style for the Great Palace. Fight all the previous bosses before unlocking Thunderbird and Dark Link. This is a very challenging setting and it is highly recommended to have Shield and Life spells and not be under leveled.
- New Normal Palace Style: Random (Euclidean, Per Palace). Each palace is one of Sequential, Random Walk, Vanilla-Weighted, Tower or Mirror.
- The Blue Iron Knuckle item guardian has been retired. A strong enemy blocks the way.
- Continued to curate Gob's Room custom room YAML.
- Item Guardian and Boss Guardian work in every generated palace style, and Tower palaces can have a Boss Guardian.
- Link Feet no longer works: turning around at the screen edge as Link now puts you back on the side of the encounter tile that you left through. Fairy Feet still works.
- Mirror palaces have at least 10 rooms, or 12 with Item Guardian on, and at most 3 item rooms.

## Fixed since beta 1

- Several kinds of seeds that never finished generating, such as short Mirror palaces with more than one item room.
- The Random% preset, which always failed.
- Option mixes that never finished, such as a Chaos Great Palace, or Swap Continents without an item shuffle. Mixes that cannot work now stop with an error.
- A crash with Bagu's Letter in the shuffle and the other quest items out of it.
- Seeds that could not be beaten, because the Palace 6 Magic Key rule stayed behind when palaces swapped continents.
- A custom room pool that cannot fill a palace now starts the seed over, up to five times, before it reports an error.
- Reconstructed palaces that got only one side of a two-part room.
- Link's hurt sound and the laugh at game over, which played wrong data. Some Mario Mode seeds keep the wrong hurt sound.
- A settings file that cannot be read is now kept as a `.bad` file, and the program tells you.
- Long tooltips now wrap.
- A Guardian jumping to Link when Link touched the red door from the right.
- Wrong pictures for the trophy, medicine and child on the spoiler map.

## Already in beta 1

- Item Guardian and Boss Guardian options on the Palaces tab. The key door in front of a palace item, or behind a palace boss, becomes a red door that no key opens and Fairy cannot pass. It opens when you kill the enemy that guards it.
- Fire Spell choice 50/50 Random/Dash: Pair With Random or Replace With Dash, with an equal chance of each.
- A dragon head above the entrance of Palace 6, so you can tell it from Palace 3 at the door.
- Room pool files in a RoomPools folder, with a Pool File drop-down and a Create custom rooms button on the Palaces tab.
- Gob's Rooms.yaml comes with the program. To use it, set Room Pool to Custom on the Palaces tab, then pick it under Pool File.

## Please test

- Set GP Palace Style to Gauntlet and play the Great Palace to the end. Each blue door should stay shut until the bosses before it are dead.
- Turn on Item Guardian and Boss Guardian, and play a few palaces in different palace styles. The red door should stay shut until the enemy that guards it is dead, and no key should open it.
- Try to pass a red door as Fairy.
- Tell us about any crash, any wrong graphics in a boss fight, and any seed you cannot finish.

## Things to know

- Flag strings from beta 1 load in beta 2, but the same seed and flags can give a different game. Flag strings from other Z2R versions may load with different options, so do not use them.
- The guardian options need a Normal Palace Style other than Vanilla or Vanilla Shuffle. They do not change the Great Palace.
- Gauntlet and Mario Mode do not fit in the game together with Flute Warp, Restart at Palaces on Game Over, Randomize Knockback, or Encounter Rate on Random. Mario Mode, Flute Warp and a guardian option often do not fit with Randomize Knockback or Encounter Rate on Random. The seed fails, and the program tells you which options you can turn off.
- With Item Rooms Per Palace on Random (Include Zero), some seeds take more than a minute to generate.

## Report a bug

Open an issue at https://github.com/TheGobOne/Z2Randomizer/issues. Include the beta name from the title bar, your flag string, the seed, what happened, and a screenshot if you can.
