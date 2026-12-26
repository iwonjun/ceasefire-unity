#!/bin/bash
# compare.sh <기체...>   설정화와 최종 모델을 같은 배율로 견주는 그림을 비교/ 에 만든다 (out/<기체>.glb 필요)
export PYTHONIOENCODING=utf-8
B="C:/Program Files/Blender Foundation/Blender 5.3/blender.exe"; S="${MECH_TMP:-$(cygpath -m "${TMPDIR:-/tmp}")/mech}/r"; R="C:/Users/lee09/Documents/Codex/2026-12-24/new-chat-2/outputs/Mechs_Final"
mkdir -p 비교 "$S"
one() { # 이름 지면행 px/스터드 | 헤드: 중심들 높이 폭 앞뒤 | 전신: 중심들 높이 폭 앞뒤
  export HEAD=$5 HEADW=$6 HEADZ=$7; "$B" -b -P render.py -- "out/$1.glb" "$S" "$1h" hf,hb,hl,hr,head,headback 1000 48 2>&1 | grep -E "Error|Traceback" | grep -v HIP
  python cmp_head.py "$R/$1.png" $2 $3 $4 "$S/$1h" "비교/$1_헤드.jpg" $5 $6
  export HEAD=$9 HEADW=${10} HEADZ=${11}; "$B" -b -P render.py -- "out/$1.glb" "$S" "$1b" hf,hb,hl,hr 1000 48 2>&1 | grep -E "Error|Traceback" | grep -v HIP
  python cmp_head.py "$R/$1.png" $2 $3 $8 "$S/$1b" "비교/$1_전신.jpg" $9 ${10}; unset HEAD HEADW HEADZ
  "$B" -b -P render.py -- "out/$1.glb" "$S" "$1" hero,heroback,front,back,left,right 1000 48 2>&1 | grep -E "Error|Traceback" | grep -v HIP
  "$B" -b -P render.py -- "out/$1.glb" "$S" "$1p" action 1000 48 pose 2>&1 | grep -E "Error|Traceback|POSE" | grep -v HIP; }
for n in "$@"; do case $n in
  RX-02) one RX-02 708 70 348,900,1429,1857 9.12 1.9 .37 348,900,1429,1857 4.95 9.9 .37;;
  B1)    one B1 733 69.55 341,918,1419,1853 9.44 1.967 -.1 341,918,1419,1853 5.1 10.4 -.1;;
  R-22)  one R-22 764 83.6 302,853,1333,1800 8.52 1.3 .19 302,853,1350,1783 4.55 9.3 .0;;
  R-21)  one R-21 728 77.9 330,905,1354,1786 8.55 1.5 .25 330,905,1378,1762 4.6 9.4 .0;;
esac; done
