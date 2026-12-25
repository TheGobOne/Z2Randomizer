Gob Stuff beta 1 is a test build of Zelda II Randomizer with guardian doors and a few other changes. It is built on the `testing` branch of initsu/Z2Randomizer (commit c762b181) and is not an official release.

## Install

1. Download `Z2Randomizer-gob-stuff-beta-1-Windows.zip` below and unzip it to a normal folder, not Program Files.
2. Run `Z2Randomizer.exe`. The title bar says `[gob-stuff-beta-1]`. If Windows SmartScreen warns that the app is unrecognized, choose More info, then Run anyway. The beta is not code-signed.

The beta keeps its settings in a `Settings` folder beside the program, so it does not change your normal Z2R settings. It does not check for updates. To update, download the next beta.

## What is new

- Item Guardian and Boss Guardian options on the Palaces tab. The key door in front of a palace item, or behind a palace boss, becomes a red door that no key opens and Fairy cannot pass. It opens when you kill the Guardian in front of it, or the boss. Guardians are immune to the Spell spell.
- Fire Spell has a new choice, 50/50 Random/Dash: Pair With Random or Replace With Dash, with an equal chance of each.
- A dragon head above the entrance of Palace 6, so you can tell it from Palace 3 at the door.
- Custom room pool files are .yaml files in a RoomPools folder. A Pool File drop-down on the Palaces tab picks one, and the Create custom rooms button opens a page where you click rooms to build a pool file.
- Tooltips of disabled checkboxes now show, so you can read what the option needs.
- Fixed a crash on start when there is no settings file.
- Fixed a bug from the original game where part of a window near the top of the screen could show the wrong colors.
- Fixed a Guardian jumping to Link when Link touched the red door from the right.
- Fixed seeds that never finished with short Mirror palaces and more than one item room.

## Please test

- On the Palaces tab, set Room Pool to Custom, then pick Gob's Rooms.yaml under Pool File.
- Turn on Item Guardian and Boss Guardian, use the Reconstructed, Loopy or Chaos palace style, and play a few palaces. The red door should stay shut until the Guardian or boss is dead, and no key should open it.
- Try to pass a red door as Fairy.
- Set Fire Spell to 50/50 Random/Dash and generate a few seeds.
- Tell us about any crash and any seed you cannot finish.

## Things to know

- Flag strings from other versions do not load in this beta, and flag strings from this beta do not load in other versions.
- The guardian options need a Normal Palace Style other than Vanilla or Vanilla Shuffle. Sequential, Random Walk, Vanilla-Weighted and Mirror get only some guardian rooms. Tower palaces never get a boss guardian.
- Thunder still kills a Guardian, and that opens the door.
- There is no guardian room in the Great Palace.

## Report a bug

Open an issue at https://github.com/TheGobOne/Z2Randomizer/issues. Include the beta name from the title bar, your flag string, the seed, what happened, and a screenshot if you can.
