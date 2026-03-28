#!/bin/bash
# Build script for Linux/Mac development
# Usage: ./Tools/build.sh [Release|Debug]

set -e

CONFIG="${1:-Debug}"
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT_DIR="$(dirname "$SCRIPT_DIR")"

echo "=== WorldBox Mods Build (${CONFIG}) ==="

# Build all projects
echo "Building Shared..."
dotnet build "$ROOT_DIR/Shared/Shared.csproj" -c "$CONFIG" --nologo -v q

echo "Building WorldForge..."
dotnet build "$ROOT_DIR/WorldForge/WorldForge.csproj" -c "$CONFIG" --nologo -v q

echo "Building OceanBox..."
dotnet build "$ROOT_DIR/OceanBox/OceanBox.csproj" -c "$CONFIG" --nologo -v q

echo ""
echo "Build complete!"

# Try to find WorldBox mods directory
WB_MODS=""
if [ -d "$HOME/.steam/steam/steamapps/common/WorldBox/Mods" ]; then
    WB_MODS="$HOME/.steam/steam/steamapps/common/WorldBox/Mods"
elif [ -d "$HOME/Library/Application Support/Steam/steamapps/common/WorldBox/Mods" ]; then
    WB_MODS="$HOME/Library/Application Support/Steam/steamapps/common/WorldBox/Mods"
fi

if [ -n "$WB_MODS" ]; then
    echo "Copying to WorldBox mods directory: $WB_MODS"

    mkdir -p "$WB_MODS/WorldForge"
    cp "$ROOT_DIR/WorldForge/bin/$CONFIG/WorldForge.dll" "$WB_MODS/WorldForge/"
    cp "$ROOT_DIR/Shared/bin/$CONFIG/WorldBoxMods.Shared.dll" "$WB_MODS/WorldForge/"
    cp "$ROOT_DIR/WorldForge/mod.json" "$WB_MODS/WorldForge/"

    mkdir -p "$WB_MODS/OceanBox"
    cp "$ROOT_DIR/OceanBox/bin/$CONFIG/OceanBox.dll" "$WB_MODS/OceanBox/"
    cp "$ROOT_DIR/Shared/bin/$CONFIG/WorldBoxMods.Shared.dll" "$WB_MODS/OceanBox/"
    cp "$ROOT_DIR/OceanBox/mod.json" "$WB_MODS/OceanBox/"

    echo "Mods deployed!"
else
    echo "WorldBox mods directory not found. Copy DLLs manually."
fi
