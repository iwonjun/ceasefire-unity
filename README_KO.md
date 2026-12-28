# 정전 (Ceasefire) — 첫 플레이 조각

1번 「첫 출근」, 2번 「보급로」, 3번 「능선의 불빛」, 4번 「검은 화물」, 5번 「남의 기체」, 6번 「돌아온 도시」, 7번 「10월의 밤」, 8번 「파수」, 9번 「냉각탑」, 10번 「명령 불복」, 11번 「송출」, 12번 「정전」과 결말 「가로등」을 이어서 하는 Windows용 Unity 프로젝트다. 이야기의 열두 미션과 결말이 모두 들어 있지만 완성된 게임이 아니다. 5번과 6번 말고는 창 없는 자동 시험으로 끝까지 돌려 보았다. 실제 게임 창에서 사람이 해 본 적은 없다(손맛, 소리, 프레임은 미검증).
Roblox 게임(`blender-4-4v4-pve-pc-l`)과 그 안의 자산은 건드리지 않고 복사해 썼다. 두 게임은 따로 관리한다. 작업 규칙은 [CLAUDE.md](CLAUDE.md)에 있다.

## 실행

`Build/Windows/Ceasefire.exe`

| 조작 | 키보드·마우스 | 게임패드 |
| --- | --- | --- |
| 이동 / 시점 | WASD / 마우스 | 왼쪽 / 오른쪽 스틱 |
| 대시(누르기)·부스트(유지) | Shift | L3, B 길게 |
| 구르기 (공격이 닿는 순간 구르면 완벽 회피) | Ctrl, C | B |
| 점프(누르기)·호버(유지) | Space | A |
| 오른손 무장 (빔 라이플 또는 기관단총) | 왼쪽 클릭 | RT |
| 정조준(누르고 있기) / 배율 | 오른쪽 클릭 / 휠 | LT / 십자키 좌우 |
| 빔 세이버(이어 누르기: 연속 베기, 유지: 모아 베기, 약해진 적은 저절로 처형) | F | X |
| 다연장 미사일 (누르고 있으면 적을 잡고, 놓으면 쏜다) | Q | RB |
| 채프·플레어 | X | 십자키 아래 |
| 냉각 탱크 | E | LB |
| 방열판 (기관단총을 들었으면 탄창 갈기) | R | Y |
| 세아 집중 공격 지시 | Z, 가운데 클릭 | R3 |
| 등 뒤 돌아보기(누르고 있기) | Tab | 보기 단추 |
| 대사 넘기기 / 장면 넘기기 | Space / Ctrl 길게 | A / Y 길게 |
| 일시 정지 | Esc | Start |

**오른손 무장.** B2는 싸우러 나가기 전에 둘 가운데 하나를 고른다(2026-12-27). 출격 대화가 끝난 뒤, 「미션 고르기」에서 바로 출격할 때, 실패한 뒤 「오른손 무장 바꾸기」에서 고르며, 고른 것은 저장된다. 처음에는 빔 라이플이다.

| | 빔 라이플 BR-07 | 기관단총 SG-40 |
| --- | --- | --- |
| 갈래 | 빔 무기 | 실탄 무기 |
| 묶이는 것 | 열. 쏠 때마다 25 | 탄. 40발 탄창 여덟 개, 320발이 전부다 |
| 다 쓰면 | 식히고 다시 쏜다 | 총을 버린다. 그 뒤로는 세이버로 싸운다 |
| 한 발 / 사이 | 88 / 0.45초 | 20 / 0.09초 |
| R | 방열판 | 탄창 갈기(1.6초). 뜨거우면(열 50% 이상) 방열판 |

탄창을 미리 갈아도 남은 탄은 버려지지 않는다. 정비 구역과 대화 뒤의 휴식으로는 탄이 차지 않고, 버린 총도 돌아오지 않는다. 실패해서 체크포인트부터 다시 하면 새 총을 들고 나온다. 어깨의 다연장 미사일은 총을 버린 뒤에도 쓸 수 있다. B1의 마크스맨은 전과 같다. 수치는 `enemies.json`의 `Weapons`에 있는 `SMG`와 `BeamRifle`이다.

**다연장 미사일.** 두 기체의 기본 무장이고, 왼 어깨의 발사관에서 나간다. Q를 누르고 있으면 조준점 둘레 17도 안에 보이는 적을 하나씩 잡고, 놓으면 잡은 적에게 나누어 쏜다. B2는 넷까지 잡아 여덟 발(11초마다, 열 20), B1은 셋까지 잡아 여섯 발(15초마다)을 쏜다. 잡은 적이 없으면 나가지 않는다. 조종사를 살려야 하는 기체와 코어를 남겨야 하는 기체에게는 팔다리로만 가고, 가는 사이에 그 팔다리가 부서지면 조종실에 닿아도 다치게 하지 않는다. 8번의 파수는 바로 겨눈 부위로만 가고, 조종석을 겨누면 잡지 않는다. B2의 유도 바주카는 빼고, 그 자리를 메우도록 B2의 미사일을 세게 했다(2026-12-27). 예전 키(V, 십자키 위)로도 쏜다.

**채프·플레어.** X로 뿌린다. 오른 어깨의 발사기에서 나간다. 세 번까지 쓰고 16초마다 한 번분이 찬다(정비 구역에서는 네 배 빠르다). 나를 쫓던 유도탄은 플레어로 가서 터지고, 2.6초 동안 적의 유도탄 조준이 풀리고 총포의 조준이 흩어진다. 5m 안까지 온 유도탄에는 늦다. 수치는 `enemies.json`의 `Weapons`에 있는 `Swarm`, `SwarmB1`, `Flare`다.

**정조준.** 누르고 있으면 카메라가 어깨에 붙고 탄이 한곳에 모인다. 대신 부스트를 못 쓰고 천천히 걷는다. 휠로 1.7배와 3.2배를 고른다. 조준점은 지금 탄이 퍼지는 만큼 벌어지며, 걷거나 잇달아 쏘거나 부스트하면 넓어진다. 쏠수록 총구가 들리고, 마우스를 내려 누르거나 잠깐 쉬면 돌아온다. 머리를 쏘면 1.6배로 아프다. 맞히면 짧은 소리와 표시가 나오고, 머리는 노란색, 멈추게 한 한 발은 붉은색이다.

**구르기.** Ctrl로 가려는 쪽으로 구른다. EN 16을 쓰고, 구르는 처음 0.44초는 맞지 않는다. 공격이 닿는 순간에 구르면 완벽 회피다. 시간이 잠깐 느려지고, EN이 돌아오고, 3초 동안 피해가 1.4배가 된다. 동작은 낙법이다. 발로 받아 무릎을 깊이 굽히고, 무릎, 골반, 어깨, 등의 차례로 비스듬히 바닥에 닿으며 충격을 나눈 뒤 그 힘으로 일어선다. 앞으로 구르면 왼쪽 어깨가, 오른쪽으로 구르면 오른쪽 어깨가 앞선다. 자세는 `MechMoves.cs`의 `Roll`에 있다.

**연속 베기와 처형.** 세이버를 이어 누르면 네 번까지 이어진다. 오른쪽 베기, 왼쪽 베기, 어깨로 밀치고 찌르기, 내려찍기 순서이고, 마지막 내려찍기는 적을 넘어뜨린다. 누르고 있으면 힘을 모았다가 놓을 때 크게 벤다. 1초쯤 다 모으면 돌격기는 한 번에 무릎을 꿇는다. 모으는 동안은 천천히 걸을 수 있고, 구르면 풀린다. 뒤에 붙은 적은 앞에 적이 없거나, 그 적이 덤비는 중이거나, 그쪽으로 이동 키를 누르고 있으면 돌아서며 벤다. 부스트 중에는 달려들며 베고, 공중에서는 내려찍고, 왼팔이 부서졌으면 발로 찬다. 맞은 적은 균형이 무너지고(표시 아래 노란 막대), 다 차면 무릎을 꿇는다. 처형에는 따로 누르는 키가 없다. 무릎 꿇은 적이나 내구가 25% 아래로 떨어질 적에게 칼이나 돌진이 닿으면 그대로 처형으로 이어진다. 총으로는 이어지지 않는다. 처형은 네 가지이고, 여느 적은 1초 안팎으로 짧게, R-22와 마지막 적은 길게 끝낸다. 카메라는 고정하지 않아서 그동안에도 마우스로 둘러볼 수 있고, 끝낸 뒤에는 바로 움직일 수 있다. 처형하는 동안은 맞지 않으며 내구를 되찾는다(긴 처형 26%, 짧은 처형 13%). 05소대처럼 조종사를 살려야 하는 기체는 처형 대신 무장만 뜯어낸다. 수치는 `weight.json`의 `Dodge`, `Combo`, `Charge`, `Poise`, `Finish`, `Feel`에 있다.

**적이 멈추는 모습.** 맞은 쪽과 무기에 따라 뒤로 날아가거나, 앞으로 고꾸라지거나, 팽이처럼 돌거나, 비틀거리다 무너진다. 팔이나 머리가 떨어져 나가고, 땅에 처박힌 뒤 안에서 한 번 더 터지고 연기가 오른다. 05소대와 R-9처럼 이야기에 쓰는 기체는 조용히 멈춘다. 수치는 `Death`에 있다.

**조종감.** 카야의 기체만 적보다 빨리 붙고, 멈추고, 방향을 튼다. 수치는 `Kaya`에 있다.

**밝기.** 어두운 전장은 불러올 때 그림자를 들어 올리고 기체에 약한 달빛을 얹는다. 편을 색으로 칠하지 않으며, 달빛, 머리 등, 공격 예고 불빛의 세기는 `Lamp`에 있다. 장면마다의 값은 `Night`에 있고, 설정의 "화면 밝기"로 60~200%까지 바꾼다.

**가리는 구조물.** 카메라와 내 기체 사이, 조준선의 앞부분에 걸린 구조물은 점무늬로 솎아 비쳐 보인다. 탄이 막히는 곳은 바뀌지 않는다. 총구 바로 앞이 막혔으면 막힌 자리에 ×가 뜬다. 벽 뒤의 적은 보여 주지 않는다.

**적의 근접 공격.** R-21은 두세 번 이어 베거나, 바닥에 원을 띄우고 뛰어 내려찍거나, 붉은 선을 따라 어깨로 들이받는다. R-22는 발을 굴러 둘레를 때린다. 나머지는 가까이 붙으면 찬다. 01, 02, 03, 05, 06, 11번에서는 내구가 낮은 후속기가 뒤따라온다.

**돌진.** 부스트나 대시로 적을 들이받으면 EN 12를 쓰고 적이 1.8초 동안 멈춘다. 하던 공격이 끊기고 피해를 1.35배로 받는다. 같은 적은 풀린 뒤 4.5초가 지나야 다시 멈춘다. R-9는 0.8초만 멈추지만, 공격하던 중이면 겹판이 바로 열린다. 05소대처럼 조종사를 살려야 하는 기체와 파수는 멈추기만 하고 다치지 않는다. 요새 R-7과 마지막 파수에게는 통하지 않는다. 수치는 `weight.json`의 `Gun`과 `Ram`에 있다.

## 미션

| 미션 | 하는 일 | 다시 시작하는 곳 |
| --- | --- | --- |
| 01 「첫 출근」 | 훈련장에서 이동, 부스트, 사격, 점프, 수리를 차례로 배우고, 담을 넘어온 R-21 둘에게서 정비고 문을 지킨다 | 처음, 습격 |
| 02 「보급로」 | 수송차 셋과 제철소를 가로지른다. 세아에게 다리를 맡기는 법을 배운다. 둘째 수송차를 겨눈 포탄은 몸으로 막는다 | 처음, 2차 습격 |
| 03 「능선의 불빛」 | 저격기를 피해 능선에 올라 중계탑을 되찾고 지킨다. 무너지는 철골을 받쳐 볼렌 조종사를 살린 뒤 R-9에게 다리를 잃는다(이길 수 없는 싸움이다) | 처음, 불이 켜진 뒤, R-9 |
| 04 「검은 화물」 | 비 오는 밤 수송대를 기다린다. 깨어난 RX-02의 오른팔을 떼고 다리를 쏘아 앉힌다. 코어를 부수거나 놓치면 실패다 | 처음, 화물이 일어날 때 |
| 05 「남의 기체」 | 비 오는 밤, CAMP 07의 발전기를 지킨다 | 처음, 2차 교전 |
| 06 「돌아온 도시」 | C-7 광장을 확보하고, 카야의 옛 보행기에서 기록을 꺼낸 뒤, 버스 두 대를 서쪽 교차로 너머까지 지킨다 | 처음, 시계탑 광장, 서쪽 교차로 |
| 07 「10월의 밤」 | 3년 전, 카야의 복구 보행기를 운전석에서 몰고 버스를 변전소 앞까지 이끈 뒤 스위치를 올린다. 싸움과 실패가 없다 | 처음, 변전소 |
| 08 「파수」 | B1과 B2 가운데 골라 타고 피란민 행렬과 함께 걷는다. 불이 일찍 켜져 깨어난 파수 셋 앞에서 90초를 버틴다. 안에 아군이 타고 있어 머리와 팔만 쏜다 | 처음, 불이 켜진 뒤 |
| 09 「냉각탑」 | 안개 속으로 발전소의 냉각탑까지 혼자 걷고, 탑 안에서 빌마의 R-9와 일대일로 싸운다. 마지막은 쏘지 않고 기다려야 끝난다 | 처음, R-9 앞 |
| 10 「명령 불복」 | 비 오는 새벽, 정비 트럭을 지키며 CAMP 07을 빠져나간다. 반만 열린 정문은 어깨로 민다 | 처음, 확인반, 정문 |
| 11 「송출」 | 중계소에서 차량, 발전기, 접시를 지키며 12분짜리 기록을 내보낸다. 확인반과 소각대는 서로도 싸운다 | 처음, 송출 시작, R-9가 돌아간 뒤 |
| 12 「정전」 | 발전소 마당에서 키 16m의 요새기 R-7의 코어 둘을 멈추고, 스위치를 내린다 | 처음, R-7 앞, 오른쪽 코어가 멎은 뒤 |
| 13 「가로등」 | 결말. 발전기를 실은 B1로 불 꺼진 골목을 걸으며 가로등 열 개를 켠다. 순서는 마음대로다. 싸움과 실패가 없다 | 처음, 첫 등이 켜진 뒤 |

1~4번은 카야의 B1을 탄다. 총 한 자루와 칼, 가벼운 다연장 미사일뿐이라 적의 내구(0.65배)와 받는 피해(0.7배)를 줄였다. 값은 `enemies.json`의 `Early`에 있다. 화면은 `Docs/미션01~04_화면.jpg`에 있다. 3번의 R-23은 아직 모델이 없어 R-21이 긴 붉은 선을 쏘는 모습이다.

미션을 끝내면 결과 화면의 「다음 미션」으로 이어진다. 제목의 「미션 고르기」에서는 대화부터 또는 전투부터 고를 수 있다. 6번의 화면은 `Docs/미션06_화면.jpg`에 있다.

| 6번의 파일 | 하는 일 |
| --- | --- |
| `Resources/Data/mission06.json` | 대사, 무전, 광장 대화, 기록 화면의 글 |
| `Scripts/Mission/MissionSpec.cs` | 플레이할 수 있는 미션의 목록(장면, 시작 자리, 다시 시작하는 곳) |
| `Scripts/Mission/Mission.cs`, `Mission05.cs`, `Mission06.cs` | 공통 진행과 미션마다의 차례 |
| `Scripts/Mission/FieldTalk.cs`, `RecordView.cs` | 전장에서 하는 대화, 옛 기록을 보는 화면 |
| `Scripts/Mech/Bus.cs`, `Road.cs`, `Ward.cs` | 버스 운전, 차체와 회전 반경을 따지는 길 찾기, 지켜야 하는 대상의 내구 |
| `Editor/Missions.cs` | 6번 장면에 임무 물건을 놓고 R-24와 옛 보행기 프리팹을 만든다 |

6번에서 맵과 다르게 한 것과 임시로 둔 것이다.

- 맵 생성기의 출력은 그대로 두고 `Editor/Missions.cs`가 임무 장면에서만 북서쪽 매점, 방벽 하나, 뒤 버스의 출발 자리를 옮긴다. 원래 자리로는 12.6m 버스가 시계탑을 돌지 못한다. 맵 배치를 바꾸면 이 값도 함께 본다.
- 버스 차체는 원래 크기의 78%다.
- 버스를 노리지 않은 적의 빗나간 탄은 버스에 35%만 피해를 준다.
- 05소대의 B1과 4번의 화물(RX-02)은 색만 바꾼 것이다. 그 기체에 있던 07소대의 흰 번호는 `Missions.cs`의 `Hide`가 옆 장갑 색으로 덧칠한다.
- 사미라와 마르타는 그림이 없어 이름과 글만 나온다.

### 7번 「10월의 밤」

걷기는 WASD, 크레인은 갈고리를 건 뒤 W(올리기)·D(담 쪽으로)·S(내리기)다. 갈고리를 걸고 스위치를 올리는 키는 빔 세이버와 같다(F, 패드 X). 화면은 `Docs/미션07_화면.jpg`에 있다. 게임이 아니라 편집기에서 찍은 것이다.

| 7번의 파일 | 하는 일 |
| --- | --- |
| `Resources/Data/mission07.json` | 대사, 무전, 기록 장치의 글 |
| `Scripts/Mission/Mission07.cs`, `PasuWatch.cs` | 미션의 차례, 표지판과 스위치, 길목의 파수 |
| `Scripts/Mech/Cockpit.cs`, `WorkLamp.cs`, `WalkerMate.cs` | 운전석과 크레인, 작업등, 함께 걷는 보행기 |
| `Editor/OctoberMission.cs` | `City_M07`에 운전석과 임무 물건을 놓는다. 재질은 `Assets/Game/Stage`에 있고 Git에 들어간다 |

맵과 다르게 한 것과 임시로 둔 것이다.

- 버스는 보행기 뒤에서 동쪽 변전소 앞까지 간다. 틈이 있는 벽은 스위치 옆으로 옮겼고, 표지판은 남쪽으로 2.4m 당겨 길 양옆을 막았다. 매점과 방벽은 6번과 같은 까닭으로 비켰다. 자리는 `Mission07.cs`와 `OctoberMission.cs`에 있다.
- 버스 정류장은 시계탑을 지난 동쪽에 있어, 무전은 시계 다음에 정류장 순서로 나온다.
- 파수(B1-P)의 둥근 머리에서 켜지는 육각 판은 게임이 모델의 판 자리마다 얹는다(`OctoberMission.cs`의 `Pasu`). 꺼진 판은 숨는다.
- 어머니와 파벨의 보행기는 6번의 옛 보행기와 같은 모델(B1-C)이다. 오르한과 마노는 등불과 목소리만 있다.
- 어머니, 파벨, 오르한, 마노, 파수는 그림이 없어 이름과 글만 나온다. 종, 변압기, 함성, 숨소리, 망치는 합성한 임시 음이다.

### 8번 「파수」

출격 전에 마르타에게 기체를 고른다. 「미션 고르기」에서는 `B1로 출격`, `B2로 출격`으로 바로 시작한다. 화면은 `Docs/미션08_화면.jpg`에 있다. 창 없는 자동 시험과 편집기에서 찍은 것이다.

| | B2 | B1 |
| --- | --- | --- |
| 무기 | 빔 라이플이나 기관단총, 빔 세이버, 다연장 미사일 8발 | 마크스맨(탄 10발), 블레이드, 다연장 미사일 6발 |
| 방어 장비 | 채프·플레어 3회 | 채프·플레어 3회 |
| 관리할 것 | 열. R로 방열판을 연다 | 탄창. R로 갈고, 비면 저절로 간다 |
| 몸 | 내구 675, 빠르다 | 내구 900, 느리다 |

- 파수는 세 발을 1.2초 간격(6번 봉인 기록과 같은 값)으로 쏘고 나서야 조준을 고친다. 둥근 머리나 총 든 오른팔이 부서지면 멈춘다. 다리는 부숴도 앉아서 쏜다.
- 지는 경우는 셋이다: 조종석(몸통)을 여러 번 맞혔을 때, 파수의 눈앞에서 벗어나 행렬이 맞았을 때, 내 기체가 멈췄을 때.
- 56초까지 앞의 두 기를 못 멈추면 세아가 남은 기체의 팔을 쏜다. 마지막 한 기는 사람들 앞에 있어 쏠 수 없고 막아서야 한다.

| 8번의 파일 | 하는 일 |
| --- | --- |
| `Resources/Data/mission08.json` | 대사와 무전. `pick`과 `options`가 고르기다 |
| `Scripts/Mission/Mission08.cs`, `Crowd.cs` | 미션의 차례, 등불을 든 행렬 |
| `Scripts/Mech/PasuPilot.cs` | 파수의 조준과 사격. 수치는 `enemies.json`의 `Pasu` |
| `Scripts/Mech/PlayerPilot.cs` | B1과 B2를 모두 몬다 |
| `Editor/PasuMission.cs` | `Factory_M08`에 파수, 행렬, 지휘 트럭을 놓는다 |

### 남은 문제 (2026-12-26)

창 없는 자동 시험에서 나온 것이다. 자동 조종은 사람과 다르게 움직이므로, 난이도는 직접 해 보고 정한다.

- **4번: 마지막에 놓치기 쉽다.** 팔을 뗀 뒤 다리를 쏘아 앉힐 시간이 10~20초다. 자동 시험 8번 중 4번 앉혔고 4번은 놓쳤다. 난이도는 고치지 않았다.
- **6번: 앞 버스를 잃을 때가 있다.** 끝까지 간 자동 시험 14번 중 2번, 2차 습격에서 앞 버스가 부서졌다.
- **12번: 아슬아슬하게 이긴다.** 자동 시험 20번 중 19번 이겼지만 가장 낮은 내구가 6~32%였다. 한 번은 시작하자마자 둘러싸여 87초 만에 졌다.

같은 날 고친 것이다. v0.5 실행 파일부터 들어 있다.

- **달아나는 적이 끼는 문제:** `EnemyPilot.Slip`. 0.8초 동안 나아가지 못하면 앞을 막은 기체를 밀고 다른 길로 돌아 나온다. 4번에서 끼던 자리에 일부러 끼워 보면 전에는 28번 중 18번 못 나왔고, 지금은 56번 모두 나온다.
- **벽에 붙은 기체가 지붕을 발밑으로 잡는 문제:** `Nav.Snap`. 발밑 2.5m부터 찾는다. 모든 적의 길 찾기에 쓰인다.
- **시험 도구가 긴 대화를 멈춤으로 보는 문제:** `AutoPlay`. 대화 시간은 세지 않는다.

임시로 둔 것과 대본과 다른 것이다.

- 3D 사람은 분위기를 깨서 일부러 넣지 않는다. 피란민 행렬과 13번의 이웃은 등불로, 3번에서 빠져나오는 조종사는 손전등으로만 보인다(`Crowd.Carry`). 새로 넣지 않는다.
- B1의 칼은 R-21의 칼을 빌려 쥐여 준 것이다.
- 창고 건물은 속이 막혀 있어, 파수 셋이 나오는 격납고를 동쪽 길가의 정비동 앞벽에 붙여 지었다(`SlideDoor`). 마지막 한 기는 창고 뒤로 돌아 북쪽에서 나온다.
- 투광등은 배치표보다 어둡게(45%) 했다. 그대로 두면 바닥이 하얗게 날아간다.
- 두르, 파수 조종사, F-2 관제는 그림이 없어 이름과 글만 나온다.
- 다음 날의 고르기는 다음 한두 줄만 바꾼다. 고른 답은 저장 파일의 `picks`에 남는다(`08.manner=joke`).

### 9번 「냉각탑」

화면은 `Docs/미션09_화면.jpg`에 있다. 자동 시험으로 끝까지 깨지는 것만 확인했다. 난이도, 소리, 손맛은 미검증이다.

| R-9의 공격 | 먼저 보이는 것 | 피하는 법 |
| --- | --- | --- |
| 돌진 베기 | 붉은 선(0.95초) | 옆으로 비킨다 |
| 돌며 베기 | 바닥 원(0.85초) | 원 밖으로 물러난다 |
| 산탄 두 번 | 왼 어깨의 겹판이 벌어진다(0.8초) | 상자 뒤로 간다 |

- 공격이 끝날 때마다 겹판이 2초 동안 열리고, 그동안만 피해가 크게 들어간다. 팔다리는 부서지지 않는다.
- 탑의 벽은 두껍다. 빗나간 빔이 한 번 튕겨 나오고 쏜 쪽도 맞는다(`Shots.Ricochet`). 싸우는 동안 네 문의 셔터가 닫힌다.
- R-9의 내구가 절반이 되면 둘 다 멈춘다. 방아쇠와 칼, 미사일을 5초 동안 건드리지 않고 무전이 끝나야 넘어간다. 쏘면 다시 센다.
- R-9의 어깨 겹판 셋은 모델에서 따로 나뉜 부품(`WingPlate1~3`)이고 뿌리의 핀을 축으로 벌어진다. 수치는 `enemies.json`의 `R9`, 움직임은 `EnemyPilot.R9.cs`에 있다.
- 정비고가 아닌 곳의 이야기는 장소 그림 위에서 한다. 대본의 `cam`이 `still:이름`이면 `Resources/Stills`의 그림이 나온다. 그림은 `Tools/StillBuilder/stills.py`(Blender)로 만들고 사람은 넣지 않는다.
- 9번부터의 대사는 `Tools/ScriptToData/convert.py 09`가 `Docs/이야기/대본`에서 옮긴다. 데이터를 손으로 고친 뒤에 다시 돌리면 고친 것이 지워진다.

### 10번 「명령 불복」, 11번 「송출」, 12번 「정전」

화면은 `Docs/미션10_화면.jpg`, `미션11_화면.jpg`, `미션12_화면.jpg`에 있다. 셋 다 창 없는 자동 시험으로 처음부터 끝까지 깨지는 것만 확인했다. 난이도, 소리, 손맛은 미검증이다.

- **10번**: 상대가 같은 하르벤이다. 05소대의 B1은 팔이나 다리 하나만 부서지면 그만두고, 조종석을 많이 쏘면 실패다. 확인반의 B1-I는 25m보다 멀면 화면에 표시가 나오지 않는다. 냉각 탱크는 한 번뿐이다. 정문은 열린 틈에 서서 문 쪽으로 계속 걸으면 밀린다.
- **11번**: 셋 가운데 하나라도 부서지면 실패다. 맞지 않는 동안에는 조금씩 고쳐진다. 이야기의 12분은 실제로 4분 남짓이다. `Mech.Side`가 다른 적끼리는 서로 쏜다.
- **12번**: R-7은 공격하는 동안에만 가슴의 덧문이 열린다. 오른쪽 코어가 멎은 뒤에 왼쪽이 열린다. 그 사이에 열이 96%까지 차고, 방열판을 열면 유리가 숫자를 센다. 머리 위 조종실과 남쪽 담의 온수 배관을 쏘면 실패다. 마지막 스위치는 니나가 말할 때까지 내려가지 않는다.

| R-7의 공격 | 먼저 보이는 것 | 피하는 법 |
| --- | --- | --- |
| 총열 | 붉은 선과 도는 소리(2초) | 벽 뒤로 간다 |
| 망치 | 왼팔이 올라가고 바닥에 원(1.5초) | 뛴다 |
| 미사일 | 바닥의 작은 원 여섯 | 원에서 벗어난다 |
| 머리 위 광선 | 바닥의 붉은 호(1.5초) | 앞이나 뒤로 벗어난다 |

| 파일 | 하는 일 |
| --- | --- |
| `Scripts/Mission/Mission10.cs`, `Mission11.cs`, `Mission12.cs` | 미션의 차례 |
| `Scripts/Mech/Fortress.cs`, `HotPipe.cs`, `Truck.cs` | R-7, 온수 배관, 정비 트럭. 수치는 `enemies.json`의 `R7`, `Relay`, `Truck` |
| `Editor/LateMissions.cs`, `Fortress.cs` | 장면에 임무 물건을 놓고 R-7 프리팹을 조립한다. 화면은 `Snapshot.Escape`, `Snapshot.Relay`, `Snapshot.Dark` |
| `Art/Generated/Mechs_Blender/R7*.glb` | R-7 모델. 만드는 코드는 `Art/Source/Ceasefire_Mechs_v1/Mechs_Story`에 있다 |

### 13번 「가로등」 (결말)

화면은 `Docs/미션13_화면.jpg`에 있다. `Scripts/Mission/Mission13.cs`가 차례를, `Editor/LateMissions.cs`의 `Rig13`과 `EndMission`이 발전기를 실은 B1(`B1_End`)과 골목의 물건을 맡는다. 다섯 번째 등부터 카야가 콧노래를 부른다(`hum_song_1~4`, `Tools/SoundBuilder`). 화면은 `Snapshot.End`로 찍는다.

### 정비고 이야기, 도색, 마크

제목 화면의 「정비고 이야기」에서 미션 사이의 대화 19편을 듣는다. 앞 미션을 끝내면 하나씩 열리고, 처음 들으면 일러스트 8장, 도색 6종, 부대 마크 5개 중 하나를 받는다. 받은 도색과 마크는 「도색과 마크」에서 고르며 성능은 바뀌지 않는다.

- 글은 `Docs/이야기/대본/정비고_1장~4장.md`에 있다. `Tools/ScriptToData/talks.py`가 `Resources/Data/talks.json`으로 옮긴다. 언제 열리는지, 카메라, 장소 그림, 열리는 것은 그 파일의 `PLAN`에서 고친다.
- 고르기와 기록은 `Scripts/Mission/Talks.cs`, 화면은 `Menus.cs`의 `Stories`, `Got`, `Gallery`, `Wardrobe`, 재생은 `HangarStage.cs`의 `Tell`이 맡는다. 이야기마다 그때의 정비고(어느 기체가 서 있는지)를 차려 놓는다.
- 도색은 `Editor/PaintJobs.cs`가 기체의 색 그림을 바꿔 만든다. 마크 그림과 붉은 연필 글씨는 `Tools/PaintBuilder/paint.py`가 그린다. 마크는 어깨 장갑의 굴곡을 따라 만든 `MarkSpot` 메시에 붙는다.
- `-talks [-only marta1,nina2]`로 켜면 이야기를 자동으로 끝까지 넘기고 도색과 마크를 차례로 입혀 사진을 남긴다.

### 음악

아홉 곡을 `Tools/SoundBuilder/src/music.cpp`가 악보에서 만든다. 곡이 바뀌면 앞 곡이 줄어들며 겹친다. 주제 가락은 카야의 콧노래를 제 음정으로 고친 것이다.

| 곡 | 쓰는 곳 |
| --- | --- |
| `music_title` | 제목 화면 |
| `music_hangar` | 미션 앞뒤의 정비고 |
| `music_talk` | 정비고 이야기 |
| `music_tension` | 싸움 사이의 이동과 기다림 |
| `music_battle` | 보통 싸움 |
| `music_duel` | 3, 9번의 R-9와 4번의 RX-02 |
| `music_sorrow` | 아군과 싸우는 8, 10번과 11번의 송출 |
| `music_fortress` | 12번의 요새기 |
| `music_end` | 13번의 끝과 그 뒤의 정비고 |

## 기체 경보

기체가 비행기의 조종석처럼 위험과 상태를 소리, 음성, 화면 글로 알린다. 5번, 6번, 8번에서 나온다. 싸움이 없는 7번에는 없다. 설정의 「기체 경보」에서 끔, 소리만, 소리와 음성을 고르고, 「경보 음량」으로 효과음과 따로 크기를 맞춘다.

음성은 짧은 영어 낱말 여덟 개만 쓰고, 나머지는 신호음과 화면의 한국어 글로 알린다.

| 음성 | 언제 | 같은 말을 다시 하기까지 |
| --- | --- | --- |
| Evade | 대포와 빔의 조준이 굳기 바로 앞 | 20초 |
| Missile | 나를 쫓는 유도탄이 발사됐을 때 | 25초 |
| Lock | 옆이나 뒤에서 새로 겨눌 때. 정면은 신호음만 낸다 | 25초 |
| Warning | 다리 손상, 과열, 기체 위험, 발전기·버스 위험 | 8초 |
| Caution | 팔·조준 장치 손상, 기체 손상, 과열 주의 | 15초 |
| Bingo | 출력(EN)이 4분의 1 아래 | 30초 |
| Low / Out | B1의 잔탄 3발 / 빈 탄창으로 쏠 때. 플레어가 한 번 남았을 때 / 다 썼을 때 | 30초 / 20초 |

| 신호음 (RWR처럼) | 뜻 |
| --- | --- |
| 높은 두 음 / 낮은 세 음 | 총포가 새로 겨눔 / 유도탄이 새로 겨눔 |
| 빨라지는 높은 삑 → 이어지는 음 | 대포와 빔이 쏘기까지 남은 시간 → 피할 순간 |
| 낮은 삑 → 오르내리는 음 → 짧은 두 음 → 빠르게 떨리는 음 | 유도탄이 노림 → 발사 → 쫓아오는 중(가까울수록 잦다) → 30m 안(화면에 M) |
| 짧게 되풀이되는 음 → 삑 → 높은 음 | 다연장 미사일이 적을 찾는 중 → 하나 잡음 → 더 잡을 적이 없음 |
| 짧고 낮은 버저 | 쏠 수 없음(장전 중, 잡은 적 없음, 플레어 없음) |
| 올라가는 세 음 | 다연장 미사일 장전 완료, 플레어 다시 채움 |
| 내려가는 음 | 유도탄이 플레어로 갔음 |

- 겨눔과 유도탄의 소리는 위협이 있는 쪽(왼쪽, 오른쪽)에서 난다.
- 같은 낱말을 쉬는 동안(`Rest`)에는 소리와 글만 나온다. 한 번에 하나만 울리고, 훨씬 급한 것은 앞의 것을 끊고, 때를 놓친 것은 버린다.
- 말하는 동안 배경 음악이 절반으로 줄어든다. B1의 목소리는 B2보다 조금 낮다.
- 8번의 파수에게는 "Evade"를 말하지 않는다. 행렬 앞에서 버텨야 하는 미션이다.
- 유도탄이 쫓아오면 화면 글에 채프·플레어 키를 함께 보여 준다. 장전 완료, 보충 완료, 기만 성공은 음성 없이 신호음과 글로만 나온다.
- Altitude, Pull Up, Jammer는 넣지 않았다. 게임에 비행 고도와 전파 방해가 없다.

| 바꿀 것 | 파일 | 그다음 |
| --- | --- | --- |
| 말, 급한 정도, 쉬는 시간 | `Resources/Data/alarms.json` | 말(`Say`)을 바꿨으면 `Tools/VoiceBuilder/build.sh` |
| 경보음 | `Tools/SoundBuilder/src/main.cpp`의 `tone_` | `Tools/SoundBuilder/build.sh` |
| 언제 울릴지 | `Scripts/Mech/Alarms.cs` | |
| 차례와 끼어들기 | `Scripts/Mech/Callouts.cs`, 시험은 `AlarmTests.cs` | |

소리 파일을 바꿨으면 `./unity.sh sounds -quit -executeMethod Ceasefire.EditorTools.ContentBuilder.Sounds`로 다시 넣고 빌드한다.

## GitHub에서 받기

저장소 `iwonjun/ceasefire-unity`는 비공개다. 이야기와 설정은 `Docs/이야기`에 있고 `README.md`부터 읽는다.

100MB가 넘는 파일은 Git에 올릴 수 없어, Unity가 읽는 생성물(메시, 텍스처, 프리팹)은 Release의 `Unity_Generated.zip`에 따로 있다. 저장소를 받은 뒤 한 번 실행한다. Unity 6000.3.5f2와 로그인한 GitHub CLI(`gh`)가 필요하다.

```powershell
powershell -ExecutionPolicy Bypass -File Tools/restore_generated.ps1
```

| 곳 | 들어 있는 것 |
| --- | --- |
| Git | 코드, 장면, 대본, 수치, C++·Python 생성기, Blender 기체와 무기, 소리, 인물 그림, 문서 |
| Release | `Unity_Generated.zip`(생성물)과 `Ceasefire_Windows.zip`(1번부터 결말까지 들어 있는 실행 파일). 최신은 v0.5 |
| 올리지 않는 것 | `Art/Generated`의 Field, Mission05, Surfaces. `Tools/MapBuilder/build.sh`로 다시 만든다 |

생성물을 다시 만들면 `Unity/Assets/Game/Generated` 폴더를 압축해 새 Release에 올리고, `Tools/generated_release.txt`의 태그와 SHA-256을 바꾼다. 바꾸지 않으면 새로 받는 사람에게 옛 생성물이 간다.

## 폴더

| 위치 | 내용 |
| --- | --- |
| `Tools/MapBuilder` | 배경 생성기(C++). 모듈 모양과 배치, 충돌 상자, 조명, 적이 나오는 자리를 모두 여기에서 정한다 |
| `Tools/SoundBuilder` | 효과음 합성기(`main.cpp`)와 음악 작곡·합성기(`music.cpp`), C++ |
| `Tools/VoiceBuilder` | 기체 경보 음성을 만드는 도구. Windows 음성으로 읽고 조종석 스피커 소리로 바꾼다 |
| `Tools/PortraitBuilder` | 인물 그림의 회색 배경을 지우는 도구(Python). 예전 코드 그림은 `old`에 보관 |
| `Art/Characters` | 인물 그림 원본. 지금은 받은 그림 다섯 장을 임시로 쓴다. 마르타는 아직 없다 |
| `Tools/ExportBalance` | Roblox `Config.luau`에서 수치를 뽑는 도구(Python) |
| `Art/Source` | 기체와 무기의 Blender 원본(`Ceasefire_Mechs_v1`), 인물 그림 프롬프트(`Ceasefire_Characters_v1`) |
| `Art/Generated` | 생성기의 출력. 직접 고치지 않는다 |
| `Unity/Assets/Game` | 게임 코드, 대본, 수치, 셰이더 |
| `Unity/Assets/Game/Generated` | 편집기가 만든 재질·메시·프리팹. 직접 고치지 않는다 |

## 전장 맵

12개 미션과 결말, 야전 트럭 거점의 맵을 모두 C++로 만들었다. 2026-12-25에 정비고와 5번(CAMP 07 비 오는 밤)을 포함한 모든 맵을 새 기체의 질감에 맞춰 사실적으로 다시 다듬었다. 화면은 `Docs/전장맵_화면.jpg`, 기체를 세운 화면은 `Docs/맵과_기체_화면.jpg`에 있다. 이야기에 나오는 건물과 탈것은 같은 날 세부를 한 번 더 크게 올렸다(화면 `Docs/이야기건물_화면.jpg`). 충돌 상자, 길, 출발점, 적이 나오는 자리는 그대로다. 늘어난 충돌은 F-2에 세운 지게차(2번 세 대, 8번 두 대)뿐이다.

| 장면 (`Unity/Assets/Game/Scenes/Field`) | 미션 | 코드 (`Tools/MapBuilder/src`) |
| --- | --- | --- |
| `Camp_M01`, `Camp_M10`, `Camp_Base` | 1 아침, 10 비 오는 새벽, 야전 트럭 거점 | `camp_fields.hpp` |
| `Factory_M02`, `Factory_M08` | 2 흐린 낮, 8 밤 | `factory*.hpp` |
| `Ridge_M03`, `Ridge_M04`, `Ridge_M11` | 3 해질녘, 4 비 오는 밤, 11 눈 | `ridge*.hpp` |
| `City_M06`, `City_M07`, `City_End` | 6 폐허, 7 온전한 밤, 결말 | `city*.hpp` |
| `Plant_M09`, `Plant_M12` | 9 새벽, 12 눈 내리는 밤 | `plant*.hpp` |

- `Camp_M01`, `Factory_M02`, `Ridge_M03`, `Ridge_M04`, `City_M06`, `City_M07`, `Factory_M08`, `Plant_M09`, `Camp_M10`, `Ridge_M11`, `Plant_M12`, `City_End` 말고는 맵만 있고 임무 진행이 없다. 그런 장면은 빌드 목록에 꺼진 상태로 들어 있고 실행 파일에는 담기지 않는다. `MissionSpec.All`에 미션을 넣으면 다시 만들 때 그 장면이 켜진다.
- 출발점, 목표, 적이 나오는 자리, 호위 경로는 장면의 `MapMarkers`에 이름으로 들어 있다.
- 차례로 켜지는 등은 `LampRow`가 맡는다. `Run("street", true, 0.15f)`처럼 부른다. 묶음 이름은 street(7번), alley(결말), power(8번), grid(12번), beacon·tunnel·base·road(R-4)다.
- 움직이는 물건은 `Map/Movers` 아래에 충돌과 함께 묶여 있다. shutter와 gate(10번), sign·bus(7번), bus·bus2(6번), lever(6번·7번·결말), truck1~4(2번, 4번)다. gate(12번)는 열린 모양이고 충돌이 고정이다.
- 비와 눈, 젖은 바닥, 쌓인 눈은 `MapWeather`가 맡는다. 지붕 밑에는 내리거나 쌓이지 않는다.
- 카야의 옛 보행기(6번)는 `kaya` 자리에 세웠다.

### 표면과 부품

맵은 그림을 입힌 상자 대신, 재질 28가지(칠한 쇠, 녹, 콘크리트, 아스팔트, 벽돌, 바위, 모래, 눈 등)를 배열 두 장으로 묶어 함께 쓴다. 칠이 벗겨진 모서리, 흘러내린 녹, 바닥 얼룩, 젖은 자리, 쌓인 눈은 셰이더가 그린다.

| 파일 | 하는 일 |
| --- | --- |
| `Tools/MapBuilder/src/surfaces.hpp`, `surfmain.cpp` | 재질 28가지를 그려 `Art/Generated/Surfaces`에 둔다 |
| `src/skins.hpp` | 예전 색 이름을 재질로 잇는다. 새 색은 `"Paint 56626D r.3"`처럼 재질 이름, 색, 녹의 양으로 바로 적는다 |
| `src/parts.hpp` | 볼트, 배관, 바퀴, 컨테이너, 늘어진 천 같은 실물 크기 부품 |
| `src/vehicles.hpp` | 이야기에 나오는 탈것: C-7 시내버스(실내 포함), 군용 화물차, 지게차 |
| `src/city_story.hpp` | C-7의 이야기 건물과 물건: 시계탑, 매점, 정류장, 가로등, 변전소(변압기, 모선, 차단기), 세탁소 앞, 시청 시계 |
| `src/landmarks.hpp` | 다른 맵의 이야기 건물에 덧붙이는 세부: 용광로 홀과 크레인, 중계탑과 통신실과 송출차, 발전소 제어동과 터빈 건물과 정문, CAMP 07 관제탑과 격납고 |
| `src/nature.hpp` | 깎인 바위, 모래와 눈 바닥, 나무, 풀, 모래주머니 |
| `src/camp_kit.hpp`, `hangar.hpp` | CAMP 07과 정비고의 모듈 |
| `Unity/Assets/Game/Shaders/Surface.shader`, `Surface.hlsl` | 맵과 정비고의 표면 셰이더 |
| `Editor/SurfaceArrays.cs` | 재질 그림을 텍스처 배열로 묶고 `SurfaceLayers.hlsl`을 쓴다 |

- 재질 그림이 없으면 `Tools/MapBuilder/build.sh surfaces`를 먼저 한 번 돌린다. 용량이 약 900MB지만 언제든 다시 만들 수 있다.
- 메시 이름 끝이 `_Neon`이면 빛나고, `_Glass`면 비치고, `_Cut`이면 잎과 철망처럼 구멍이 뚫린다.
- 금속과 젖은 바닥에 비치는 풍경은 장면을 만들 때 구워 `Generated/Mirrors`에 둔다. 게임 중에 다시 찍지 않으므로 편집기 화면과 게임이 같은 그림을 쓴다.
- C-7의 시계 네 곳(시계탑, 시청)은 정전된 시각인 18시 12분에 멈춰 있다. 시각은 `city_story.hpp`의 `dial`을 부르는 곳에서 바꾼다.
- `landmarks.hpp`의 세부에는 충돌이 없다. 원래 벽에서 1스터드(0.5m) 안에만 붙인다.
- 장면 하나는 삼각형 130만~350만 개다. 세부를 올린 뒤에도 가장 무거운 방향이 131fps다(「시험」의 표).

### 공기, 빛, 반사 (2026-12-27)

| 파일 | 하는 일 |
| --- | --- |
| `Resources/Data/air.json` | 장면마다의 낮은 안개 밀도와 높이, 빛줄기 세기, 젖은 바닥 반사 세기 |
| `Scripts/Fx/AirFeature.cs`, `Shaders/Air.shader` | 낮게 깔린 안개와 해 쪽 빛줄기. 그림자가 진 곳에는 빛이 들지 않는다 |
| `Scripts/Fx/WetMirror.cs`, `Shaders/WetMirror.hlsl` | 02, 04, 09, 10번과 CAMP 07의 젖은 바닥 반사. 뒤집은 카메라로 한 번 더 그리고 거칠기만큼 흐린다 |
| `Scripts/Fx/Bright.cs` | 모션 블러. 내 기체는 번지지 않는다. 설정의 「모션 블러」로 끈다 |
| `Editor/LookSetup.cs` | 위의 것을 렌더러에 연결하고, 차량의 칠한 면에 투명한 막(클리어코트)을 입힌다 |

- 01번과 06번은 해를 낮추고(27도에서 14도, 34도에서 18도) 그늘의 하늘빛을 올렸다. 값은 `camp_fields.hpp`와 `city.hpp`에 있다. 밤과 비가 오는 임무의 시간대는 그대로다.
- 그림자가 보이는 거리는 95m에서 150m로 늘렸다.
- `check.sh`가 남기는 그림에서는 HUD도 모션 블러에 번진다. 창 없이 찍을 때 HUD를 카메라에 붙이기 때문이다.
- **미검증:** 바꾼 뒤의 프레임을 재지 않았다. 아래 「시험」의 표는 바꾸기 전 값이다. 반사는 장면을 한 번 더 그리므로 젖은 맵에서 가장 많이 느려질 수 있다. 실제 게임 창에서 본 화면도 아직 확인하지 않았다.

맵만 다시 만들 때는 이렇게 한다. `-field` 뒤에 이름 앞부분을 적으면 그것만 만든다.

```bash
Tools/MapBuilder/build.sh fields
./unity.sh fields -quit -executeMethod Ceasefire.EditorTools.ContentBuilder.Fields -field City
./unity.sh snapf -executeMethod Ceasefire.EditorTools.Snapshot.Fields -field City
```

두 번째 줄은 장면을 만들고, 세 번째 줄은 게임을 실행하지 않고 `Captures/editor`에 화면을 남긴다. `build.sh`는 `fields` 대신 city, factory, ridge, plant, camp 가운데 하나만 줄 수도 있다. `export CF_VIEW="City_M07:shop,-196,8,0,-196,5,30"`처럼 맵 이름, 사진 이름, 서는 자리, 보는 자리(스터드)를 주면 그 자리만 찍는다. `export CF_MECH=1`을 먼저 치면 기체 둘을 세워 함께 찍는다. 모양 하나만 고쳤을 때는 장면을 다시 만들지 않고 `CF_MESH="Field/Plant.glb|Field_Plant|PLT_SnowField" ./unity.sh mesh -quit -executeMethod Ceasefire.EditorTools.ContentBuilder.OneMesh`로 그 모양만 바꿔 넣는다. 정비고와 CAMP 07(5번)만 다시 만들고 찍을 때는 `Tools/MapBuilder/build.sh mission05` 뒤에 `./unity.sh stage -executeMethod Ceasefire.EditorTools.Snapshot.Stage`를 쓴다.

## 기체

RX-02, B1, R-22, R-21은 Blender로 만든 모델(`Art/Generated/Mechs_Blender`)을 쓴다. 화면은 `Docs/기체_화면.jpg`, 자세는 `Docs/기체_자세.jpg`에 있다. 모양은 `Art/Source/Ceasefire_Mechs_v1/Mechs_Blender`에서 고치고, 결과 파일을 이 폴더로 복사한다. 원본 폴더에서 Git에 들어가는 것은 코드와 설명서뿐이다. Blender 파일, 텍스처, GLB(약 1.5GB)는 이 PC에만 있으므로 따로 백업한다.

이야기에 나오는 다른 기체 일곱은 같은 폴더의 `Mechs_Variants`에서 만든다. 화면은 `Docs/기체_화면2.jpg`에 있다.

| 모델 | 프리팹 | 나오는 곳 |
| --- | --- | --- |
| B1-S | `B1_S` | 세아의 2번기. 1~6, 8, 11번과 정비고 |
| B1-P | `B1_P` | 파수. 7, 8번 |
| B1-C | `Walker_Old` | 복구반의 보행기. 6, 7, 8번 |
| B1-I | `B1I` | 확인반. 10, 11번 |
| R-24 | `R24` | 오른 손목부터가 빔포다. 방열할 때 등의 판이 벌어진다 |
| R-23 | `R23` | 능선의 저격기. 3번 |
| R-9 | `R9` | 빌마의 추격기. 두 아래팔에 접는 칼이 있다. 3, 9, 11번 |

| 파일 | 하는 일 |
| --- | --- |
| `Editor/MechModels.cs` | GLB를 읽어 재질, 관절, 총구, 피격 상자를 붙이고 프리팹으로 저장한다 |
| `Scripts/Mech/MechPose.cs` | 걷기, 부스트, 조준, 베기, 무릎 꿇기 자세. 무릎 꿇는 깊이는 기체의 다리 길이에서 계산한다 |
| `Editor/MechShots.cs` | 게임을 켜지 않고 여덟 가지 자세의 사진과 치수를 `Captures/mechs`에 남긴다 |
| `Tests/EditMode/MechTests.cs` | 관절, 발 높이, 총구 방향, 칼끝 높이, 빔 날, 삼각형 수를 검사한다 |
| `Shaders/FxBlade.shader` | 빔 날을 감싸는 부드러운 빛 |
| `Tests/EditMode/CameraTests.cs` | 기지에서 플레이어가 갈 수 있는 자리마다 열두 방향으로 카메라를 놓고, 벽이 기체나 조준점을 가리는 비율을 잰다 |

- 기체마다 모양이 세 단계다. 가까이에서는 원본, 약 22m부터 `_LOD1`, 약 60m부터 `_LOD2`를 그린다. 원본을 고치면 `lod.py`로 두 단계도 다시 만든다.
- 카메라는 충돌 벽 말고도 `Sight` 층을 본다. 승강대, 정비소, 큰 문처럼 충돌 상자가 겉모양보다 작은 구조물의 겉모양이 들어 있고, 여기에 가리면 카메라가 다가간다. 새 구조물을 넣으면 `Editor/Scenes.cs`의 `Open`에 이름을 더한다. 전장 맵(`Scenes/Field`)에는 아직 넣지 않았다.
- 유니티의 자동 Mesh LOD는 쓰지 않는다. 각진 장갑면이 깨진다.
- 손에 드는 무기도 Blender로 만들었다(`Art/Generated/Weapons_Blender`). RX-02는 빔 라이플과 빔 세이버, B1은 저격총, R-21은 칼을 든다. 화면은 `Docs/무기_화면.jpg`에 있다. 손잡이와 총구 자리는 `Weapons_Blender/README_KO.md`에 적힌 값으로 정해져 있다.
- R-21은 칼을 앞 아래로 비스듬히 든다. 손목 각은 `MechPose.BladeWrist`다.
- R-21의 산탄은 오른 팔뚝의 쌍열포에서, R-22의 포탄은 오른 어깨 개틀링에서, 유도탄은 왼 어깨 위에서 나간다. 전투 수치는 그대로다.
- `Art/Generated/Mechs`의 C++ 기체는 게임에 쓰지 않는다. 옛 기체를 만들던 코드는 `Docs/이전_기체_코드`에 있다.

```bash
./unity.sh shots -executeMethod Ceasefire.EditorTools.MechShots.Run
```

## 고치려면

| 바꿀 것 | 고칠 파일 | 그다음 |
| --- | --- | --- |
| 좌석 아래 배선반 | 모양 `Tools/MapBuilder/src/wiring.hpp`, 움직임 `Scripts/Mission/WiringScene.cs` | `Tools/MapBuilder/build.sh mission05` → 다시 빌드 |
| 배경 모양·배치 | `Tools/MapBuilder/src/mission05.hpp`, `camp_kit.hpp`, `hangar.hpp` | `Tools/MapBuilder/build.sh mission05` → 다시 빌드 |
| 대사 | `Unity/Assets/Game/Resources/Data/mission05.json`, `mission06.json`, `mission07.json`, `mission08.json`, `mission09.json`부터 `mission13.json` | 다시 빌드 |
| 6번의 버스와 길막이 자리 | `Editor/Missions.cs` | `./unity.sh fields -quit -executeMethod Ceasefire.EditorTools.ContentBuilder.Fields -field City_M06` → 다시 빌드 |
| 7번의 운전석과 임무 물건 | `Editor/OctoberMission.cs` | `./unity.sh october -quit -executeMethod Ceasefire.EditorTools.ContentBuilder.October` → 다시 빌드. 화면은 `Ceasefire.EditorTools.Snapshot.October`(`-quit` 없이)가 `Captures/editor/m07_*.png`로 찍는다 |
| 8번의 파수와 행렬, 트럭 자리 | `Editor/PasuMission.cs` | `./unity.sh factory -quit -executeMethod Ceasefire.EditorTools.ContentBuilder.Factory` → 다시 빌드. 화면은 `Ceasefire.EditorTools.Snapshot.Pasu`(`-quit` 없이)가 `Captures/editor/m08_*.png`로 찍는다 |
| 9번의 R-9 겹판, 셔터, 트럭 자리 | `Editor/PlantMission.cs` | `./unity.sh field -quit -executeMethod Ceasefire.EditorTools.ContentBuilder.OneField -field Plant_M09` → 다시 빌드. 겹판은 `ContentBuilder.Mechs`. 화면은 `Ceasefire.EditorTools.Snapshot.Tower`(`-quit` 없이)가 `Captures/editor/m09_*.png`로 찍는다 |
| 장소 그림 | `Tools/StillBuilder/stills.py` | `blender -b -P stills.py -- 이름 Unity/Assets/Game/Resources/Stills` → 다시 빌드. 나올 폴더는 `D:/`부터 전체 경로로 적는다. 줄여 적으면 `C:/Unity`에 나온다. 움직이는 그림은 여러 장이 나온다(`lever` 34장, `dome` 40장, `windows` 3장) |
| 기체가 나오는 장소 그림 | `Editor/ActShots.cs` | 창 없이 `-executeMethod Ceasefire.EditorTools.Snapshot.ActCamp`(또는 `ActDepot`, `ActFront`, `ActEnd`). `Captures/editor`에 찍힌 것을 `Resources/Stills`로 옮긴다 |
| 4번의 덮개 | `Scripts/Mission/Tarp.cs` | 모양은 코드가 만든다. 재질 `Resources/Fx/Tarp.mat`은 창 없이 `-executeMethod Ceasefire.EditorTools.ContentBuilder.Cover`로 다시 만든다 |
| 두 손으로 받치기 | `Scripts/Mech/LaidGun.cs`, `MechMoves.cs`의 `Brace`, `SetDown` | 총을 길에 놓았다가 다시 집는다. 3번과 12번이 함께 쓴다 |
| 짧은 컷의 카메라 자리 | `Mission.cs`의 `Show`, `Clear` | 싸우던 곳에서 바로 일어나는 컷은 `Clear`가 벽에 가리지 않는 자리를 고른다 |
| 들려줄 말 앞에서 소리 낮추기 | `Scripts/Fx/Sound.cs`의 `Lull`, `Scripts/Mission/Radio.cs`의 `Heard` | 매 프레임 부르는 동안만 총소리와 음악이 낮다. 경보음과 무전은 그대로다 |
| 말 없는 연출 | `Scripts/Mission/StillActs.cs`(그림 위), `HangarStage.cs`(정비고), 각 미션의 `Act`(전장) | 대본 데이터의 `do`에 이름을 적는다. `hold`는 `wait`초 동안 가만히 보여 준다. `act`에 소리 이름을 적으면 함께 난다(`knock*3`은 세 번, `static_loop~`는 되풀이) |
| 가리는 구조물 솎아 내기 | `Shaders/Surface.hlsl`의 `See`, `Scripts/Mech/CameraRig.cs`의 `See` | 다시 빌드. 기체와 효과에는 걸리지 않는다 |
| 배우는 미션의 안내 무전 | `Scripts/Mission/Radio.cs`의 `Next`, `Say`의 `step` | 단계를 달고 온 안내는 그 단계가 지나면 틀지 않는다. 단계가 없는 대화와 습격 무전은 그대로 나온다 |
| 출격 전의 할 일과 일시 정지의 서류 | 미션 데이터의 `aims`(글)와 `paper`(장소 그림의 이름) | 다시 빌드. 10번과 12번에 있다 |
| 앞의 선택에 따라 달라지는 줄 | 대본 데이터의 `if`. 예: `"04.manner=silent"` | 다시 빌드 |
| 탈 기체 고르는 카드 | 대본 데이터의 `"pick": "ride"`인 줄과 그 선택지의 `role` | 다시 빌드 |
| 적·난이도 | `Resources/Data/enemies.json` | 다시 빌드 |
| 기체 모양 | `Art/Source/Ceasefire_Mechs_v1/Mechs_Blender`에서 고치고 `out/<기체>.glb`, `_LOD1.glb`, `_LOD2.glb`를 `Art/Generated/Mechs_Blender`에 복사한다 | 다시 빌드 |
| 무기 모양 | 같은 자리의 `Weapons_Blender`에서 고치고 `out/`의 GLB를 `Art/Generated/Weapons_Blender`에 복사한다 | 다시 빌드 |
| 어깨 발사관과 플레어 발사기 모양 | 같은 자리의 `Weapons_Shoulder`에서 고친다. 복사하는 곳은 무기와 같다 | 다시 빌드 |
| 기체의 무게감(가속, 제동, 회전, 점프, 대시, 반동) | `Resources/Data/weight.json` | 다시 빌드 |
| 무기 수치 | `Resources/Data/balance.json` | 다시 빌드 |
| 기관단총의 탄 수와 피해, 다연장 미사일과 플레어의 발수, 피해, 잡는 각도, 장전 | `Resources/Data/enemies.json`의 `Weapons` | 다시 빌드 |
| 기관단총 모양 | 같은 자리의 `Weapons_SMG`에서 고친다. 복사하는 곳은 무기와 같다 | 다시 빌드 |
| 효과음 | `Tools/SoundBuilder/src/main.cpp` | `Tools/SoundBuilder/build.sh` → 다시 빌드 |
| 음악 | `Tools/SoundBuilder/src/music.cpp` | `Tools/SoundBuilder/build.sh music [곡 이름]` → 다시 빌드 |
| 인물 그림 | `Art/Characters/이름_표정.png`(또는 webp)를 바꾼다. 표정은 calm, hard, soft, shock이고 없으면 calm이 나온다. 얼굴 자리는 `Resources/Data/portraits.json` | `python Tools/PortraitBuilder/cutout.py` → 다시 빌드 |

다시 빌드는 Git Bash에서 한다. Unity 편집기에서 이 프로젝트를 열어 두었으면 먼저 닫는다.

```bash
./unity.sh all -quit -executeMethod Ceasefire.EditorTools.ProjectSetup.All
```

게임이 켜져 있으면 실행 파일을 덮어쓸 수 없다. 그때는 `export CF_BUILD=Next`를 먼저 치면 `Build/Next`에 따로 만들고, `play.sh`도 그 파일로 시험한다.

편집기 메뉴의 「Ceasefire → 모두 다시 만들기」와 「Windows용으로 만들기」도 같은 일을 한다. 「모두 다시 만들기」는 장면을 새로 만들므로 장면을 손으로 고치면 사라진다.

## 시험

```bash
./unity.sh test -runTests -testPlatform EditMode -testResults "$(pwd -W)/Unity/Logs/test.xml"
Build/Windows/Ceasefire.exe -autoplay -shots C:/원하는/폴더
./check.sh m06 -mission 06 -speed 2 -skill 0.7
```

`check.sh`는 게임 창을 띄우지 않고 편집기 안에서 자동 시험을 돌린다. 기록과 화면은 `Captures/<이름>`에 남는다. `-mission 01~13`는 미션, `-from`은 다시 시작하는 곳(1번 wave1, 2번 wave2, 3번 relay·rival, 4번 boss, 6번 plaza·west, 8번 pasu, 9번 duel, 10번 inspect·gate, 11번 send·half, 12번 boss·half, 13번 lamps), `-ride B1|B2`는 8번에서 탈 기체, `-stand x,z`는 8번에서 일부러 다른 곳에 서 보는 것, `-seed`는 난수, `-skill 0~1`은 시험 조종사의 실력이다. `-film`은 카메라가 조작을 넘겨받은 동안과 말 없는 연출을 0.25초마다 찍고, `-story 01,02`는 싸움을 건너뛰고 그 미션들의 정비고 대화만 이어서 본다. `-alarms`는 기체 경보를 하나씩 일부러 울려 본다(5번은 B2, `-mission 08 -ride B1`은 B1). `-arms`는 다연장 미사일과 채프·플레어를 차례로 확인하고, `-noarms`는 시험 조종사가 둘을 쓰지 않게 한다. `-weapon smg`는 기관단총을 들고 나가는 것, 거기에 `-dry`를 더하면 다섯 발만 들고 나가 곧 버리는 것, `-smg`는 기관단총의 탄과 버리기를 차례로 확인하는 것, `-pick`은 출격 대화 뒤의 고르는 화면까지 지나가는 것이다(할 일과 서류가 있는 미션이면 일시 정지에서 한 번 열어 본다). `-chain`은 결과 화면의 「다음 미션」까지 눌러 이어서 한다. 기록에는 40ms를 넘긴 프레임이 나온 때와 가장 느린 1%의 경계도 남는다. 창이 없으므로 프레임과 키보드 조작은 이것으로 확인할 수 없다.

`CityTests`는 버스 두 대가 광장에서 서쪽 끝까지 벽에 닿지 않고 가는지, 길이 막혔을 때 비켜 가는지를 본다.

프레임은 `Tools/FrameTest`로 잰다. 첫 줄은 옆 폴더 `CFPerf`에 사본을 두고 측정용 실행 파일을 만들고, 둘째 줄은 게임을 한 번 켜서 전장 맵 13개와 CAMP 07을 잰다(약 5분). 정비고는 `hangar`로 잰다. 창은 다른 창들 뒤에 소리 없이 뜨고, 쓰던 창이 그대로 앞에 있다. 다른 게임이나 Unity가 끼어들면 그 맵의 값을 버리고 다시 잰다. `CFPerf`는 다 재고 나서 지워도 된다.

```bash
Tools/FrameTest/make.sh
Tools/FrameTest/run.sh "$PWD/Captures/perf/last" fields,camp
```

2026-12-26에 RTX 4060 Ti에서 2560×1440으로 잰 값(목표 60fps). 전장 맵은 기체 다섯 대를 세우고 차례로 켜지는 등을 모두 켠 채, 임무 자리에서 사방을 둘러보며 가장 무거운 방향을 찾아 쟀다. 임무 진행, 적의 움직임, 화면 표시는 없는 상태의 값이다. 창이 다른 창에 가려진 채 쟀다. 자료는 `Captures/perf/2026-12-26_hangar`(정비고)와 `Captures/perf/2026-12-26`(나머지)에 있다.

| 곳 | 평균 | 가장 느린 1% 경계 |
| --- | --- | --- |
| 정비고, 시점 6곳 | 226~295fps | 6.2ms |
| CAMP 07, 멈춘 시점 6곳 | 229~292fps | 5.1ms |
| CAMP 07, 실제 전투 약 40초 | 248fps | 4.9ms |
| 전장 맵 13개, 맵마다 가장 무거운 방향 | 131~233fps | 8.5ms |

6번과 11번 임무를 자동 플레이로 실제 속도에 맞춰 끝까지 돌렸을 때는 1920×1080 창에서 평균 131fps와 141fps였다. 40ms를 넘긴 프레임은 임무가 시작되는 순간(389ms, 132ms)을 빼면 6번의 49ms와 63ms 두 번뿐이다. 다른 Unity나 Blender가 함께 돌면 더 끊긴다. 나머지 임무의 끊김은 재지 않았다. 소리 없이 돌리려면 `-mute`를 붙인다.

`FieldTests`는 전장 맵을 하나씩 열어 출발점에서 모든 임무 자리까지 걸어갈 수 있는지, 화물차와 버스와 R-7이 지나갈 폭이 있는지, 서는 자리가 벽 속이 아닌지를 본다. 맵을 고치면 함께 돌린다.

자동 시험은 사람과 같은 입력만으로 대화, 전투, 결과 화면까지 진행하고 화면을 저장한 뒤 스스로 끝난다. 사용자 저장 파일은 건드리지 않는다. `-battle`은 전투부터, `-speed 3`은 3배속, `-difficulty 0~2`는 난이도다. `-idle`은 가만히 서서 지는 경우를, `-idle -guard`는 발전기만 부서지는 경우를 본다.

`-feel`은 걷기, 정지, 회전, 부스트, 대시, 점프, 사격, 베기를 차례로 하며 붙는 시간과 멈추는 거리를 재고 0.1초마다 화면을 남긴다. 무게감을 고친 뒤 비교할 때 쓴다.

`-keys`는 실제 키보드·마우스 신호로 조작 14가지를 확인한다. 게임 창이 맨 앞에 있으면 14가지를 모두 보고, 뒤에 있으면 메뉴와 마우스 잠금을 건너뛰고 12가지만 본다. 다른 시험과 함께 돌리지 않는다.

## 출시 전에 바꿔야 하는 것

- R-21의 이마 뿔, 두 눈, 방패 조합은 기존 유명 로봇 작품과 인상이 가깝다. 판매 전에 권리 검토나 디자인 변경이 필요하다.
- 인물 그림은 받은 그림을 임시로 넣은 것이다. 판매 전에 사용 조건을 확인하거나 새 그림으로 바꿔야 한다. 소리와 음악은 녹음이나 남의 음원 없이 코드로 만들었다. 권리 문제는 없지만 사람이 만든 소리보다 단순하다.
- 기체 경보의 음성(`vws_*.wav`)은 Windows의 영어 음성(Zira)으로 만든 임시 자료다. 판매할 게임에 넣어도 되는지 확인하지 않았다. 녹음하거나 사용 조건이 분명한 음성으로 바꾼다. 같은 파일 이름으로 바꿔 넣으면 된다.
- 글꼴은 재배포할 수 있는 Noto Sans KR(SIL OFL)을 넣었다. 라이선스 글은 글꼴과 같은 폴더에 있다. 배포할 때 함께 넣는다.
- 기관단총 SG-40도 Blender로 새로 만들었다(`Art/Source/Ceasefire_Mechs_v1/Weapons_SMG`).
- 어깨의 다연장 발사관과 채프·플레어 발사기는 Blender로 새로 만들었다(`Art/Source/Ceasefire_Mechs_v1/Weapons_Shoulder`). 뺀 바주카의 원본은 `Weapons_Bazooka`에 남아 있다.
