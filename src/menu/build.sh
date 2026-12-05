#!/bin/sh
# Builds NamedShortcutMenu.dll (x64) with MinGW-w64. Used by the release workflow.
set -e
cd "$(dirname "$0")"
OUT=${1:-.}
x86_64-w64-mingw32-g++ -std=c++17 -O2 -Wall -Wextra -shared -municode \
  -static -static-libgcc -static-libstdc++ \
  -o "$OUT/NamedShortcutMenu.dll" NamedShortcutMenu.cpp NamedShortcutMenu.def \
  -lole32 -lshell32 -lshlwapi -luuid
x86_64-w64-mingw32-strip "$OUT/NamedShortcutMenu.dll"
