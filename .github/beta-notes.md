Gob Stuff beta 4 is a test build of Zelda II Randomizer. It fixes the Rebonack sprite bug from beta 3 along with room pool, enemy shuffle, and app issues. It is built on the `testing` branch of initsu/Z2Randomizer (commit 495c885e) and is not an official release.

## Install

1. Download `Z2Randomizer-gob-stuff-beta-4-Windows.zip` below and unzip it to a new folder. Do not use Program Files.
2. Run `Z2Randomizer.exe`. The title bar says `[gob-stuff-beta-4]`. If Windows SmartScreen warns that the app is unrecognized, choose More info, then Run anyway. The beta is not code-signed.

For Linux or Mac, unzip the file for your system to a new folder and open a terminal in it:

- Linux (`linux-x64`): run `./Z2Randomizer`.
- Mac (`osx-arm64` for Apple Silicon, `osx-x64` for Intel): run `xattr -dr com.apple.quarantine .`, then `./Z2Randomizer`. The app is not signed by Apple.

The Linux and Mac zips are new, and we have not tested them yet.

The first time you start the beta, it copies the settings of your normal Z2R: your ROM, flags, presets and output folder. It does not change your normal Z2R. After that, the beta keeps its own settings in your user profile, so every later beta finds them.

The beta cannot find the settings of a program folder that has its own `Settings` folder, such as beta 2 or the Windows-Portable zip of Z2R. To use those, close the app and copy the files from that `Settings` folder into the beta's settings folder:

- Windows: `%LOCALAPPDATA%\Z2Randomizer-gob-stuff`
- Linux: `~/.local/share/Z2Randomizer-gob-stuff`
- Mac: `~/Library/Application Support/Z2Randomizer-gob-stuff`

Also copy your own files from `RoomPools`, `Rooms`, `Sprites` and `Music` into the new program folder.

Do not copy `portable_mode.txt`. With that file, the app uses the `Settings` folder beside the program and does not copy anything from your normal Z2R.

The app looks for a newer beta on GitHub when it starts, and when you choose Check For Updates in the cog menu. It only reads the list of releases and downloads nothing. If you are offline, it says nothing at start.

## Fixed in beta 4

- Rebonack is drawn right when he guards an item in palace 1, 2 or 5 with Shuffle Item Guardians.
- Restored "legacy of the wise man" in `Gob's Rooms.yaml`.
- Custom room pools can no longer pull Gauntlet-only rooms into a normal Great Palace.
- Enemy shuffle no longer places a second guardian in a custom guardian-door room.
- Gauntlet and item guardian Carock and Gooma fights no longer copy unrelated item requirements from custom Palace 4 or 5 boss rooms.
- The startup update notice no longer opens on top of another dialog, and the update window stays open with the page link if the browser fails to open.

## Already in beta 3

New in beta 3:

- Shuffle Item Guardians on the Palaces tab, below Item Guardian. Any of the six bosses from palaces 1 to 6 can guard an item in any of those palaces. Each item room gets its own random boss.
- The app tells you when a newer beta is out.
- The first start uses the settings of your normal Z2R. Later betas keep the settings you made in the beta.

Changed in beta 3:

- The same seed and flags can give a different game than in beta 2. Everyone in a race needs the same beta.
- When the Great Palace runs out of rooms for No Duplicate Rooms (By Layout), the app builds the remaining rooms with No Duplicate Rooms (By Layout and Enemy Set). It tells you when it did this and how to avoid it. In beta 2 these seeds failed.
- The Gauntlet has a new layout: a small hub in the center and one on each side, with three bosses around each side hub. You can fight them in any order. The blue door below the center opens when all six are dead. Its room has a fairy, a red jar and a statue of Thunderbird.
- Each Gauntlet boss has a new room, and Rebonack now rides in from the left.
- Mirror palaces with Item Guardian always exit to the overworld after the boss.
- With Instant Kill, no boss or enemy has more health than one hit takes. Rebonack and Thunderbird still need two hits.
- Options that do nothing with your other settings are now greyed out in the app: Great Palace length and Minimum Path to Dark Link with the Gauntlet, Random Styles Allow Vanilla with Random (Euclidean, Per Palace), and both dash options in Mario Mode.
- Generate resets options that your other settings turn off, so the settings on the screen can change when you press it.
- Maps are built faster. A slow seed went from 58 to 17 seconds.
- Barba and the flying heads of Helmethead shoot at a Link who is close to them. In the original game they drop the shot when Link is within 20 pixels, so jumping next to Barba or standing under a flying head stopped the fireballs. A flying head also turns to Link before it shoots, so it no longer drops the shot when Link stands behind it. Barba keeps the original rule for his facing. The energy ball shooters in palaces also shoot at a close Link now.

Fixed in beta 3:

Seeds and items:

- Include P-Bag Caves in Item Shuffle turned the two extra-large P-bags into large ones.
- Boss Rooms Exit to: More Palace did nothing in most Mirror palaces.
- Items you start with could appear again in the world.
- Random starting items could go over the Starting Item Limit or replace a Candle or Cross that you chose.
- Prevent Spell Item Chains could still leave a chain.
- With a start inside a palace, some seeds could not be finished: an item you needed, such as the Raft, was behind locked doors without enough keys. The palace's own keys are now enough to reach such an item. With Locked Doors Block Fairy, mixes that shuffle neither the overworld items nor the palace items can now fail with an error more often.
- With Remove Thunderbird and a Sequential, Random Walk or Tower Great Palace, seeds did not finish.
- With short Mirror palaces, Boss Rooms Exit to: More Palace and no vanilla rooms, some seeds could not be made, most often with only v5.0 rooms. These palaces now exit to the overworld after the boss.
- With Item Guardian, some palaces had only one item room layout to choose from, so it could repeat.
- When the overworld cannot be built, the seed now starts over up to three times.

Hints and spoiler:

- The Bagu and Upstab hints could be wrong. A hint, a person in a town or a town sign could also name a Candle or Cross that is not in the game.
- In Mario Mode without community text, a wizard could offer a spell with the wrong text.
- The spoiler now lists the real number of rooms in a shortened vanilla palace.
- With a custom room pool, the spoiler now names the pool file. The spoiler and the Palaces tab show a pool hash and a rooms hash. If both match, two players have the same pool.

In the game:

- Randomize Knockback made Link a little too fast at top speed.
- The Dash spell, Dash Always On and Randomize Knockback could freeze Link's walking animation.
- With Instant Kill, Thunderbird was blue from the start. He is now red until you cast Thunder, as usual.
- Two precautions, for faults that we have not seen in a game: shots of other bosses never use the wave of the harder Carock, and Flute Warp cleans up when you play the flute in the same moment as entering a town or cave.

In the app and tools:

- Pressing Cancel in Choose ROM Save Folder cleared the folder.
- The Flag String box turned red without a reason. It now says that the flag string is not valid in this version.
- The Random character sprite kept its first pick for the next seeds. If you copy your settings from beta 2, choose Random again.
- Output file names without `.nes` are corrected, so a spoiler no longer overwrites another one.
- A seed is made even if the settings cannot be saved. The app now also names a music file that does not load, and tells you when it cannot write to its folder.
- If your pool file is no longer in the RoomPools folder, the app now tells you which file it uses instead.
- You can now change tabs and reach Search with the arrow keys. Tab also goes back to Search while it is open.
- `CommandLine/Sample.json` crashed when you used it with `-c`.
- Many tooltips had wrong ranges, lists or option names.
- Wiki links in the dark theme and the Hints tab in the light theme are easier to read. Lists, number boxes and text boxes now have names for screen readers.
- The Rooms folder's README has a full list of the room file fields.

## Already in beta 2

- The Gauntlet Great Palace. Fight all the previous bosses before unlocking Thunderbird and Dark Link. It is very challenging. Have the Shield and Life spells and enough levels.
- Item Guardian and Boss Guardian on the Palaces tab. The key door in front of a palace item, or behind a palace boss, becomes a red door. No key opens it and Fairy cannot pass it. It opens when you kill the enemy that guards it.
- Random (Euclidean, Per Palace) as a Normal Palace Style.
- Your own room pools: files in the RoomPools folder, a Pool File drop-down and a Create custom rooms button on the Palaces tab. Gob's Rooms.yaml comes with the app. To use it, set Room Pool to Custom, then pick it under Pool File.
- Fire Spell 50/50 Random/Dash, and a dragon head above the entrance of Palace 6.

## Please test

- Set GP Palace Style to Gauntlet and play the Great Palace to the end. The blue door should stay shut until all six bosses are dead.
- Turn on Item Guardian and Boss Guardian, and play a few palaces in different palace styles. The red door should stay shut until the enemy that guards it is dead.
- Turn on Shuffle Item Guardians and fight the bosses that are not in their own palace. Tell us about any wrong graphics or colors.
- Turn on No Duplicate Rooms (By Layout) and play the Great Palace.
- Tell us about any crash, any wrong graphics in a boss fight, and any seed you cannot finish.

## Things to know

- Flag strings from other Z2R versions, including beta 1, beta 2 and beta 3, may not load in beta 4, or may load with different options. Make new ones in beta 4.
- The guardian options need a Normal Palace Style other than Vanilla or Vanilla Shuffle. They do not change the Great Palace.
- Mario Mode does not fit in the game with every option. With the Gauntlet, it does not fit with Flute Warp or Randomize Knockback, often not with Encounter Rate on Random, and sometimes not with Restart at Palaces on Game Over. Without the Gauntlet, it does not fit with Flute Warp, Randomize Knockback and Item Guardian all on. The seed fails, and the app tells you which options you can turn off.
- Option mixes that cannot work stop with an error. This can take about a minute.
- With Locked Doors Block Fairy, some mixes needed the Raft to reach the Magic Key and the Magic Key to reach the Raft. The app now refuses them at once and says what to change.
- If you start inside a palace with Fairy or Magic Key logic, spend its small keys there. They also open doors in other palaces, and the logic counts on you having them.

## Known issues

You do not need to report these:

- Some Mario Mode seeds have the wrong hurt sound.
- A few option mixes cannot build the Great Palace. The error says what you can change.
- With Locked Doors Block Fairy, vanilla palaces and the vanilla maps, starting with the Raft is not enough: the River Devil blocks the way to the Magic Key, and the Flute is inside a palace. Start with the Magic Key.
- In the Gauntlet's left hub, a rare Fairy cast at one exact elevator height can drop Link above Rebonack's ceiling. Walking right gets him stuck, and walking left leaves the palace.

## Report a bug

Open an issue at https://github.com/TheGobOne/Z2Randomizer/issues. Include the beta name from the title bar, your flag string, the seed, what happened, and a screenshot if you can.
