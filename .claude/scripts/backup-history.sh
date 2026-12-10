#!/bin/bash
SOURCE="$HOME/.claude/projects/-media-sajad-000C65ED00011CD1-ominrouter"
DEST="/media/sajad/Windows3/ominrouter/.claude/history-backup"

mkdir -p "$DEST"

if [ -d "$SOURCE" ]; then
    cp -au "$SOURCE/." "$DEST/"
    echo "Backup completed successfully."
else
    echo "Claude history folder not found."
    exit 1
fi
