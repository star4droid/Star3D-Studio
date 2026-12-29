#!/bin/bash
# Opens one screen of the editor in every size, direction, language and text size, looks for layout faults and takes pictures.
#   tools/check-screen.sh PROJECTS PROJECT "Menu" "Publish the game"
# PROJECTS is the folder with the projects, PROJECT the one to open, the rest are the buttons that lead to the screen, by their English names.
# The pictures land in $OUT (a new folder when not set). Look at all of them: the check finds cut and hidden things, not ugly or wrong ones.
set -eu; cd "$(dirname "$0")/.."; [ $# -ge 3 ] || { sed -n 2,5p "$0"; exit 2; }
projects=$1 project=$2; shift 2; export OUT=${OUT:-$(mktemp -d)}; mkdir -p "$OUT"; s=$OUT/script.txt
printf 'size 412x892\nlang en\nphone x\ntap %s\nwait 9000\n' "$project" > "$s"
for lang in en ar; do for scale in 1 1.3; do for size in 412x892 892x412 360x640 640x360 800x1280; do
  printf 'size %s\nscale %s\nlang %s\nwait 500\n' $size $scale $lang >> "$s"; for b in "$@"; do printf 'tap %s\nwait 500\n' "$b" >> "$s"; done
  printf 'wait 500\ncheck %s\nshot %s/%s-%s-%s.png\n' "${!#}" "$OUT" $lang $size $scale >> "$s"
done; done; done
printf 'problems\n' >> "$s"; tools/ui.sh "$s" "$projects" 600 || { echo "faults above; pictures: $OUT"; exit 1; }; echo "pictures: $OUT"
