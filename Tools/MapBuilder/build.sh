#!/bin/bash
# C++ 배경 생성기를 컴파일하고 GLB와 배치 파일을 만든다. Zig가 필요하다(ZIG 환경 변수로 위치를 바꿀 수 있다).
#   ./build.sh [모드...]   모드: all, fields, city, factory, ridge, plant, camp, mission05, training, armory, maps, mechs, surfaces, props(소품 그림 장 시범), bags(피란민의 짐 밑그림)
# 바뀐 파일만 다시 컴파일하고, 여러 모드는 동시에 돌린다.
set -e
cd "$(dirname "$0")"
ZIG="${ZIG:-C:/Users/lee09/Documents/Codex/2026-12-22/new-chat-3/work/toolchain/ziglang/zig.exe}"
OUT="../../Art/Generated"
mkdir -p build
# -fno-finite-math-only를 빼면 NaN 검사가 사라져 벽 무늬 좌표가 깨진다
CXX=("$ZIG" c++ -std=c++17 -O1 -ffast-math -fno-finite-math-only -DNDEBUG)
new(){ [ ! -f "$1" ] && return 0; local f; for f in "${@:2}"; do [ "$f" -nt "$1" ] && return 0; done; return 1; }
# 헤더가 바뀌면 그 헤더를 쓰는 맵만 다시 만든다
deps(){ case $1 in main) echo src/core.hpp src/maps.hpp src/armory.hpp;; *) echo src/core.hpp src/kit.hpp src/parts.hpp src/vehicles.hpp src/landmarks.hpp src/skins.hpp src/surfaces.hpp src/tex.hpp; case $1 in kits) ls src/kits.cpp src/modules.hpp src/nature.hpp src/hangar.hpp src/camp_kit.hpp;; mission05) ls src/nature.hpp src/modules.hpp src/hangar.hpp src/camp_kit.hpp src/mission05.hpp src/wiring.hpp 2>/dev/null;; camp) ls src/nature.hpp src/modules.hpp src/hangar.hpp src/camp_kit.hpp src/mission05.hpp src/wiring.hpp src/camp_fields.hpp 2>/dev/null;; ridge) echo src/nature.hpp; ls src/ridge*.hpp src/city_*.hpp;; *) echo src/nature.hpp; ls src/$1*.hpp;; esac;; esac; }
pids=()
for u in main kits city factory ridge plant mission05 camp; do
  if new build/$u.o src/$u.cpp $(deps $u); then "${CXX[@]}" -c src/$u.cpp -o build/$u.o & pids+=($!); fi
done
if [[ " $* " == *" props "* || " $* " == *" bags "* ]] && new build/Props.exe src/propmain.cpp src/props.hpp src/propmesh.hpp src/bags.hpp src/parts.hpp src/kit.hpp src/skins.hpp src/surfaces.hpp src/tex.hpp src/core.hpp; then "$ZIG" c++ -std=c++17 -O3 -ffast-math -fno-finite-math-only -s -DNDEBUG src/propmain.cpp -o build/Props.exe & pids+=($!); fi
if new build/Surfaces.exe src/surfmain.cpp src/surfaces.hpp src/tex.hpp src/core.hpp; then "$ZIG" c++ -std=c++17 -O3 -ffast-math -fno-finite-math-only -s -DNDEBUG src/surfmain.cpp -o build/Surfaces.exe & pids+=($!); fi
for p in "${pids[@]}"; do wait "$p"; done
if new build/MapBuilder.exe build/*.o; then "$ZIG" c++ -s build/main.o build/city.o build/factory.o build/ridge.o build/plant.o build/mission05.o build/camp.o build/kits.o -o build/MapBuilder.exe; fi
modes=("${@:-all}"); pids=()
for m in "${modes[@]}"; do
  if [ "$m" = surfaces ] || { [ "$m" = all ] && [ ! -f "$OUT/Surfaces/index.csv" ]; }; then ./build/Surfaces.exe "$OUT/Surfaces" & pids+=($!); fi
  if [ "$m" = props ]; then ./build/Props.exe "$OUT/Field/Props" & pids+=($!); fi
  if [ "$m" = bags ]; then ./build/Props.exe "$OUT/Field/Props" bags & pids+=($!); fi
  case $m in surfaces|props|bags) ;; fields) for k in city factory ridge plant camp; do ./build/MapBuilder.exe data "$OUT" $k & pids+=($!); done;; *) ./build/MapBuilder.exe data "$OUT" "$m" & pids+=($!);; esac
done
for p in "${pids[@]}"; do wait "$p"; done
