---
name: palace-room-requirements
description: Add, review, or troubleshoot Z2Randomizer palace room requirements and Keys Per Palace logic. Use for directional exits, locked doors, floor keys, boss drops, item access, glove blocks, downstab and upstab, mirrored or linked rooms, and palace solvability regressions. Use it whenever a palace seed locks Link out, asks for an item it should not, runs out of keys, or never finishes building, and before any edit to a room's requirements.
---

# Palace room requirements

The randomizer never looks at a room's layout to decide if Link can cross it. It trusts the `requirements` in the room file. A wrong entry gives a seed that cannot be finished, or one that never builds, and no error names the room. So compare the entry with the layout every time.

## Work order

1. Run the checker on the room (next section) and read its map.
2. Write down what each trip needs: every pair of exits, then every key, bag, jar, 1-up and item from every entry.
3. Compare that with the entries, using the rules below.
4. Change the entry, run the checker again, then test (last section).

Room files are in `RandomizerCore/BundledRooms/`. The build joins them into `PalaceRooms.json`, so never edit that file. The field list is in `RandomizerCore/Rooms/README.txt`. `RandomizerCore/Requirements.cs` decides what an entry means.

## The checker

```bash
bash scripts/check.sh <checkout> <vanilla ROM> <build folder> ["room name" ...]
```

Use a build folder outside the checkout. With room names it draws each map: `#` solid, `G` breakable block, `D` locked door, `k` key, `i` other pickup, `e` elevator. Without names it checks every bundled room in a few seconds.

It reads rooms with the randomizer's own code, then moves a Link two tiles high through the map. He can fly. Sideways he breaks blocks with the glove, upwards he also needs upstab, and downwards downstab.

- What it says is blocked is blocked, unless Link fits through a one-tile gap. Fairy, crouching, falling blocks and crumbling bridges are not modeled.
- It never finds a missing JUMP, FAIRY or DASH, because its Link does not fall. Judge heights and pits from the map.
- Link can make 3-tile vertical jumps without the Jump spell by taking a running start (a running jump peaks 44 px up, clears the side check of a 3-tile ledge, and snaps Link onto the top). That counts as in-logic.
- In rooms with falling blocks, players are expected to leave and re-enter the room to reset falling blocks if an unfavorable pattern gets in the way (for example, to reach a high key). That counts as in-logic.
- Of 143 bundled rooms with glove or stab needs, its answer matched the file in 114. In 21 the file asks for more. Five of those were opened: two have a pit or a height that a flying Link ignores, and three are key piles where the file also asks for downstab, although the map can be dug from the side. In 6 the file asks for less, and 2 were unclear. (Checked 2026-12-28.)

| Heading | Meaning |
|---|---|
| BLOCKS | A trip or pickup needs GLOVE, UPSTAB or DOWNSTAB, and the file lets Link do it without |
| DOOR, asks for a key | The solver charges a key for a trip that does not pass the door |
| DOOR, asks for no key | The solver lets Link through a locked door for free. This is the worse one |
| DOOR, counts more doors | A door in the background map is counted too |
| ROUTE | The entry names an exit that the room does not have, so it never applies |
| MIRRORED COPY | The entry is right in the normal room and wrong in its mirror image |
| LISTED | The file asks for a tool the flying Link does not need. Look for pits and heights, or the entry is too strict |

A line in the output is a lead. Look at the map before you call it a bug, and play it before you tell anyone outside.

## How an entry is read

- The outer list means OR. An inner list means AND. `["GLOVE","DOWNSTAB"]` lets Link pass with either one. Blocks under his feet need both: `[["GLOVE","DOWNSTAB"]]`. winterSolsticeGP M1 and M5 had this mistake until 2026-12-29.
- A plain entry applies to every trip and every pickup. An entry with a `target` applies to `EXIT`, `KEY`, `ITEM` or `ANY`, and only on its `routes`.
- Plain entries and `target` entries are also joined by OR. With `["GLOVE", {"target":"KEY", ...}]`, the glove alone gives the key. If the key needs more than the exits do, write both as `target` entries.
- A route matches when its `from` and its `to` both match. An empty side matches everything. Routes in one entry are joined by OR.
- If no entry matches a trip and there are no plain entries, the trip is free.
- `KEY` and `ITEM` checks know where Link came from, and not where he leaves. A `to` in their routes is ignored.
- JUMP, FAIRY, REFLECT and SPELL also ask for enough magic containers. Do not add containers for them.
- `OUT_OF_LOGIC` is never met. Use it for a pickup or trip that does not exist from that side.
- `marioRequirements` is a separate copy for Mario Mode. If it is missing, Mario uses `requirements`. If it exists, change both.

## Directional exits

`from` is the side Link enters by, `to` the side he leaves by: WEST, EAST, NORTH, SOUTH. The `connections` string is in the order left, down, up, right. A drop zone is an entry from NORTH, even when the room has no exit up.

For something that blocks one exit in both directions, use two routes:

```json
{"target":"EXIT","requires":["GLOVE"],"routes":[{"to":["EAST"]},{"from":["EAST"]}]}
```

## Locked doors

- A map has one locked door at most. The game keeps the last one it reads, and shows it only if the item bit of that screen is set.
- Without a `target` entry that has KEY, the solver assumes that the door blocks every exit. That is right for a door in a corridor. It is wrong for a door beside an elevator or drop, or in front of an item.
- Give such a room an EXIT entry with KEY for the side behind the door. All its other trips are then free.
- If only the item is behind the door, use `{"target":"ITEM","requires":["KEY"]}`. The exits are then free.
- A fall through a pit puts Link at the same x in the room below, also inside a ceiling. Check on which side of the door he lands.
- The pool filter lets a room into a palace when any one of its entries can be met. A KEY entry can always be met, so in a room that also needs Glove, Jump or stabs it can let that room into palaces 1 to 6. Compare the pools before and after.
- Until the door is open, the solver does not look at the other needs of the free trips. A GLOVE entry on a free side is then skipped.
- The solver does not count keys in a door room until it has paid for the door, even keys in front of the door.
- Guardian doors (Gob Stuff fork) open when the guardian dies and cost no key. They need `NoMirror`.

Example: Vanilla P4 M18 has its elevator and east side in front of the door and only the west side behind it. The file lists nothing, so the trip from the elevator to the east side costs a key. The entry it needs:

```json
{"target":"EXIT","requires":["KEY"],"routes":[{"to":["WEST"]},{"from":["WEST"]}]}
```

M21 is the same room again. M33 has the door on the east side and already has the right entry. Mirror palaces swap the east and west routes of the copy (see below), so the same entry works in both forms.

A charge that is not real does harm too. In a version without this entry, some Palace 4 seeds with key logic never finished building. They finished after only these two entries were added.

## Keys, boss drops and items

- The solver turns a random bag, jar or 1-up into a key, then adds keys on the floor beside the left or right exit. So a bag behind glove blocks needs the tag `NoKeyTransform`, although it is no key in the file. That tag still lets the solver add keys on the floor. Use a KEY entry if the room has a real key there. An EXIT entry does not cover a key that is added beside an exit: use target ANY with a `from` route for the side that needs the tool.
- Any KEY `target` entry stops the solver from making keys in that room. The tags `NoKeyTransform` and `NoKeyCreation` stop one kind each.
- A boss gives one more key when the Boss Item option is off. KEY entries apply to that key too. The solver makes no keys in rooms with a boss.
- For an item room, put what the item needs in an ITEM entry, and what the exits need in EXIT entries.

## Mirrored and linked rooms

- Mirror palaces flip a room's map and exits. `Room.Mirror` also swaps EAST and WEST in the routes of both requirement sets (`Requirements.MirrorRoutes`). initsu's version does this from commit 67a37d40 (2026-12-28), and the Gob Stuff fork from commit f8994d90 (2026-12-28). In older versions an entry that names EAST or WEST is wrong in the copy. Check which version a seed came from.
- The checker's MIRRORED COPY lines show the copy after the swap. Each should match the normal line for the same room with east and west swapped.
- A room that was mirrored by hand has its own entry. Compare it with the original: "Vanilla P4 M17 (Mirrored)" had no KEY entry until 2026-12-29, although "Vanilla P4 M17" has one.
- Two linked rooms share one map. Both count its doors and keys, and each has its own requirements. The Gob Stuff fork counts the shared map once and puts no new keys in linked rooms (since 2026-12-29). In older versions, and in initsu's version of 2026-12-28 (read in the code, not run), one shared door costs two keys and one shared key counts as two when Link can reach both halves, which can leave a palace a key short. In the half that cannot get to the key, add `{"target":"KEY","requires":["OUT_OF_LOGIC"]}`.

## When a palace cannot be solved

`Palace.SolveKeyLogic` walks from the entrance. It opens doors in every order that the keys allow, and each order must open them all. If one stalls, it adds a key within reach and starts again.

1. Note the seed, the flags and the version. Find which palace fails and if it is the key check or the glove check that rejects it.
2. Count the doors and keys of the rooms in that palace. Compare a strange number with the sibling palaces.
3. Run the checker on every room with a door in that palace's pool.
4. Change only the entry you suspect, and repeat the same seeds. If they still fail, that entry is not the cause. Say so.

## Rules for tests

- Do not test key logic on Vanilla-style palaces. The Gob Stuff fork leaves them out (`RequiresSmallKeyValidation`); initsu's version did not on 2026-12-28.
- The key check never runs in the Great Palace. In Palace 6 it runs only with Blockers Anywhere or with the Magic Key removed.
- Add a case to `Tests/KeyLogicTests.cs` for a change to the logic. For a change to a room file, run `RoomValidatorTests`, `KeyLogicTests` and three seeds with that room in the pool.
- To prove what Link can do, play the room in an emulator with button presses and spells. Do not write to memory to put him there.
- Check a claim in the version it is about before you publish it. Rooms and code differ between the official release, initsu's version and forks.
- Change the repo, commit or push only when the user asks for it.
