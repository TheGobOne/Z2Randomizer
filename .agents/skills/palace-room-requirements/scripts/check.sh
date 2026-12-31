#!/usr/bin/env bash
# Usage: check.sh <Z2Randomizer checkout> <vanilla ROM> <build folder> [room name...]
# Builds into <build folder>, outside the checkout. Without room names it checks every bundled room.
set -euo pipefail
abs() { (cd "$1" && (pwd -W 2>/dev/null || pwd)); } # Git Bash needs the Windows form of a path
repo=$(abs "$1"); rom=$2; mkdir -p "$3"; out=$(abs "$3"); shift 3
here=$(abs "$(dirname "$0")")
rooms="$out/PalaceRooms.json"
dotnet build "$here/RoomCheck/RoomCheck.csproj" -c Release --artifacts-path "$out/build" \
  -p:Repo="$repo" -p:BundledRoomOutput="$rooms" -v quiet -nologo > "$out/build.log" || { grep -E "error" "$out/build.log" | sort -u; exit 1; }
dotnet "$(find "$out/build/bin/RoomCheck" -name RoomCheck.dll | head -1)" "$rom" "$rooms" "$@"
