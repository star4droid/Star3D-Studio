#!/bin/bash
# Drives the real editor on a desktop screen: tools/ui.sh SCRIPT [PROJECTS] [SECONDS]
# SCRIPT holds one command a line (see AGENTS.md). PROJECTS is the folder with the projects it may open.
# Needs xvfb-run and ffmpeg. The exit code is the number of failed steps.
set -u; cd "$(dirname "$0")/.."; [ $# -ge 1 ] || { sed -n 2,4p "$0"; exit 2; }
script=$(realpath "$1"); projects=$(realpath -m "${2:-$HOME/Star3D}"); out=${OUT:-$(mktemp -d)}; mkdir -p "$projects"
command -v dotnet > /dev/null || { echo "dotnet is not in PATH"; exit 1; }
errors=$(dotnet build src/Editor.Desktop -c Release -o "$out/editor" -v q 2>&1 | grep -E " error " | sort -u); [ -z "$errors" ] || { echo "$errors"; exit 1; }
timeout "${3:-400}" xvfb-run -a -s "-screen 0 2700x2100x24" "$out/editor/Star3D.Desktop" --projects "$projects" --test "$script" > "$out/log.txt" 2>&1; code=$?
grep -aviE "libEGL|alsa|jack|server socket|server request|FcConfig|dconf" "$out/log.txt"; echo "log: $out/log.txt"; exit $code
