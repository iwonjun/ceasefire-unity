#!/bin/bash
# final.sh <기체>   4096 최종본을 out/ 에 굽고, 비교 그림과 구조 검사까지 한다
B="C:/Program Files/Blender Foundation/Blender 5.3/blender.exe"; rm -f "out/$1.glb"
"$B" -b -P build.py -- $1 4096 24 "$(pwd -W)/out" 2>&1 | grep -E "s hulls|triangles|Error|Traceback|line [0-9]|NO FACE|done" | grep -v HIP
[ -f "out/$1.glb" ] || { echo "BUILD FAILED $1"; exit 1; }
bash compare.sh $1; PYTHONIOENCODING=utf-8 python check.py "out/$1.glb"
