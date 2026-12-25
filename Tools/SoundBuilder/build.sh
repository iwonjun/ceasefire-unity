#!/bin/bash
set -e
cd "$(dirname "$0")"; mkdir -p build
ZIG="${ZIG:-C:/Users/lee09/Documents/Codex/2026-12-22/new-chat-3/work/toolchain/ziglang/zig.exe}"
"$ZIG" c++ -std=c++17 -O2 -s src/main.cpp -o build/SoundBuilder.exe
./build/SoundBuilder.exe ../../Unity/Assets/Game/Audio
