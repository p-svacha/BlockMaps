#!/bin/bash
# Compiles all scripts in Assets/Scripts with the compiler bundled with Unity (takes a few seconds) and prints errors.
# Does not touch the project: output goes to a temp directory. Unity must have compiled the project at least once.
cd "$(dirname "$0")/../.." || exit 1

VERSION=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt | tr -d '\r')
SDK="/c/Program Files/Unity/Hub/Editor/$VERSION/Editor/Data/DotNetSdk"
CSC=$(find "$SDK/sdk" -name csc.dll 2>/dev/null | head -1)
RSP=$(ls -t Library/Bee/artifacts/*E.dag/Assembly-CSharp.rsp 2>/dev/null | head -1)
[ -n "$CSC" ] && [ -n "$RSP" ] || { echo "Compiler or Unity response file not found (Unity $VERSION)."; exit 1; }

OUT=$(mktemp -d)
trap 'rm -rf "$OUT"' EXIT

# Reuse Unity's references and defines, but list the source files freshly so new and deleted files are respected
grep -vE '^[-/](out|refout|analyzer|additionalfile)' "$RSP" | grep -vE '^"?Assets.*\.cs"?' > "$OUT/refs.rsp"
find Assets/Scripts -name '*.cs' | sed 's/.*/"&"/' > "$OUT/src.rsp"

"$SDK/dotnet.exe" "$(cygpath -w "$CSC")" -nologo "@$(cygpath -m "$OUT/refs.rsp")" "@$(cygpath -m "$OUT/src.rsp")" "-out:$(cygpath -m "$OUT/check.dll")" > "$OUT/log" 2>&1
RESULT=$?
grep -E 'error' "$OUT/log" | sort -u | head -40
[ $RESULT -eq 0 ] && echo "Compile check OK ($(wc -l < "$OUT/src.rsp") files)" || echo "Compile check FAILED"
exit $RESULT
