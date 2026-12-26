#!/bin/bash
# RX-02 C++ 생성기: 컴파일하고 out/ 에 GLB, 텍스처, 치수표를 만든다.
set -e
cd "$(dirname "$0")"
ZIG="${ZIG:-C:/Users/lee09/Documents/Codex/2026-12-22/new-chat-3/work/toolchain/ziglang/zig.exe}"
mkdir -p build out
"$ZIG" c++ -std=c++17 -O2 -DNDEBUG -D_USE_MATH_DEFINES -w src/main.cpp -o build/RX02.exe
./build/RX02.exe out "${1:-4096}" ${2:-}   # 두 번째 인자가 있으면 빠른 확인용
