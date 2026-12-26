# RX-02 제작 방식 비교 (C++ / Blender)

주인공 기체 RX-02 한 대를 두 방식으로 만들었다. 나머지 기체를 어느 방식으로 만들지 고르기 위한 시험이다.
기준 그림은 아스트라의 최종 설정화 `RX-02.png`(2026-12-25)이다.

| | C++ | Blender |
| --- | --- | --- |
| 결과 | `cpp/out/RX02_CPP.glb` | `blender/out/RX02_BLENDER.glb`, `RX02_BLENDER.blend` |
| 삼각형 (목표 210,000) | 178,852 | 294,405 |
| 텍스처 | 4096 색, ORM, 노멀 | 같음 |
| 만드는 시간 | 46초 | 54초 |

- 두 버전은 같은 치수표 `cpp/out/RX02_design.json`을 쓴다. 치수를 고치려면 `cpp/src/model_upper.hpp`, `model_lower.hpp`를 고치고 C++ 쪽을 먼저 다시 만든다.
- 관절 27개는 이름과 위치가 같다. 팔꿈치, 손목, 고관절, 무릎, 발목 위치는 설정화에 맞췄으므로 `B2_R04` 소켓 표와 다르다. 섞어 쓰지 않는다.

## 다시 만들기

이 폴더에서 Git Bash로 실행한다. 출력 파일을 덮어쓴다.

```bash
(cd cpp && bash build.sh 4096)            # 빠른 확인은 bash build.sh 2048 quick
B="C:/Program Files/Blender Foundation/Blender 5.3/blender.exe"; W="$(pwd -W)"
"$B" -b -P blender/RX02_build.py -- "$W/cpp/out/RX02_design.json" "$W/blender/out/RX02_model.blend"
"$B" -b "$W/blender/out/RX02_model.blend" -P blender/RX02_paint.py -- "$W/cpp/out/RX02_design.json" "$W/blender/out" 4096 24
python render/check.py cpp/out/RX02_CPP.glb blender/out/RX02_BLENDER.glb
```

`render/render.py`는 같은 조명과 카메라로 찍고, `render/compare.py`는 `비교/`의 비교판을 만든다. `viewer/`는 웹에서 돌려 보는 화면이다.

## 확인한 것과 하지 않은 것

- 확인: 관절 이름과 위치, 크기(높이 9.96 스터드), UV, 노멀, 걷는 자세에서 관절이 움직이는 모습.
- 미검증: Unity에 넣어 보지 않았다. 게임 안의 크기, 동작, 프레임은 모른다.
- 설정화와 다른 점: 종아리 배기구는 뒤에서만 크게 보이고, 옆 종아리 장갑은 더 잘게 나뉘어 있다. 손가락 뼈대는 손목 부품에 고정되어 있어 따로 움직이지 않는다.
