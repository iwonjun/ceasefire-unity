# Unity 게임 「정전」 작업 안내 (Claude / Codex 공용)

혼자 하는 이야기 메카 게임이다. Roblox 4대4 게임과는 **따로 관리한다.** 구조와 명령은 [README_KO.md](README_KO.md), 이야기의 기준은 [Docs/이야기](Docs/이야기/README.md)에 있다.

## 두 게임 나누기 (사용자 결정, 2026-12-26)

| | Unity 「정전」 | Roblox 4대4 |
| --- | --- | --- |
| 폴더 | 이 저장소 | `Documents/Codex/2026-12-16/blender-4-4v4-pve-pc-l` |
| GitHub | `iwonjun/ceasefire-unity` | 그 폴더의 저장소 |
| 기체와 무기 원본 | `Art/Source/Ceasefire_Mechs_v1` | `outputs/redesign/Mechs_Roblox_v1` |

- 「정전」 작업은 이 폴더에서 세션을 열고, 파일도 이 저장소에만 만든다.
- Roblox의 수치나 모양이 필요하면 읽거나 복사해 온다. 그쪽 파일은 고치지 않는다.
- 보고서와 할 일 목록도 게임마다 따로 쓴다.

## 지킬 것

- **게임을 띄우지 않는다.** 사용자가 띄워 달라고 할 때만 창으로 실행한다. 확인은 `check.sh`와 `unity.sh`로 창 없이 한다.
- Unity는 프로젝트 하나에 한 번에 하나만 연다. 다른 세션이 쓰고 있으면 기다리거나 사본에서 돌린다.
- 배경은 C++(`Tools/MapBuilder`), 기체와 무기는 Blender로 만든다.
- 완성된 모델의 디자인과 비율을 요청 없이 바꾸지 않는다. 새 버전은 새 폴더에 만들고 이전 폴더를 지우지 않는다.
- 기체의 움직임은 무거워야 한다. 관성, 준비 동작, 느린 회전, 충격을 줄이지 않는다.
- 기체 음성은 짧은 영어로, 꼭 필요할 때만 낸다.
- 확인하지 않은 것은 "미검증"으로 적는다.
- `Unity/Assets/Game/Generated`는 Git에 없다. 다시 만들었으면 새 Release에 올리고 `Tools/generated_release.txt`를 고친다.
- Git LFS는 쓰지 않는다. 커밋 전에 `git status`를 보고 자기 파일만 담는다. 커밋과 푸시는 사용자가 말할 때만 한다.
- 사용 권리를 확인하지 않은 자료(인물 그림, 경보 음성)가 있으므로 공개 배포하지 않는다.
