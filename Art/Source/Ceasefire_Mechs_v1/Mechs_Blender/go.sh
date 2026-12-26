#!/bin/bash
# go.sh <기체> <해상도> <샘플> <보기> <폭> <열> [출력 폴더]   만들고 바로 확인 그림을 만든다
B="C:/Program Files/Blender Foundation/Blender 5.3/blender.exe"; S="${MECH_TMP:-$(cygpath -m "${TMPDIR:-/tmp}")/mech}"; O="${7:-$S/out}"
rm -f "$S/r/$1.jpg"; T0=$(date +%s)
"$B" -b -P build.py -- $1 $2 $3 "$O" 2>&1 | grep -E "s hulls|triangles|by kind|texels|Error|line [0-9]|NO FACE|small|done" | grep -v HIP
[ "$(stat -c %Y "$O/$1.glb" 2>/dev/null || echo 0)" -ge "$T0" ] || { echo "BUILD FAILED: $1"; exit 1; }
bash shot.sh "$O/$1.glb" $1 $4 $5 24 $1.jpg $6
