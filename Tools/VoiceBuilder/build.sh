#!/bin/bash
# 기체 경보 음성을 만든다. 말은 Unity/Assets/Game/Resources/Data/alarms.json의 Say. Windows에 깔린 영어 음성(Zira)으로 만든 임시 자료다.
set -e
cd "$(dirname "$0")"; rm -rf build; mkdir -p build
powershell -NoProfile -ExecutionPolicy Bypass -File speak.ps1 -Table "$(cygpath -w ../../Unity/Assets/Game/Resources/Data/alarms.json)" -Out "$(cygpath -w "$PWD/build")"
PYTHONIOENCODING=utf-8 python cockpit.py build ../../Unity/Assets/Game/Audio
