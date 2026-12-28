# Fishing Game (Godot 4.8, C#)

섬 모래사장에서 하는 1인칭 낚시 게임 프로토타입. FFT 바다, 휘는 낚싯대, 던지기부터 낚기까지의 흐름이 들어 있다.

## 준비

1. [Godot Engine 4.8 - .NET](https://godotengine.org/download/) (일반 버전은 C#을 지원하지 않는다)
2. [.NET 10 SDK](https://dotnet.microsoft.com/download)
3. Godot에서 `project.godot`을 가져오고 F5

바다는 GPU 컴퓨트 셰이더를 쓰므로 Forward+ 렌더러(Vulkan 또는 D3D12)가 필요하다. 웹으로는 내보낼 수 없다.

## 조작

마우스 왼쪽 또는 스페이스 하나로 한다.

1. 누르고 있다가 놓으면 던진다. 오래 누를수록 멀리 간다.
2. "입질!"이 뜨면 1초 안에 누른다.
3. 누르면 감고, 놓으면 풀린다. 장력이 가득 차면 줄이 끊어지고, 오래 놓으면 바늘이 빠진다.

## 구조

```
scenes/fishing.tscn   메인 씬
scripts/Game/         게임 규칙과 물리 (Godot을 참조하지 않는다)
scripts/Fishing/      낚시 화면
scripts/Ocean/        바다 계산과 표시
shaders/              지형 셰이더
third_party/          GodotOceanWaves 셰이더 (MIT)
tests/GameChecks/     규칙 검사: dotnet run --project tests/GameChecks
doc/plan/             배경, 결정, 변경점
```

## 조절

| 바꿀 것 | 위치 |
|---|---|
| 파도 높이 | `Ocean` 노드의 Cascades → Displacement Scale (폭풍은 1.0, 0.75) |
| 거품 | Cascades → Whitecap, Foam Amount |
| 물 색, 맑기 | `Ocean` 노드의 재질 → Water Color, Depth Color Consumption |
| 던지는 거리, 입질 시간, 장력 | `scripts/Game/FishingSession.cs`의 `FishingTuning` |
| 물고기 | `FishingSession.Species` |
| 낚싯대 휨 | `scripts/Game/RodSimulation.cs`의 Stiffness |

느린 그래픽카드에서는 `Ocean` 노드의 Map Size를 128로 낮춘다.
