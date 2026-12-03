#!/bin/bash
# Times one full script compile: it deletes Library/Bee and Library/ScriptAssemblies, then runs a batch compile.
# Usage (Git Bash, in the project folder): docs/csharp-patch/time-compile.sh <path of Unity.exe> <label>
# The "Tundra build success (N seconds)" line is the script compile time. The wall time also has the Editor start.
U="$1"; L="$2"; P="$(pwd)"
rm -rf Library/Bee Library/ScriptAssemblies
s=$(date +%s.%N)
"$U" -batchmode -quit -nographics -projectPath "$(cygpath -w "$P")" -logFile "$(cygpath -w "$P")\Logs\time-$L.log"
code=$?
e=$(date +%s.%N)
errs=$(grep -c -E "error CS|error UMP" "Logs/time-$L.log")
printf '%s exit=%s wall=%.1fs errors=%s\n' "$L" "$code" "$(awk "BEGIN{print $e - $s}")" "$errs"
grep -E "Total cache size|ScriptCompilation.*(took|finished)|Finished compiling graph|Tundra build (success|failed)|ExitCode" "Logs/time-$L.log" | head -5
