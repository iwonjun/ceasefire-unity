#!/bin/bash
# 사용: ./unity.sh <로그이름> [Unity 인자...]
D="$(cd "$(dirname "$0")" && pwd -W)"; L="$1"; shift
"C:/Program Files/Unity/Hub/Editor/6000.3.5f2/Editor/Unity.exe" -batchmode -projectPath "$D/Unity" -logFile "$D/Unity/Logs/$L.log" "$@"
c=$?; echo "unity exit $c"; grep -aE "error CS|Exception:|: error|Scripting.*failed|\[CF\]" "$D/Unity/Logs/$L.log" | sort -u | head -60; exit $c
