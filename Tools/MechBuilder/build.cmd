@echo off
setlocal
cd /d "%~dp0"
if not exist build mkdir build
if not defined ZIG set "ZIG=%USERPROFILE%\Documents\Codex\2026-12-22\new-chat-3\work\toolchain\ziglang\zig.exe"
"%ZIG%" c++ -std=c++17 -O1 -o build/MechBuilder.exe src/main.cpp
if errorlevel 1 exit /b 1
build\MechBuilder.exe ../../Art/Generated
