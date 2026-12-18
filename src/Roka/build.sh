#!/bin/bash
# Builds the mod folder at D:\sts2mod-tools\dist\roka and installs it into the game's mods dir.
set -e

SRC=/d/sts2mod-tools/src/Roka
DIST=/d/sts2mod-tools/dist/roka
GAME_MODS="/d/Steam/steamapps/common/Slay the Spire 2/mods"
PY="C:/Users/35307/.dsh/dsh-runtimes/dsh-primary-runtime/dependencies/python/python.exe"
DOTNET="D:/sts2mod-tools/dotnet9/dotnet.exe"

cd "$SRC"
"$DOTNET" build -v q --nologo

rm -rf "$DIST"
mkdir -p "$DIST"

cp "$SRC/bin/Debug/roka.dll" "$DIST/roka.dll"
cp "$SRC/pckroot/roka.json" "$DIST/roka.json"
cp -r "$SRC/art" "$DIST/art"
rm -f "$DIST/art/MANIFEST.txt"
cp "$SRC/说明.txt" "$DIST/说明.txt"

"$PY" "$SRC/../../src/Shioli/tools/mkpck.py" "$SRC/pckroot" "$DIST/roka.pck"

rm -rf "$GAME_MODS/roka"
cp -r "$DIST" "$GAME_MODS/roka"

VER=$(grep -o '"version": *"[^"]*"' "$SRC/pckroot/roka.json" | sed 's/.*"version": *"//; s/"$//')
ZIP=/d/sts2mod-tools/dist/roka-$VER.zip
"$PY" "$SRC/../../src/Shioli/tools/mkzip.py" "$DIST" "$ZIP"

echo "installed -> $GAME_MODS/roka"
