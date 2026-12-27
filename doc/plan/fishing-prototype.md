# 낚시 프로토타입 (Godot 4.8, C#)

## 배경
- Unity로 만들던 fishProtoType을 Godot 4.8과 C#으로 다시 만든다.
- 예전 프로젝트에는 캐릭터 애니메이션과 씬 뼈대가 있었고, 낚시 규칙 코드는 없었다.

## 결정
- 엔진: Godot 4.8 .NET. C#은 웹 내보내기가 안 되므로 itch.io에는 Windows 다운로드판으로 올린다.
- 바다: GodotOceanWaves(KrautDev 포크)의 FFT 방식. GDScript 제어 코드는 C#으로 옮기고, 수면 높이는 4.4부터 생긴 비동기 읽기로 받는다.
- 낚싯대와 줄: 점과 거리 제약으로 계산하는 자체 물리(PBD, Verlet).
- 게임 규칙은 Godot과 분리해 `scripts/Game`에 둔다.
- 예전 프로젝트의 에셋은 옮기지 않았다. 공개 배포 권리를 확인한 뒤 결정한다.

## 예전 애니메이션과 상태 대응
| 상태 | 예전 애니메이션 |
|---|---|
| Idle, Waiting | ani01_1_idle1_m, ani01_1_idle2_m |
| Casting | ani01_5_nomalcasting_m |
| Bite | ani01_11_hookupidle_m |
| Reeling 시작 | ani01_13_hookup_m |
| Reeling | ani01_55_leftreeling_m, ani01_56_rightreeling_m |
| Landed | ani01_40_landing_m |
| Escaped | ani01_42_groggy_m |

## 변경점
- 0.1.0: FFT 바다, 파도를 타는 뗏목, 휘는 낚싯대와 줄, 던지기·입질·릴링·결과, 물고기 3종

## 남은 일
- 물고기 모델과 낚은 뒤 연출
- 도감과 저장
- 소리
- 실제 그래픽카드에서 성능 측정
