Gob Stuff beta 6 is a test build of Zelda II Randomizer. The title bar says `[gob-stuff-beta-6]`. It reworks Gauntlet Barba's timing, restores smooth movement for Gauntlet Thunderbird, tunes Gauntlet boss damage, pulls in initsu's latest fixes from `testing`, and fixes several small bugs found in beta 5. It is built on the `testing` branch of initsu/Z2Randomizer (up to commit 4d58446e) with our fixes on top. It is not an official release.

## Install

Install steps, the Linux and Mac commands, and the settings copy are in [Download and play](https://github.com/TheGobOne/Z2Randomizer#download-and-play) in the README.

## Changed in beta 6

Gauntlet Great Palace bosses:

- Barba still rises, sinks and bobs twice as fast, and now stays up longer (about 3.5 seconds). Barba fires a second volley of fireballs about 2.1 seconds after the first before sinking.
- Thunderbird moves at normal speed again. The 25% speed change in beta 5 caused a 2-pixel stutter every 4th frame that looked like fluttering. Thunderbird still has double health and fires every 8 frames.
- Horsehead does 4x vanilla damage (up from 2x in beta 5; 1.5 blocks at Life 8).
- Helmethead does 2x vanilla damage on everything, including body contact and flying head contact. In beta 5 only his fireballs and flying head spit were doubled.
- Carock's beams do 2x vanilla damage (up from 1.5x in beta 5; 1.5 blocks at Life 8). His body contact stays at 1x.
- Gooma uses the same damage scaling as Thunderbird's fireballs (2.5 blocks at Life 8, down from 3 blocks in beta 5).
- Dark Link does 3x vanilla damage, capped at 255 (up from 1x in beta 5; 3 blocks at Life 8). This applies whether Thunderbird is in the palace or removed.
- The Gauntlet center hub now has curtains, a steel floor, and two inward-facing bird-knight statues so you can tell it apart from the two side hubs at a glance.

Other changes (from initsu's testing branch):

- Balanced attack effectiveness now uses the SGL curve (2, 3, 4, 6, 8, 12, 16 and 18 damage).
- Damaged settings files now show an improved recovery screen with the backup location and an option to continue without saving or reset.
- Startup folder errors now show an in-app error window on Windows, Linux and Mac.

## Fixed in beta 6

- In Gauntlet Barba's room, the two head statues on the pillars now face outward instead of into the pillars.
- When the Great Palace has to reuse a room layout under No Duplicate Rooms (By Layout), it now rerolls duplicate enemy sets for those rooms instead of skipping that check.
- The seed code now includes each room's item flags along with its layout and enemies.
- An empty or null desktop settings file now shows the warning and backs up the file instead of silently loading defaults.
- Custom rooms tagged as a Gauntlet gate can no longer enter normal palaces and are flagged by room validation outside Palace 7.
- The Item Rooms Per Palace tooltip now notes that with Zero selected and unmixed palace items, palaces 1 to 6 keep one item room each.

## Please test

- Set GP Palace Style to Gauntlet and play the Great Palace to the end.
- Check Barba's longer stay and second fireball volley, and confirm both pillar head statues face outward.
- Fight Thunderbird and confirm movement looks smooth again.
- Check how the updated damage feels on Horsehead, Helmethead, Carock, Gooma and Dark Link.
- Turn on Item Guardian, Boss Guardian and Shuffle Item Guardians and play a few palaces. Tell us about any wrong graphics, colors or doors.
- Turn on No Duplicate Rooms (By Layout) and play the Great Palace.
- Tell us about any crash, any wrong graphics in a boss fight, and any seed you cannot finish.

## Things to know

- Flag strings from other Z2R versions and older betas may not load, or may load with different options. A beta 5 flag string loads, but the same seed can give a different game. Racers need the same beta.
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
