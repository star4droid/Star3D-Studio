#!/bin/bash
# Builds the whole app: the player, its kit, then the editor's APK.
set -e; cd "$(dirname "$0")/.."; bash tools/build-player.sh "$@"; dotnet publish src/Editor.Android -c Release "$@"
apk=$(ls src/Editor.Android/bin/Release/net11.0-android/publish/*-Signed.apk); python3 tools/make-kit.py check "$apk"; ls -l "$apk"
