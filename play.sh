#!/bin/bash
# 사용: ./play.sh <이름> [추가 인자...]  자동 시험 한 번. 결과는 Captures/<이름>
D="$(cd "$(dirname "$0")" && pwd -W)"; N="$1"; shift; mkdir -p "$D/Captures/$N"; rm -f "$D/Captures/$N/"*.png
timeout 1000 "$D/Build/${CF_BUILD:-Windows}/Ceasefire.exe" -autoplay -shots "$D/Captures/$N" -logFile "$D/Captures/$N/log.txt" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 "$@"
echo "exit $?"; grep -aE "\[CF\]|Exception|^  at Ceasefire|Error" "$D/Captures/$N/log.txt" | sort -u -s -k1,1000 --stable | head -0; grep -aE "\[CF\]|Exception|at Ceasefire" "$D/Captures/$N/log.txt" | head -150
