#!/bin/bash
# shot.sh <glb> <이름> <보기,...> <폭> <샘플> <합친 그림.jpg> <열> [pose]   (확인용 렌더링)
B="C:/Program Files/Blender Foundation/Blender 5.3/blender.exe"; S="${MECH_TMP:-$(cygpath -m "${TMPDIR:-/tmp}")/mech}"
"$B" -b -P render.py -- "$1" "$S/r" "$2" "$3" "$4" "$5" $8 2>&1 | grep -E "Error|Traceback|error:|line [0-9]" | grep -v HIP
f=(); IFS=,; for v in $3; do f+=("$S/r/$2_$v.png"); done; python sheet.py "$S/r/$6" "$7" "${f[@]}"
