Custom palace rooms

Put .json or .yaml room files directly here in Rooms/, then select
Custom under Palaces → Room Pool. The app refreshes the files before generation.

A pool file controls which rooms are included. Pool files are .yaml files in
the RoomPools folder: either the one beside the program (it holds the example
CustomRoomPool.yaml), or the RoomPools folder in the settings folder
(%LOCALAPPDATA%\Z2Randomizer-gob-stuff\RoomPools on Windows, or
Settings\RoomPools beside the program in portable mode). A file in the settings
folder replaces a program file with the same name. When Custom is selected,
the Palaces tab has a Pool File drop-down that lists every file.

Rooms in this folder default to group CUSTOM. Add CUSTOM to the pool's groups_include list, or
enable it through a groups entry:

groups:
- name: CUSTOM
  priority: 1

The optional priority setting tries these rooms before regular priority 0
rooms when they fit.

The full field reference, including boss values, overrides, vanilla ROM
references, segmented rooms, and requirements, is available at
https://github.com/Ellendar/Z2Randomizer/wiki/Rooms-File-Format


The JSON and YAML examples below describe the same room. Save just one.

JSON example

{
  "name": "Example Room",
  "author": "Your name",
  "targetPalaceNumber": null,
  "tags": ["Local"],
  "connections": "0101",
  "sideview": "27600F08F75010F1D2071082138F1305D9136071D409A021D20B7102D10EE30082C29080A00F08",
  "enemies": "0739445E8B7C44"
}

YAML example

name: Example Room
author: Your name
target_palace_number: null
tags: [Local]
connections: "0101"
sideview: "27600F08F75010F1D2071082138F1305D9136071D409A021D20B7102D10EE30082C29080A00F08"
enemies: "0739445E8B7C44"

Field reference

JSON names are shown. YAML also takes them with underscores: targetPalaceNumber
is target_palace_number. A file can hold one room or a list of rooms.

Required:
- name: must be unique.
- author: may be "".
- targetPalaceNumber: 1 to 7, or null for a room that fits palaces 1 to 6.
- connections: four digits for the left, down, up and right exits. 1 is open.
- sideview: the room's map data in hexadecimal, as the game stores it.
- enemies: the enemy data in hexadecimal. enemyShuffle can replace it.

Exits:
- hasDrop: true if the down exit is a pit and not an elevator.
- hasDroppableElevator: true if Link can also fall down the elevator shaft.
- isDropZone: true if Link can fall into this room from above.

Room type:
- hasItem, isEntrance, isBossRoom: true for that kind of room.
- boss: NONE, HORSEHEAD, HELMETHEAD, REBONACK, CAROCK, GOOMA, BARBA,
  THUNDERBIRD, DARK_LINK, or PALACE_DEFAULT for the palace's own boss.
- itemPresenceBits: four digits, one for each screen from the left. 0 removes
  the items and locked doors of that screen. The default is 1111.

Pool:
- group: the default in this folder is CUSTOM.
- tags: a list of names that a pool file can include.
- enabled: false keeps the room out of every pool.
- priority: rooms with a higher number are tried first. The default is 0.
- duplicateGroup: No Duplicate Rooms treats rooms with the same group name as
  the same room.
- overrides: the name of a room that this room replaces. Fields that you leave
  out are copied from that room.

Enemy shuffle (enemyShuffle), a list of enemies at an x and y position. It is
used when palace enemies are shuffled, and always if enemies is left out. Each
entry has one of:
- type: a random enemy. Small, Large, Ground, Flying or Generator. exclude
  lists enemies to leave out.
- enemy: a fixed enemy.
- one_of (oneOf in JSON): a list of choices. One of them is used.

Requirements (requirements, and marioRequirements for Mario Mode), a list of
what Link needs to cross the room. One entry is enough. An inner list needs all
of its parts: ["FAIRY", ["DASH", "JUMP"]] is Fairy, or Dash and Jump together.
An entry can also be limited to some routes:
  {"target": "EXIT", "requires": ["FAIRY"],
   "routes": [{"from": ["EAST"], "to": ["WEST"]}]}
target is ANY, EXIT, ITEM or KEY. The names of the requirements are in
RandomizerCore/RequirementType.cs in the source repository.

Rooms from the original game: set group to VANILLA, and vanillaPalaceNumber and
vanillaMap to the room's place in the ROM. sideview and enemies can then be left
out.

Two rooms in one map (segmented rooms): the second room has enabled false and
linkedRoomName with the name of the first. It uses the first room's sideview and
enemies.

Mirror palaces: mirrorSideview is the room's mirror image, for rooms that the
program cannot mirror by itself. The NoMirror tag keeps a room from being
mirrored.

suppressWarnings: a list of warning names to hide for this room.
