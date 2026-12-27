#!/bin/bash
# Builds the player that finished games are made from, then packs it into the editor.
set -e; cd "$(dirname "$0")/.."; dotnet publish src/Player.Android -c Release "$@"; python3 tools/make-kit.py
