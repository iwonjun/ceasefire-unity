#!/bin/bash
# 사용: Tools/FrameTest/run.sh [결과 폴더] [잴 것]   게임을 한 번 켜서 재고 표를 보여 준다. 먼저 make.sh를 돌린다.
# 잴 것: hangar,camp(처음 값, 약 2분 반) 또는 fields,camp(전장 맵 13개까지, 약 6분)
# 재는 동안 다른 게임이나 Unity가 켜지면 busy 파일을 둔다. 게임은 그 맵의 값을 버리고 조용해진 뒤 다시 잰다.
H="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$H/../.." && pwd)"; W="$(dirname "$R")/CFPerf"; O="${1:-$R/Captures/perf/last}"; mkdir -p "$O"; rm -f "$O"/{busy,busy.txt,errors.txt,perf.csv,battle.csv,gpu.txt}; D="$(cygpath -m "$O")"
others() { tasklist | grep -iE "^unity.exe|^ceasefire.exe" | wc -l; }
if [ "$(others)" -gt 0 ]; then echo "다른 Unity나 게임이 켜져 있다. 끝난 뒤에 다시 한다."; exit 9; fi
timeout 1150 "$W/Build/Perf/Ceasefire.exe" -perf "$D" -what "${2:-hangar,camp}" -logFile "$D/log.txt" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 > /dev/null & G=$!
powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$H/behind.ps1")" & # 창은 뒤에 두고 소리도 끈다
sleep 2; while kill -0 $G 2>/dev/null; do if [ "$(others)" -gt 1 ]; then [ -e "$O/busy" ] || date +%T >> "$O/busy.txt"; touch "$O/busy"; else rm -f "$O/busy"; fi; nvidia-smi --query-gpu=timestamp,utilization.gpu,clocks.gr,memory.used,temperature.gpu --format=csv,noheader >> "$O/gpu.txt"; sleep 0.7; done
wait $G; echo "exit $?"; rm -f "$O/busy"; [ -e "$O/busy.txt" ] && echo "다른 프로그램이 끼어든 때:" $(cat "$O/busy.txt"); grep -aE "\[CF\]" "$O/log.txt"; python "$H/read.py" "$D"
