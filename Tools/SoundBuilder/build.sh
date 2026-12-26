#!/bin/bash
# 효과음(main.cpp)과 음악(music.cpp)을 다시 만들어 게임에 넣는다. 음악만: build.sh music [곡 이름]
set -e
cd "$(dirname "$0")"; mkdir -p build/music
ZIG="${ZIG:-C:/Users/lee09/Documents/Codex/2026-12-22/new-chat-3/work/toolchain/ziglang/zig.exe}"; BLENDER="${BLENDER:-C:/Program Files/Blender Foundation/Blender 5.3/blender.exe}"; OUT=../../Unity/Assets/Game/Audio
if [ "$1" != music ]; then "$ZIG" c++ -std=c++17 -O2 -s src/main.cpp -o build/SoundBuilder.exe; ./build/SoundBuilder.exe $OUT; fi
"$ZIG" c++ -std=c++17 -O2 -s src/music.cpp -o build/MusicBuilder.exe; ./build/MusicBuilder.exe build/music $2
"$BLENDER" -b --factory-startup -P encode.py -- build/music $OUT 2>&1 | grep -E "OGG|Error" # OGG로 줄인다
