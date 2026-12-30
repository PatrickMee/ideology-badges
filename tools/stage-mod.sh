#!/bin/sh
set -eu

SCRIPT_DIR=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
PROJECT_ROOT=$(CDPATH= cd -- "$SCRIPT_DIR/.." && pwd)
RIMWORLD_MODS_DIR=${RIMWORLD_MODS_DIR:-"$HOME/Library/Application Support/Steam/steamapps/common/RimWorld/RimWorld.app/Mods"}
TARGET_DIR="$RIMWORLD_MODS_DIR/IdeologyBadges"

ABOUT_SOURCE="$PROJECT_ROOT/About"
ASSEMBLIES_SOURCE="$PROJECT_ROOT/Assemblies"
PUBLISHED_ID_SOURCE="$ABOUT_SOURCE/PublishedFileId.txt"
PUBLISHED_ID_TARGET="$TARGET_DIR/About/PublishedFileId.txt"

require_file() {
    if [ ! -f "$1" ]; then
        echo "Required release file is missing: $1" >&2
        exit 1
    fi
}

require_file "$ABOUT_SOURCE/About.xml"
require_file "$ABOUT_SOURCE/Preview.png"
require_file "$ASSEMBLIES_SOURCE/IdeologyBadges.dll"
require_file "$PROJECT_ROOT/1.7/Assemblies/IdeologyBadges.dll"
require_file "$PROJECT_ROOT/LoadFolders.xml"

PREVIEW_BYTES=$(wc -c < "$ABOUT_SOURCE/Preview.png" | tr -d ' ')
if [ "$PREVIEW_BYTES" -ge 1048576 ]; then
    echo "About/Preview.png must be smaller than 1 MiB; it is $PREVIEW_BYTES bytes." >&2
    exit 1
fi

if [ -L "$TARGET_DIR" ]; then
    echo "Refusing to stage over the development symlink: $TARGET_DIR" >&2
    echo "Remove that symlink once, then rerun this command." >&2
    exit 1
fi

if [ -e "$TARGET_DIR" ] && [ ! -d "$TARGET_DIR" ]; then
    echo "The staging target exists but is not a directory: $TARGET_DIR" >&2
    exit 1
fi

mkdir -p "$TARGET_DIR/About" "$TARGET_DIR/Assemblies" "$TARGET_DIR/1.7/Assemblies"

UNEXPECTED_ENTRY=$(cd "$TARGET_DIR" && find . -mindepth 1 \( -type l -o ! \( \
    -path './About' -o -path './About/About.xml' -o -path './About/Preview.png' -o \
    -path './About/PublishedFileId.txt' -o -path './LoadFolders.xml' -o \
    -path './Assemblies' -o -path './Assemblies/IdeologyBadges.dll' -o \
    -path './LICENSE' -o -path './1.7' -o -path './1.7/Assemblies' -o -path './1.7/Assemblies/IdeologyBadges.dll' \
    \) \) -print -quit)
if [ -n "$UNEXPECTED_ENTRY" ]; then
    echo "Refusing to modify a staging directory containing unexpected content: $UNEXPECTED_ENTRY" >&2
    exit 1
fi

# The game creates this file after the first upload. Capture it in the source
# repository before synchronizing so future uploads update the same item.
if [ -f "$PUBLISHED_ID_TARGET" ]; then
    if [ -f "$PUBLISHED_ID_SOURCE" ] && ! cmp -s "$PUBLISHED_ID_TARGET" "$PUBLISHED_ID_SOURCE"; then
        echo "PublishedFileId.txt differs between source and staging; resolve it manually." >&2
        exit 1
    fi

    cp "$PUBLISHED_ID_TARGET" "$PUBLISHED_ID_SOURCE"
fi

cp "$ABOUT_SOURCE/About.xml" "$ABOUT_SOURCE/Preview.png" "$TARGET_DIR/About/"
cp "$PROJECT_ROOT/LoadFolders.xml" "$TARGET_DIR/"
cp "$PROJECT_ROOT/LICENSE" "$TARGET_DIR/"
cp "$ASSEMBLIES_SOURCE/IdeologyBadges.dll" "$TARGET_DIR/Assemblies/"
cp "$PROJECT_ROOT/1.7/Assemblies/IdeologyBadges.dll" "$TARGET_DIR/1.7/Assemblies/"

if [ -f "$PUBLISHED_ID_SOURCE" ]; then
    cp "$PUBLISHED_ID_SOURCE" "$PUBLISHED_ID_TARGET"
fi

echo "Staged clean Workshop content at:"
echo "$TARGET_DIR"
