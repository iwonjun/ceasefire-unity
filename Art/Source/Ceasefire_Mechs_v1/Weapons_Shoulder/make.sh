#!/bin/bash
# make.sh <무기> <해상도> <샘플> <출력 폴더> <그림 폴더> <보기,...> [폭] [열] [손 기체 GLB]   만들고 바로 확인 그림을 만든다
B="C:/Program Files/Blender Foundation/Blender 5.3/blender.exe"; H="$(cd "$(dirname "$0")" && pwd -W)"; M="$H/../Mechs_Blender"; mkdir -p "$4" "$5"; rm -f "$4/$1.glb"
WEAPON_DIR="$H" "$B" -b -P "$M/build.py" -- $1 $2 $3 "$4" 2>&1 | grep -E "s hulls|triangles|by kind|texels|Error|line [0-9]|NO FACE|small|done" | grep -v HIP | sed "s/^/$1 /"
[ -f "$4/$1.glb" ] || { echo "BUILD FAILED $1"; exit 1; }
"$B" -b -P "$H/render.py" -- "$4/$1.glb" "$5" $1 $6 ${7:-1100} 32 $9 2>&1 | grep -E "Error|Traceback|line [0-9]" | grep -v HIP
f=(); IFS=,; for v in $6; do f+=("$5/$1_$v.png"); done; python "$M/sheet.py" "$5/$1.jpg" "${8:-2}" "${f[@]}"
