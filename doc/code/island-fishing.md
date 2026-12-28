# 섬 모래사장 낚시 코드 변경

배경과 결정은 [계획 문서](../plan/island-fishing.md)에 있다. 이 문서를 먼저 적용하고 [물 효과](water-effects.md)를 적용한다.

## 목차

```text
fishing.tscn                              [10]~[18]
├─ Island, Backdrop (이미 넣은 씬)        [10][14]
├─ 모래 재질, Sun                         [11][12]
├─ Stand/Camera, Stand/Grip               [14]~[18]
└─ FishingScene
   ├─ _Ready                              [6]  (필드 [4][5])
   │  └─ TerrainMesh.Create
   │     └─ HeightAt                      [3]
   │        └─ Shelves                    [1][2]
   └─ _Process                            [7]
      └─ RaftMotion.PoseAt 호출 제거      [8]
GameChecks                                [9]
README                                    [19]
```

## 1. `scripts/Ocean/TerrainMesh.cs:9` — 상수와 형식

언덕 자료형을 지우고, 섬 메시 아래를 받칠 단의 높이, 경사 폭, 자료형을 추가한다.

**Before**

```csharp
    private const float SeabedHeight = -6f;

    private readonly record struct Mound(float X, float Z, float Height, float Radius);
```

**After**

```csharp
    private const float SeabedHeight = -5f;

    private const float ShelfHeight = -0.8f;
    private const float ShelfSlope = 24f;

    private readonly record struct Shelf(float X, float Z, float Radius);
```

## 2. `scripts/Ocean/TerrainMesh.cs:13` — Mounds → Shelves

섬과 어울리지 않는 앞바다 언덕을 없애고, 두 섬의 위치에 단을 둔다.

**Before**

```csharp
    private static readonly Mound[] Mounds =
    [
        new(7f, -26f, 9.5f, 9f),
        new(-9f, -19f, 6.4f, 5f),
        new(-24f, -42f, 11f, 12f),
        new(-1.5f, -9f, 4.2f, 5f),
    ];
```

**After**

```csharp
    // 섬 메시의 바닥을 받치는 얕은 단
    private static readonly Shelf[] Shelves =
    [
        new(1f, 9.4f, 12f),
        new(-18.2f, 3.9f, 5.5f),
    ];
```

## 3. `scripts/Ocean/TerrainMesh.cs:54` — HeightAt

언덕 대신 단 높이까지 바닥을 올려 섬 메시가 떠 보이지 않게 한다.

**Before**

```csharp
        foreach (Mound m in Mounds)
        {
            float dx = x - m.X;
            float dz = z - m.Z;
            height += m.Height * Mathf.Exp(-(dx * dx + dz * dz) / (m.Radius * m.Radius));
        }
```

**After**

```csharp
        foreach (Shelf s in Shelves)
        {
            float distance = new Vector2(x - s.X, z - s.Z).Length();
            float cover = 1f - Mathf.SmoothStep(s.Radius, s.Radius + ShelfSlope, distance);
            height = Mathf.Lerp(height, ShelfHeight, cover);
        }
```

## 4. `scripts/Fishing/FishingScene.cs:10` — 상수

땅 위에서는 필요 없는 뗏목 높이를 지운다.

**Before**

```csharp
    private const float Freeboard = 0.2f;
    private const float CastArc = 3f;
```

**After**

```csharp
    private const float CastArc = 3f;
```

## 5. `scripts/Fishing/FishingScene.cs:18` — 필드

뗏목 노드 참조를 지운다.

**Before**

```csharp
    private Node3D _raft = null!;
    private FishingRod _rod = null!;
```

**After**

```csharp
    private FishingRod _rod = null!;
```

## 6. `scripts/Fishing/FishingScene.cs:29` — _Ready

손잡이를 Stand 아래에서 찾는다.

**Before**

```csharp
        _raft = GetNode<Node3D>("Raft");
        _rod = new FishingRod(GetNode<Node3D>("Raft/Grip"), GetNode<MeshInstance3D>("Blank"));
```

**After**

```csharp
        _rod = new FishingRod(GetNode<Node3D>("Stand/Grip"), GetNode<MeshInstance3D>("Blank"));
```

## 7. `scripts/Fishing/FishingScene.cs:44` — _Process

모래사장은 움직이지 않으므로 파도에 맞춘 자세 갱신을 지운다.

**Before**

```csharp
        RaftPose pose = RaftMotion.PoseAt(_ocean.Sea);
        float follow = 1f - Mathf.Exp(-6f * (float)delta);
        _raft.Position = _raft.Position.Lerp(new Vector3(0f, pose.Height + Freeboard, 0f), follow);
        _raft.Rotation = _raft.Rotation.Lerp(new Vector3(pose.Pitch, 0f, pose.Roll), follow);

        MoveBobber();
```

**After**

```csharp
        MoveBobber();
```

## 8. `scripts/Game/RaftMotion.cs:1` — 파일 삭제

쓰는 곳이 없어지므로 `RaftMotion.cs.uid`와 함께 삭제한다.

**Before**

```csharp
using System;
using System.Numerics;

namespace FishingGame.Game;

public readonly record struct RaftPose(float Height, float Pitch, float Roll);

public static class RaftMotion
{
    public const float Size = 3f;

    public static RaftPose PoseAt(ISea sea)
    {
        const float half = Size / 2f;
        float front = sea.HeightAt(new Vector2(0f, -half));
        float back = sea.HeightAt(new Vector2(0f, half));
        float left = sea.HeightAt(new Vector2(-half, 0f));
        float right = sea.HeightAt(new Vector2(half, 0f));

        return new RaftPose(
            (front + back + left + right) / 4f,
            MathF.Atan2(front - back, Size),
            MathF.Atan2(right - left, Size));
    }
}
```

**After** — 파일 삭제

## 9. `tests/GameChecks/Program.cs:14` — 뗏목 검사 삭제

삭제한 RaftMotion의 검사 2개를 지운다.

**Before**

```csharp
RaftPose level = RaftMotion.PoseAt(new SlopedSea(0f));
Check("잔잔한 바다에서 뗏목은 수평", level == new RaftPose(0f, 0f, 0f));
RaftPose tilted = RaftMotion.PoseAt(new SlopedSea(0.1f));
Check("오른쪽이 높으면 뗏목이 그만큼 기운다", MathF.Abs(tilted.Roll - MathF.Atan(0.1f)) < 1e-5f && tilted.Pitch == 0f);

const int mapSize = 64;
```

**After**

```csharp
const int mapSize = 64;
```

## 10. `scenes/fishing.tscn:7` — 섬 씬 참조

섬과 배경 씬을 외부 자원으로 등록한다.

**Before**

```ini
[ext_resource type="Shader" path="res://shaders/terrain.gdshader" id="terrain"]
```

**After**

```ini
[ext_resource type="Shader" path="res://shaders/terrain.gdshader" id="terrain"]
[ext_resource type="PackedScene" path="res://scenes/island.tscn" id="island"]
[ext_resource type="PackedScene" path="res://scenes/backdrop.tscn" id="backdrop"]
```

## 11. `scenes/fishing.tscn:66` — 모래 재질

물속 모래를 밝은 색으로 바꾸고 코스틱을 약하게 한다.

**Before**

```ini
shader = ExtResource("terrain")
```

**After**

```ini
shader = ExtResource("terrain")
shader_parameter/sand_color = Color(0.84, 0.73, 0.53, 1)
shader_parameter/caustics_strength = 0.5
```

## 12. `scenes/fishing.tscn:138` — Sun

햇빛이 앞쪽 수면에 비치도록 방향을 바꾼다.

**Before**

```ini
rotation_degrees = Vector3(-35, 155, 0)
```

**After**

```ini
rotation_degrees = Vector3(-24, 170, 0)
```

## 13. `scenes/fishing.tscn:90` — 널빤지 자원 삭제

뗏목 널빤지의 재질과 메시를 지운다.

**Before**

```ini
[sub_resource type="StandardMaterial3D" id="wood"]
albedo_color = Color(0.5, 0.34, 0.2, 1)
roughness = 0.85

[sub_resource type="BoxMesh" id="plank"]
material = SubResource("wood")
size = Vector3(0.47, 0.3, 3)

[sub_resource type="StandardMaterial3D" id="rod_material"]
```

**After**

```ini
[sub_resource type="StandardMaterial3D" id="rod_material"]
```

## 14. `scenes/fishing.tscn:155` — Raft → Island, Backdrop, Stand

뗏목을 섬과 배경, 모래사장 위의 선 자리로 바꾼다.

**Before**

```ini
[node name="Raft" type="Node3D" parent="."]

[node name="Plank1" type="MeshInstance3D" parent="Raft"]
position = Vector3(-1.25, 0, 0)
mesh = SubResource("plank")

[node name="Plank2" type="MeshInstance3D" parent="Raft"]
position = Vector3(-0.75, 0, 0)
mesh = SubResource("plank")

[node name="Plank3" type="MeshInstance3D" parent="Raft"]
position = Vector3(-0.25, 0, 0)
mesh = SubResource("plank")

[node name="Plank4" type="MeshInstance3D" parent="Raft"]
position = Vector3(0.25, 0, 0)
mesh = SubResource("plank")

[node name="Plank5" type="MeshInstance3D" parent="Raft"]
position = Vector3(0.75, 0, 0)
mesh = SubResource("plank")

[node name="Plank6" type="MeshInstance3D" parent="Raft"]
position = Vector3(1.25, 0, 0)
mesh = SubResource("plank")
```

**After**

```ini
[node name="Island" parent="." instance=ExtResource("island")]

[node name="Backdrop" parent="." instance=ExtResource("backdrop")]

[node name="Stand" type="Node3D" parent="."]
position = Vector3(0, 1.15, 1.9)
```

## 15. `scenes/fishing.tscn:181` — Camera

카메라의 부모를 Stand로 바꾼다.

**Before**

```ini
[node name="Camera" type="Camera3D" parent="Raft"]
```

**After**

```ini
[node name="Camera" type="Camera3D" parent="Stand"]
```

## 16. `scenes/fishing.tscn:188` — Grip

손잡이 기준점의 부모를 Stand로 바꾼다.

**Before**

```ini
[node name="Grip" type="Node3D" parent="Raft"]
```

**After**

```ini
[node name="Grip" type="Node3D" parent="Stand"]
```

## 17. `scenes/fishing.tscn:191` — Handle

손잡이의 부모 경로를 바꾼다.

**Before**

```ini
[node name="Handle" type="MeshInstance3D" parent="Raft/Grip"]
```

**After**

```ini
[node name="Handle" type="MeshInstance3D" parent="Stand/Grip"]
```

## 18. `scenes/fishing.tscn:194` — Reel

릴의 부모 경로를 바꾼다.

**Before**

```ini
[node name="Reel" type="MeshInstance3D" parent="Raft/Grip"]
```

**After**

```ini
[node name="Reel" type="MeshInstance3D" parent="Stand/Grip"]
```

## 19. `README.md:3` — 소개 문장

낚시 장소를 모래사장으로 고친다.

**Before**

```markdown
뗏목 위에서 하는 1인칭 낚시 게임 프로토타입. FFT 바다, 휘는 낚싯대, 던지기부터 낚기까지의 흐름이 들어 있다.
```

**After**

```markdown
섬 모래사장에서 하는 1인칭 낚시 게임 프로토타입. FFT 바다, 휘는 낚싯대, 던지기부터 낚기까지의 흐름이 들어 있다.
```
