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
