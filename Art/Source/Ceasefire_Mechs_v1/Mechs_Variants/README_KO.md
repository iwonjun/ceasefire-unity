# 이야기 기체 7종 (Blender)

Unity 게임 「정전」에 나오는 개수형 기체다(2026-12-26). `../Mechs_Blender`의 기본 기체 4종을 읽어 와 부품을 떼고 새 부품을 붙인다. 기본 기체의 파일은 바꾸지 않는다. 관절 이름과 자리도 그대로여서 게임의 자세를 그대로 쓴다.

| 기체 | 바탕 | 모양을 정하는 파일 | 삼각형 |
| --- | --- | --- | --- |
| B1-S | B1 | `weapon_B1S.py` | 178,312 |
| B1-P | B1 | `weapon_B1P.py` | 188,605 |
| B1-C | B1 | `weapon_B1C.py` | 112,796 |
| B1-I | B1 | `weapon_B1I.py` | 121,440 |
| R-24 | RX-02 | `weapon_R24.py` | 171,541 |
| R-23 | R-21 | `weapon_R23.py` | 135,413 |
| R-9 | R-21 | `weapon_R9.py` | 114,450 |

```bash
# 한 기를 최종 화질로 만들고 확인 그림을 남긴다
bash make.sh R-9 4096 24 out 확인 hero,heroback,front,left 700 4
# 멀리서 쓰는 가벼운 모양 두 단계
"C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P ../Mechs_Blender/lod.py -- R-9 out out
```

만든 뒤 `out`의 `<기체>.glb`, `_LOD1.glb`, `_LOD2.glb`를 게임의 `Art/Generated/Mechs_Blender`로 복사하고 `ContentBuilder.Mechs`를 돌린다. B1-P의 머리판 자리를 바꾸면 게임의 `OctoberMission.cs`(`Pasu`)도 같이 고친다.

이 폴더는 용량 때문에 Git에 넣지 않는다. 따로 백업한다.
