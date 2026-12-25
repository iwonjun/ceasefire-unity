#!/bin/bash
set -eu
cd "$(dirname "$0")"
ZIG="${ZIG:-C:/Users/lee09/Documents/Codex/2026-12-22/new-chat-3/work/toolchain/ziglang/zig.exe}"
mkdir -p build
"$ZIG" c++ -std=c++17 -O1 -o build/MechBuilder.exe src/main.cpp
./build/MechBuilder.exe ../../Art/Generated
