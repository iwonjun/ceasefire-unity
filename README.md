# 정전 (Ceasefire)

한국어 | [English](README.en.md)

Unity 6로 만드는 Windows용 3인칭 메카 액션 게임이다. 혼자 하는 게임이고, 미션 12개와 결말을 처음부터 끝까지 이어서 할 수 있다.

맵과 소리는 C++ 프로그램이, 기체와 무기 모델은 Blender가 만든다. Unity 편집기 코드가 그 결과를 읽어 장면과 프리팹으로 조립한다. 그래서 맵을 고칠 때는 장면이 아니라 코드를 고친다.

![게임에 쓰는 기체 네 종](Docs/기체_화면.jpg)

## 한눈에 보기

| 항목 | 내용 |
| --- | --- |
| 엔진 | Unity 6000.3.5f2, URP 17.3, Input System 1.17 |
| 언어 | C#(게임, 편집기 도구), C++17(맵·소리 생성기), HLSL(셰이더), Python(보조 도구) |
| 플랫폼 | Windows, 키보드·마우스와 게임패드 |
| 맵 | 전투 맵과 거점 14개, 정비고 1개 |
| 상태 | 개발 중. 미션 12개와 결말이 모두 들어 있다. 난이도는 아직 다듬지 않았다 |

![실행 화면](Docs/실행_화면.jpg)

## 만드는 방식

```mermaid
flowchart LR
    A["C++ MapBuilder<br>맵 모양, 배치, 표면 재질"] -->|GLB, JSON, 재질 그림| D
    B["Blender<br>기체, 무기"] -->|GLB| D
    C["C++ SoundBuilder<br>효과음, 음악"] -->|WAV| D
    E["Roblox 판 Config.luau"] -->|balance.json| F
    D["Unity 편집기 코드<br>ContentBuilder"] -->|장면, 프리팹, 텍스처 배열| F["게임"]
```

- **맵:** [MapBuilder](Tools/MapBuilder)가 모양, 배치, 충돌 상자, 조명, 적이 나오는 자리를 모두 정하고 GLB와 JSON으로 낸다. Unity 쪽은 JSON 하나를 장면 하나로 바꾼다.
- **소리:** [SoundBuilder](Tools/SoundBuilder/src/main.cpp)는 녹음을 쓰지 않고 파형을 계산해 WAV로 쓴다.
- **전투 수치:** 앞서 만든 Roblox 게임([mech-prototype](https://github.com/iwonjun/mech-prototype))의 설정 파일에서 스크립트로 뽑는다. 게임 코드에는 숫자를 직접 쓰지 않고 [JSON 파일](Unity/Assets/Game/Resources/Data)에서 읽는다.
- **좌표:** 생성기와 Roblox는 스터드와 앞 = -Z를, Unity는 미터와 앞 = +Z를 쓴다. 게임 코드에서 이 변환은 [Rbx.cs](Unity/Assets/Game/Scripts/Core/Rbx.cs) 한 곳에서만 한다.

## 핵심 기술

### 그림 두 장으로 그리는 표면

![전장 맵](Docs/전장맵_화면.jpg)

벽과 바닥의 재질은 맵마다 따로 만들지 않는다. 칠한 쇠, 콘크리트, 벽돌, 바위 같은 재질 28가지를 BC7 텍스처 배열 두 장으로 묶어 모든 맵이 함께 쓴다. 벗겨진 칠, 흘러내린 녹, 바닥 얼룩, 젖은 자리, 쌓인 눈은 [Surface.hlsl](Unity/Assets/Game/Shaders/Surface.hlsl)이 위치와 면의 방향을 보고 그린다. 날씨 값만 바꾸면 같은 바닥이 마르거나 젖거나 눈에 덮인다.

### 애니메이션 파일이 없는 움직임

걷기, 부스트, 조준, 베기, 무릎 꿇기는 모두 [MechPose.cs](Unity/Assets/Game/Scripts/Mech/MechPose.cs)가 매 프레임 계산한다. 반동과 착지 같은 순간 반응은 임계 감쇠 스프링이라 여러 개가 겹쳐도 자연스럽게 돌아온다. 무릎 꿇는 깊이는 다리 길이에서 구하므로 비율이 다른 기체에도 같은 코드를 쓴다.

### 버스가 다니는 길 찾기

걷는 기체는 게임을 시작할 때 충돌 상자로 만든 NavMesh를 따라간다. 길이 12m쯤 되는 버스는 이 방법으로 모퉁이를 돌 수 없어 [Road.cs](Unity/Assets/Game/Scripts/Mech/Road.cs)를 따로 만들었다. 위치와 함께 차가 바라보는 방향까지 탐색하고, 한 걸음마다 차체 테두리가 벽에 닿는지 본다. 그래서 꺾기 전에 미리 바깥으로 벌린다.

### 사람 없이 끝까지 해 보는 시험

키보드, 게임패드, 시험 조종사가 모두 [GameInput.cs](Unity/Assets/Game/Scripts/Core/GameInput.cs)의 같은 입력을 쓴다. [AutoPlay.cs](Unity/Assets/Game/Scripts/Core/AutoPlay.cs)는 사람이 할 수 있는 입력만으로 대화, 전투, 결과 화면까지 진행하고 화면을 저장한다. 게임 창 없이 편집기 안에서도 돈다.

EditMode 시험은 240개다(v0.6 기준). 맵의 모든 임무 자리까지 걸어갈 수 있는지, 버스가 벽에 닿지 않는지, 벽이 카메라를 가리지 않는지, 발과 총이 바닥에 묻히지 않는지를 본다.

### 성능

RTX 4060 Ti, 2560×1440에서 잰 값이다. 목표는 60fps다.

| 곳 | 평균 | 가장 느린 1% 경계 |
| --- | --- | --- |
| 5번 미션 실제 전투, 약 40초 | 248fps | 4.9ms |
| 전장 맵 13개, 맵마다 가장 무거운 방향 | 131~233fps | 8.5ms |

2026-12-26에 쟀다. 전장 맵은 임무를 진행하지 않고 기체 다섯 대만 세운 상태로 쟀다.

## 실행하기

저장소에는 100MB가 넘는 파일을 넣을 수 없어 메시, 텍스처, 프리팹은 Release에 따로 있다.

준비물: Windows, [Unity 6000.3.5f2](https://unity.com/releases/editor/archive), Git, 로그인한 [GitHub CLI](https://cli.github.com/). 내려받는 생성물은 약 1.3GB다.

```powershell
git clone https://github.com/iwonjun/ceasefire-unity.git
```

```powershell
cd ceasefire-unity
```

```powershell
powershell -ExecutionPolicy Bypass -File Tools/restore_generated.ps1
```

1. Unity Hub에서 `Unity` 폴더를 연다.
2. `Assets/Game/Scenes/Hangar.unity`를 열고 Play를 누른다.
3. 실행 파일이 필요하면 메뉴에서 **Ceasefire → Windows용으로 만들기**를 고른다. `Build/Windows/Ceasefire.exe`가 생긴다.

메뉴의 **모두 다시 만들기**는 Release에 없는 생성기 출력이 필요하다. 먼저 [아래](#맵과-소리-다시-만들기)를 따른다.

[v0.6 Release](https://github.com/iwonjun/ceasefire-unity/releases/tag/v0.6)의 `Ceasefire_Windows.zip`은 Unity 없이 실행할 수 있다. 미션 12개와 결말이 모두 들어 있다.

## 조작

| 동작 | 키보드·마우스 | 게임패드 |
| --- | --- | --- |
| 이동 / 시점 | WASD / 마우스 | 왼쪽 / 오른쪽 스틱 |
| 대시(누르기), 부스트(유지) | Shift | L3, B 길게 |
| 가속 공격: 총을 들었으면 어깨 돌진, 칼을 들었으면 두 손 찌르기 | 부스트 중 총은 F, 칼은 왼쪽 클릭 | 부스트 중 X |
| 구르기 (공격이 닿는 순간 구르면 완벽 회피) | Ctrl, C | B |
| 점프(누르기), 호버(유지) | Space | A |
| 오른손 무장 (빔 라이플, 또는 탄이 한정된 기관단총) | 총을 들고 왼쪽 클릭 | RT |
| 정조준(누르고 있기) / 배율 | 오른쪽 클릭 / 휠 | LT / 십자키 좌우 |
| 총과 칼 바꿔 들기 | 휠(정조준하지 않을 때) | 십자키 좌우(정조준하지 않을 때) |
| 빔 세이버(이어 누르기: 연속 베기, 유지: 모아 베기, 약해진 적은 저절로 처형) | 칼을 들고 왼쪽 클릭 | X |
| 다연장 미사일 (누르고 있으면 적을 잡고, 놓으면 쏜다) | Q | RB |
| 채프·플레어 | X | 십자키 아래 |
| 냉각 탱크 | E | LB |
| 방열판 (기관단총을 들었으면 탄창 갈기) | R | Y |
| 동료에게 집중 공격 지시 | Z, 가운데 클릭 | R3 |
| 등 뒤 돌아보기(누르고 있기) | Tab | 보기 단추 |
| 일시 정지 | Esc | Start |

빔을 쏘면 열이 쌓인다. 70%를 넘기면 위력이 오르지만 과열되면 한동안 쏠 수 없다. 냉각 탱크를 쓰면 바로 풀린다.

## 맵과 소리 다시 만들기

C++ 컴파일러로 [Zig](https://ziglang.org/download/)를 쓴다. Git Bash에서 `ZIG`에 내 컴퓨터의 `zig.exe` 위치를 넣고 실행한다. 재질 그림에만 약 900MB가 든다.

```bash
export ZIG="C:/경로/zig.exe"
Tools/MapBuilder/build.sh
Tools/SoundBuilder/build.sh
./unity.sh all -quit -executeMethod Ceasefire.EditorTools.ProjectSetup.All
```

마지막 줄은 장면을 새로 만들고 실행 파일까지 빌드한다. 그 전에 Unity 편집기를 닫는다. 장면을 손으로 고친 내용은 사라진다.

## 폴더

| 위치 | 내용 |
| --- | --- |
| `Unity/Assets/Game/Scripts` | 게임 코드: 기체, 미션, 화면, 효과 |
| `Unity/Assets/Game/Editor` | 장면과 프리팹을 만드는 편집기 코드 |
| `Unity/Assets/Game/Shaders` | 표면, 하늘, 날씨, 빔 셰이더 |
| `Unity/Assets/Game/Tests` | EditMode 시험 |
| `Tools` | 맵·소리 생성기, 프레임 측정, 생성물 복원 |
| `Art` | 기체와 무기 GLB, 인물 그림, 생성기 출력 |
| `Docs` | 화면과 이야기 문서(결말까지 나온다) |

작업에 필요한 자세한 설명, 고치는 방법, 시험 명령은 [README_KO.md](README_KO.md)에 있다.

## 알려진 한계

- 미션은 대부분 자동 시험으로만 끝까지 확인했다. 사람이 처음부터 끝까지 해 본 기록은 없다.
- 4번은 마지막에 달아나는 적을 놓치기 쉽다. 난이도는 아직 다듬지 않았다.
- v0.5와 v0.6에서 바꾼 빛, 연출, 싸움 동작은 창 없는 시험으로만 보았다. 실제 창의 모습과 프레임, 소리 크기, 손맛은 확인하지 않았다.
- 인물 그림 5장은 직접 그렸다. 아직 그림이 없는 인물도 있다.
- 기체의 경보 음성은 Windows의 영어 음성으로 만든 임시 자료이고, 사용 조건을 아직 확인하지 않았다.
- 라이선스를 아직 정하지 않았다.
