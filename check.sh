#!/bin/bash
# 사용: ./check.sh <이름> [추가 인자...]  게임 창 없이 편집기 안에서 자동으로 한 판을 돌린다. 결과는 Captures/<이름>
D="$(cd "$(dirname "$0")" && pwd -W)"; N="$1"; shift; mkdir -p "$D/Captures/$N"; P="${CF_PROJECT:-$D/Unity}"
timeout "${CF_TIME:-900}" "C:/Program Files/Unity/Hub/Editor/6000.3.5f2/Editor/Unity.exe" -batchmode -projectPath "$P" -logFile "$D/Captures/$N/log.txt" -executeMethod Ceasefire.EditorTools.PlayCheck.Run -autoplay -shots "$D/Captures/$N" "$@"
echo "exit $?"; grep -aE "\[CF\]|Exception|error CS|at Ceasefire" "$D/Captures/$N/log.txt" | cut -c1-420
