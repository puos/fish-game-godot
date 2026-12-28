# 물 효과 코드 변경

배경과 결정은 [계획 문서](../plan/water-effects.md)에 있다. [섬 모래사장 낚시](island-fishing.md)를 적용한 상태가 기준이다.

## 목차

```text
fishing.tscn                              [28]~[35]
├─ FishingScene
│  ├─ OnStateChanged ─ AddRipple          [26]
│  └─ _Process                            [27]
│     ├─ MoveBobber                       [24]
│     └─ UpdateRipples                    [25] (필드 [2][3][4])
│        ├─ RippleField                   [5]  (검사 [6])
│        └─ OceanSurface.SetRipples       [22] (필드 [1])
│           └─ water.gdshader ripples     [7][9][11][12][13][14]
└─ PlanarReflection                       [23]
   ├─ OceanSurface.SetReflection          [22]
   │  └─ water.gdshader RADIANCE          [8][19]
   └─ terrain.gdshader 수면 아래 버리기   [20][21]
water.gdshader 굴절                       [8][10][13][15][16][17][18]
파도, 물 색, 반짝임, 투명도               [28]~[33]
third_party README                        [36]
```

## 1. `scripts/Ocean/OceanSurface.cs:15` — 필드

셰이더로 넘길 물결 배열을 추가한다.

**Before**

```csharp
    private Texture2DArrayRD _normals = null!;
```

**After**

```csharp
    private Texture2DArrayRD _normals = null!;
    private readonly Vector4[] _ripples = new Vector4[RippleField.Capacity];
```

## 2. `scripts/Fishing/FishingScene.cs:10` — 상수

물결을 만드는 간격(이동 거리, 입질 시간)을 추가한다.

**Before**

```csharp
    private const float CastArc = 3f;
```

**After**

```csharp
    private const float CastArc = 3f;
    private const float WakeSpacing = 0.3f;
    private const float BiteRippleSeconds = 0.25f;
```

## 3. `scripts/Fishing/FishingScene.cs:14` — 물결 필드

물결 목록을 추가한다.

**Before**

```csharp
    private readonly LineSimulation _line = new();
```

**After**

```csharp
    private readonly LineSimulation _line = new();
    private readonly RippleField _ripples = new();
```

## 4. `scripts/Fishing/FishingScene.cs:22` — 마지막 물결

마지막 물결의 위치와 지난 시간을 기억한다.

**Before**

```csharp
    private Vector3 _castFrom;
```

**After**

```csharp
    private Vector3 _castFrom;
    private System.Numerics.Vector2 _lastRipple;
    private float _rippleTime;
```

## 5. `scripts/Game/RippleField.cs:1` — 새 파일

최근 물결 24개를 고리 버퍼로 관리한다.

**Before** — 없음 (새 파일)

**After**

```csharp
using System;
using System.Numerics;

namespace FishingGame.Game;

// 최근 물결만 고리 버퍼로 들고 있다. 값은 (x, z, 나이, 세기)
public sealed class RippleField
{
    public const int Capacity = 24;
    public const float Lifetime = 3.5f;

    private readonly Vector4[] _ripples = new Vector4[Capacity];
    private int _next;

    public ReadOnlySpan<Vector4> Ripples => _ripples;

    public void Add(Vector2 position, float strength)
    {
        _ripples[_next] = new Vector4(position, 0f, strength);
        _next = (_next + 1) % Capacity;
    }

    public void Update(float delta)
    {
        for (int i = 0; i < Capacity; i++)
        {
            if (_ripples[i].W <= 0f) continue;
            _ripples[i].Z += delta;
            if (_ripples[i].Z >= Lifetime) _ripples[i] = default;
        }
    }
}
```

## 6. `tests/GameChecks/Program.cs:14` — 물결 검사

물결의 수명과 버퍼 교체를 검사한다.

**Before**

```csharp
const int mapSize = 64;
```

**After**

```csharp
var ripples = new RippleField();
ripples.Add(new Vector2(1f, 2f), 1f);
ripples.Update(RippleField.Lifetime * 0.5f);
bool alive = ripples.Ripples[0] == new Vector4(1f, 2f, RippleField.Lifetime * 0.5f, 1f);
ripples.Update(RippleField.Lifetime * 0.5f);
Check("물결은 수명이 다하면 사라진다", alive && ripples.Ripples[0] == Vector4.Zero);
ripples = new RippleField();
for (int i = 0; i <= RippleField.Capacity; i++) ripples.Add(new Vector2(i, 0f), 1f);
Check("물결이 가득 차면 가장 오래된 것부터 바뀐다", ripples.Ripples[0].X == RippleField.Capacity && ripples.Ripples[1].X == 1f);

const int mapSize = 64;
```

## 7. `third_party/godot_ocean_waves/water.gdshader:9` — 상수

물결 개수와 수명을 `RippleField`와 같은 값으로 정의한다.

**Before**

```glsl
#define REFLECTANCE  0.02 // Reflectance from air to water (eta=1.33).
```

**After**

```glsl
#define MAX_RIPPLES 24
#define RIPPLE_LIFETIME 3.5
#define REFLECTANCE  0.02 // Reflectance from air to water (eta=1.33).
```

## 8. `third_party/godot_ocean_waves/water.gdshader:17` — 재질 변수

굴절과 반사 변수를 추가한다.

**Before**

```glsl
uniform float normal_strength : hint_range(0.0, 1.0) = 1.0; // Global normal strength
```

**After**

```glsl
uniform float refraction_strength : hint_range(0.0, 1.0) = 0.25;
uniform float reflection_strength : hint_range(0.0, 1.0) = 0.0;
uniform float reflection_distortion : hint_range(0.0, 0.5) = 0.08;
uniform sampler2D reflection_texture : hint_default_black, filter_linear, repeat_disable;
uniform float normal_strength : hint_range(0.0, 1.0) = 1.0; // Global normal strength
```

## 9. `third_party/godot_ocean_waves/water.gdshader:18` — 물결 배열

C#에서 받을 물결 배열을 추가한다.

**Before**

```glsl
uniform sampler2D foam_noise_tex : repeat_enable, filter_linear_mipmap;
```

**After**

```glsl
uniform vec4 ripples[MAX_RIPPLES]; // (x, z, age, strength)
uniform sampler2D foam_noise_tex : repeat_enable, filter_linear_mipmap;
```

## 10. `third_party/godot_ocean_waves/water.gdshader:20` — 깊이 텍스처

물체 가장자리에 점선이 생기지 않도록 깊이를 섞지 않고 읽는다.

**Before**

```glsl
uniform sampler2D depth_texture : hint_depth_texture, filter_linear_mipmap;
```

**After**

```glsl
uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;
```

## 11. `third_party/godot_ocean_waves/water.gdshader:30` — varying

변위가 끝난 수면 위치를 프래그먼트로 넘긴다.

**Before**

```glsl
varying float wave_height;
```

**After**

```glsl
varying float wave_height;
varying vec2 surface_xz;
```

## 12. `third_party/godot_ocean_waves/water.gdshader:54` — vertex

수면 위치를 기록한다.

**Before**

```glsl
		wave_height = 0.0;
	}
```

**After**

```glsl
		wave_height = 0.0;
	}
	surface_xz = VERTEX.xz;
```

## 13. `third_party/godot_ocean_waves/water.gdshader:89` — ripple_gradient, view_position, is_in_front

물결 기울기, 깊이의 위치 변환, 수면 앞 물체 판정을 함수로 추가한다.

**Before**

```glsl
void fragment() {
```

**After**

```glsl
/** Expanding rings left by the bobber. xy: slope, z: foam. */
vec3 ripple_gradient(vec2 position) {
	vec3 total = vec3(0.0);
	for (int i = 0; i < MAX_RIPPLES; ++i) {
		vec4 ripple = ripples[i];
		if (ripple.w <= 0.0) continue;
		vec2 away = position - ripple.xy;
		float dist = max(length(away), 1e-3);
		float front = ripple.z * 0.8;
		float offset = dist - front;
		float width = 0.18 + 0.12 * ripple.z;
		if (abs(offset) > width * 3.0) continue;
		float fade = 1.0 - ripple.z / RIPPLE_LIFETIME;
		float envelope = ripple.w * fade * fade * exp(-offset * offset / (width * width)) / (1.0 + front);
		total.xy += away / dist * envelope * cos(offset * 14.0) * smoothstep(0.0, 0.1, dist);
		total.z += envelope * 0.2;
	}
	return total;
}

vec3 view_position(vec2 uv, mat4 inv_projection) {
	vec4 position = inv_projection * vec4(uv * 2.0 - 1.0, texture(depth_texture, uv).r, 1.0);
	return position.xyz / position.w;
}

/** True when the pixel or its neighbours show something nearer than the water. */
bool is_in_front(vec2 uv, vec2 pixel, float water_z, mat4 inv_projection) {
	for (int i = 0; i < 4; ++i) {
		vec2 corner = vec2(float(i & 1), float(i >> 1)) * 2.0 - 1.0;
		if (view_position(uv + corner * pixel, inv_projection).z >= water_z) return true;
	}
	return false;
}

void fragment() {
```

## 14. `third_party/godot_ocean_waves/water.gdshader:104` — fragment: 물결

파도 기울기에 물결을 더한다.

**Before**

```glsl
	foam_factor = smoothstep(0.0, 1.0, gradient.z*0.75) * exp(-dist*0.0075);
```

**After**

```glsl
	gradient += ripple_gradient(surface_xz);
	foam_factor = smoothstep(0.0, 1.0, gradient.z*0.75) * exp(-dist*0.0075);
```

## 15. `third_party/godot_ocean_waves/water.gdshader:107` — fragment: 깊이 읽기

위치 변환 함수를 쓰므로 직접 읽던 줄을 지운다.

**Before**

```glsl
	// Proximity Fade
	float depth_tex = texture(depth_texture, SCREEN_UV).r;
```

**After**

```glsl
	// Proximity Fade
```

## 16. `third_party/godot_ocean_waves/water.gdshader:112` — fragment: 수면 뒤 위치

위치 변환 함수로 바꾼다.

**Before**

```glsl
	vec4 world_pos = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, depth_tex, 1.0);
	world_pos.xyz /= world_pos.w;
```

**After**

```glsl
	vec3 world_pos = view_position(SCREEN_UV, INV_PROJECTION_MATRIX);
```

## 17. `third_party/godot_ocean_waves/water.gdshader:120` — fragment: 굴절

기울기만큼 UV를 밀고, 수면 앞의 물체에 닿으면 되돌린다.

**Before**

```glsl
	// Depth color tinting of submerged objects
```

**After**

```glsl
	// Refraction: bend the lookup by the wave slope, but never onto something in front of the water.
	vec2 slope = (VIEW_MATRIX * vec4(gradient.x, 0.0, gradient.y, 0.0)).xy;
	float bend = clamp(VERTEX.z - world_pos.z, 0.0, 1.0) / max(-VERTEX.z, 1.0);
	vec2 refracted_uv = clamp(SCREEN_UV + slope * refraction_strength * bend, 0.001, 0.999);
	if (is_in_front(refracted_uv, 1.0 / VIEWPORT_SIZE, VERTEX.z, INV_PROJECTION_MATRIX)) {
		refracted_uv = SCREEN_UV;
	} else {
		world_pos = view_position(refracted_uv, INV_PROJECTION_MATRIX);
	}

	// Depth color tinting of submerged objects
```

## 18. `third_party/godot_ocean_waves/water.gdshader:124` — fragment: 화면색

굴절된 위치의 화면색을 읽는다.

**Before**

```glsl
	vec3 screen_albedo = texture(screen_texture, SCREEN_UV, 0.0).rgb;
```

**After**

```glsl
	vec3 screen_albedo = texture(screen_texture, refracted_uv, 0.0).rgb;
```

## 19. `third_party/godot_ocean_waves/water.gdshader:141` — fragment: 반사

반사 화면을 기울기로 흔들어 하늘 반사 대신 쓴다.

**Before**

```glsl
	NORMAL = (VIEW_MATRIX * vec4(normalize(vec3(-gradient.x, 1.0, -gradient.y)), 0.0)).xyz;

}
```

**After**

```glsl
	NORMAL = (VIEW_MATRIX * vec4(normalize(vec3(-gradient.x, 1.0, -gradient.y)), 0.0)).xyz;

	// The mirrored camera is flipped horizontally as well.
	vec2 mirror_uv = vec2(1.0 - SCREEN_UV.x, SCREEN_UV.y) + vec2(-slope.x, slope.y) * reflection_distortion;
	RADIANCE = vec4(texture(reflection_texture, clamp(mirror_uv, 0.001, 0.999)).rgb, reflection_strength);

}
```

## 20. `shaders/terrain.gdshader:1` — 상수

물 레이어 비트를 정의한다.

**Before**

```glsl
shader_type spatial;
```

**After**

```glsl
shader_type spatial;

const uint WATER_LAYER = 2u;
```

## 21. `shaders/terrain.gdshader:38` — fragment

반사 화면에 바다 밑 지형이 비치지 않게 한다.

**Before**

```glsl
void fragment() {
	float grass = smoothstep(0.7, 1.4, world_position.y);
```

**After**

```glsl
void fragment() {
	// 물을 그리지 않는 반사 카메라에서는 수면 아래를 버린다
	if ((CAMERA_VISIBLE_LAYERS & WATER_LAYER) == 0u && world_position.y < 0.0) discard;

	float grass = smoothstep(0.7, 1.4, world_position.y);
```

## 22. `scripts/Ocean/OceanSurface.cs:49` — SetReflection, SetRipples

반사 화면과 물결을 재질에 넘기는 메서드를 추가한다.

**Before**

```csharp
    public override void _Process(double delta)
```

**After**

```csharp
    public void SetReflection(Texture2D texture, float strength)
    {
        var material = (ShaderMaterial)MaterialOverride;
        material.SetShaderParameter("reflection_texture", texture);
        material.SetShaderParameter("reflection_strength", strength);
    }

    public void SetRipples(RippleField field)
    {
        for (int i = 0; i < RippleField.Capacity; i++)
        {
            System.Numerics.Vector4 r = field.Ripples[i];
            _ripples[i] = new Vector4(r.X, r.Y, r.Z, r.W);
        }
        ((ShaderMaterial)MaterialOverride).SetShaderParameter("ripples", _ripples);
    }

    public override void _Process(double delta)
```

## 23. `scripts/Ocean/PlanarReflection.cs:1` — 새 파일

뒤집힌 카메라로 반사 화면을 그려 바다에 넘긴다.

**Before** — 없음 (새 파일)

**After**

```csharp
using Godot;

namespace FishingGame.Ocean;

// 평균 수면(y=0)에 뒤집힌 카메라로 장면을 한 번 더 그려 물 재질에 넘긴다
public partial class PlanarReflection : SubViewport
{
    private const uint WaterLayer = 2;

    [Export] public OceanSurface Ocean { get; set; } = null!;
    [Export(PropertyHint.Range, "0.1,1,0.05")] public float ResolutionScale { get; set; } = 0.5f;
    [Export(PropertyHint.Range, "0,1,0.01")] public float Strength { get; set; } = 1f;

    private Camera3D _camera = null!;

    public override void _Ready()
    {
        UseHdr2D = true;
        RenderTargetUpdateMode = UpdateMode.Always;

        var environment = (Environment)GetTree().Root.World3D.Environment.Duplicate();
        environment.TonemapMode = Environment.ToneMapper.Linear;
        _camera = new Camera3D { Environment = environment };
        AddChild(_camera);
        _camera.MakeCurrent();
        Ocean.SetReflection(GetTexture(), Strength);
    }

    public override void _Process(double delta)
    {
        Window root = GetTree().Root;
        if (root.GetCamera3D() is not { } main) return;

        var size = (Vector2I)((Vector2)root.Size * ResolutionScale);
        if (Size != size) Size = size.Clamp(Vector2I.One * 2, Vector2I.One * 4096);

        _camera.Fov = main.Fov;
        _camera.Near = main.Near;
        _camera.Far = main.Far;
        _camera.CullMask = main.CullMask & ~WaterLayer;
        _camera.GlobalTransform = Mirror(main.GlobalTransform);
    }

    // 좌우 축도 뒤집어 정상 회전으로 만든다. 셰이더가 u를 되돌린다
    private static Transform3D Mirror(Transform3D t)
    {
        var flip = new Vector3(1f, -1f, 1f);
        return new Transform3D(-t.Basis.X * flip, t.Basis.Y * flip, t.Basis.Z * flip, t.Origin * flip);
    }
}
```

## 24. `scripts/Fishing/FishingScene.cs:65` — MoveBobber

찌의 수면 위치를 새 프로퍼티로 읽는다.

**Before**

```csharp
        var flat = new System.Numerics.Vector2(0f, -_session.Distance);
```

**After**

```csharp
        System.Numerics.Vector2 flat = BobberSpot;
```

## 25. `scripts/Fishing/FishingScene.cs:74` — BobberSpot, AddRipple, UpdateRipples

입질 때와 끌려올 때 물결을 만들고 바다에 넘긴다.

**Before**

```csharp
    private void UpdateLine(float delta)
```

**After**

```csharp
    private System.Numerics.Vector2 BobberSpot => new(0f, -_session.Distance);

    private void AddRipple(float strength)
    {
        _lastRipple = BobberSpot;
        _rippleTime = 0f;
        _ripples.Add(_lastRipple, strength);
    }

    private void UpdateRipples(float delta)
    {
        _rippleTime += delta;
        bool nibbling = _session.State == FishingState.Bite && _rippleTime >= BiteRippleSeconds;
        bool dragging = _session.State == FishingState.Reeling
            && System.Numerics.Vector2.Distance(_lastRipple, BobberSpot) >= WakeSpacing;
        if (nibbling || dragging) AddRipple(0.45f);

        _ripples.Update(delta);
        _ocean.SetRipples(_ripples);
    }

    private void UpdateLine(float delta)
```

## 26. `scripts/Fishing/FishingScene.cs:51` — OnStateChanged

찌가 물에 닿을 때 큰 물결을 만든다.

**Before**

```csharp
        if (state != FishingState.Casting) return;
```

**After**

```csharp
        if (state == FishingState.Waiting) AddRipple(1f);
        if (state != FishingState.Casting) return;
```

## 27. `scripts/Fishing/FishingScene.cs:41` — _Process

찌를 옮긴 뒤 물결을 갱신한다.

**Before**

```csharp
        MoveBobber();
```

**After**

```csharp
        MoveBobber();
        UpdateRipples((float)delta);
```

## 28. `scenes/fishing.tscn:14` — 큰 파도

만처럼 잔잔하도록 큰 파도의 높이와 기울기를 줄인다.

**Before**

```ini
DisplacementScale = 0.3
NormalScale = 0.45
```

**After**

```ini
DisplacementScale = 0.12
NormalScale = 0.3
```

## 29. `scenes/fishing.tscn:27` — 중간 파도

중간 파도의 높이와 기울기를 줄인다.

**Before**

```ini
DisplacementScale = 0.25
NormalScale = 0.45
```

**After**

```ini
DisplacementScale = 0.1
NormalScale = 0.3
```

## 30. `scenes/fishing.tscn:22` — 파도 거품

잔잔한 바다에 맞춰 거품을 줄인다.

**Before**

```ini
FoamAmount = 4.0
```

**After**

```ini
FoamAmount = 1.0
```

## 31. `scenes/fishing.tscn:61` — 물 색

바다 기본색을 에메랄드색으로 바꾼다.

**Before**

```ini
shader_parameter/water_color = Color(0.05, 0.2, 0.27, 1)
```

**After**

```ini
shader_parameter/water_color = Color(0.03, 0.37, 0.35, 1)
```

## 32. `scenes/fishing.tscn:63` — 햇빛 반짝임

수면을 매끄럽게 해 햇빛이 더 또렷하게 비치게 한다.

**Before**

```ini
shader_parameter/roughness = 0.5
```

**After**

```ini
shader_parameter/roughness = 0.25
```

## 33. `scenes/fishing.tscn:64` — 물 투명도

빛이 흡수되는 깊이를 늘려 물을 옅게 한다.

**Before**

```ini
shader_parameter/depth_color_consumption = Vector3(3, 8, 13)
```

**After**

```ini
shader_parameter/depth_color_consumption = Vector3(8, 26, 30)
```

## 34. `scenes/fishing.tscn:8` — 스크립트 참조

반사 스크립트를 등록한다.

**Before**

```ini
[ext_resource type="PackedScene" path="res://scenes/island.tscn" id="island"]
```

**After**

```ini
[ext_resource type="PackedScene" path="res://scenes/island.tscn" id="island"]
[ext_resource type="Script" path="res://scripts/Ocean/PlanarReflection.cs" id="reflection"]
```

## 35. `scenes/fishing.tscn:187` — Reflection 노드

낚시 씬 갱신보다 늦게 도는 반사 뷰포트를 추가한다.

**Before**

```ini
[node name="Hud" type="CanvasLayer" parent="."]
```

**After**

```ini
[node name="Reflection" type="SubViewport" parent="." node_paths=PackedStringArray("Ocean")]
process_priority = 10
script = ExtResource("reflection")
Ocean = NodePath("../Ocean")

[node name="Hud" type="CanvasLayer" parent="."]
```

## 36. `third_party/godot_ocean_waves/README.md:6` — 변경 내역

원본에서 고친 점을 기록한다.

**Before**

```markdown
`compute/`는 포크의 파일이다. `fft_compute.glsl`만 모든 스레드가 `barrier()`에 도달하도록 고쳤다(맵이 1024보다 작을 때 일부 GPU에서 파도가 사라지는 문제). `water.gdshader`는 전역 셰이더 변수를 재질 변수로 바꿨다.
```

**After**

```markdown
`compute/`는 포크의 파일이다. `fft_compute.glsl`만 모든 스레드가 `barrier()`에 도달하도록 고쳤다(맵이 1024보다 작을 때 일부 GPU에서 파도가 사라지는 문제). `water.gdshader`는 전역 셰이더 변수를 재질 변수로 바꾸고, 굴절·물결·평면 반사를 추가했다. 굴절 가장자리가 번지지 않도록 깊이 텍스처는 `filter_nearest`로 읽는다.
```
