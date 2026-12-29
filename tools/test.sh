#!/bin/bash
# Runs test programs: tools/test.sh           all of them, one line each
#                     tools/test.sh Render UI only these, with their last lines
set -u; cd "$(dirname "$0")/.."; root=$PWD; run="xvfb-run -a"; command -v xvfb-run > /dev/null || run=; bad=0
one() { local e; e=$(dotnet build "tests/$1.Tests" -c Release -v q 2>&1 | grep -E " error " | sort -u | head -6); [ -n "$e" ] && { echo "BUILD FAILED"; echo "$e"; return 1; }; (cd "${TMPDIR:-/tmp}" && timeout 600 $run dotnet "$root/tests/$1.Tests/bin/Release/net11.0/$1.Tests.dll" 2>&1); }
if [ $# -gt 0 ]; then for t in "$@"; do echo "== $t"; one "$t" | grep -aviE "libEGL|alsa|jack|server|FcConfig|dconf" | tail -20; [ "${PIPESTATUS[0]}" = 0 ] || bad=1; done; exit $bad; fi
# Pack takes arguments and is a tool of its own: it signs files and plays an exported APK on the desktop
for d in tests/*.Tests; do t=$(basename "$d" .Tests); [ "$t" = Pack ] && continue; o=$(one "$t"); c=$?; [ $c = 0 ] || bad=1; echo "== $t: $([ $c = 0 ] && echo passed || echo "FAILED ($c)") $(grep -aoE "ALL.*OK.*|[0-9]+ FAILED.*" <<< "$o" | tail -1)"; grep -aE "^ *FAIL" <<< "$o" | head -8; done; exit $bad
