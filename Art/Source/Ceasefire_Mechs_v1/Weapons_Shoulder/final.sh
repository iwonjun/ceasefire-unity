#!/bin/bash
# final.sh [무기...]   최종본을 out/에 굽고 가벼운 모양 두 단계와 구조 검사까지 한다. 네 자루를 한꺼번에 돌려도 30초쯤 걸린다
cd "$(dirname "$0")"; H="$(pwd -W)"; M="$H/../Mechs_Blender"; B="C:/Program Files/Blender Foundation/Blender 5.3/blender.exe"; mkdir -p out
for n in ${@:-SwarmPod SwarmPod_B1 FlarePod FlarePod_B1}; do (
  rm -f out/$n.glb; WEAPON_DIR="$H" "$B" -b -P "$M/build.py" -- $n $([ $n = BeamSaber ] && echo 1024 || echo 2048) 24 "$H/out" 2>&1 | grep -E "s hulls|triangles|texels|Error|line [0-9]|NO FACE|done" | grep -v HIP | sed "s/^/$n /"
  [ -f out/$n.glb ] || { echo "BUILD FAILED $n"; exit 1; }
  "$B" -b -P "$M/lod.py" -- $n "$H/out" "$H/out" 2>&1 | grep -E "^LOD|Error|line [0-9]" | grep -v HIP ) & done; wait
rm -f out/*.blend1; export PYTHONIOENCODING=utf-8 PYTHONDONTWRITEBYTECODE=1; for n in ${@:-SwarmPod SwarmPod_B1 FlarePod FlarePod_B1}; do python "$M/check.py" out/$n.glb out/${n}_LOD1.glb out/${n}_LOD2.glb; python "$M/flip.py" out/$n.glb out/${n}_LOD1.glb out/${n}_LOD2.glb; done
