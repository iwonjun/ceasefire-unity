# 장비 데이터

`components.csv` 한 줄은 도형 하나입니다. `Weapons`는 B2 R04용 20종, `Armor`는 같은 기체의 외장 9종, `Weapons_B1`은 공용 장비 표의 기존 무기 19종입니다. 같은 그룹과 이름의 행은 한 파일로 합쳐집니다. 게임의 EquipmentR04 및 EquipmentData 표를 바탕으로 만들었습니다.

- 좌표와 크기는 로컬 스터드 단위입니다. +Y가 위, 발사 방향은 −Z입니다. 회전은 도 단위이며 CFrame.Angles와 같은 Rx × Ry × Rz입니다.
- B는 직육면체, T는 윗면을 좁힌 장갑판, S는 앞면을 좁힌 장갑판입니다. CX, CY, CZ는 각 축 방향의 원통입니다.
- `palette.csv`의 색은 sRGB 6자리입니다. neon 값이 1이면 별도 _Neon 메시에 넣습니다. B1_ 색 키는 기존 공용 장비에서만 씁니다.
- `Mounts.json`은 외장이 붙는 B2 부품 이름, `Loadouts.json`은 기존 RX1~4 조합과 그 당시의 삼각형 수입니다. 외장 원점은 해당 부모 메시의 중심입니다.
- `Attachments.csv`는 MechRig, Equipment, Config, Boss의 발사 위치를 정리한 참조표입니다. RifleLocal은 소총 자체의 로컬 좌표, Barrel은 총열 방향에 맞춘 프레임, ShoulderTopL/R은 좌우 어깨의 윗면 중심 기준입니다. 별도 발사점이 정의되지 않은 장비에는 추정값을 추가하지 않았습니다.
- C++에서 기하 생성에 쓰는 파일은 components와 palette입니다. 나머지 표는 장착 참고 자료로, 편집해도 게임의 발사 판정이나 장착 코드는 자동 변경되지 않습니다.
