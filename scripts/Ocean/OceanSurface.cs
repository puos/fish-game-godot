using System.Linq;
using FishingGame.Game;
using Godot;

namespace FishingGame.Ocean;

public partial class OceanSurface : MeshInstance3D
{
    [Export] public Godot.Collections.Array<WaveCascade> Cascades { get; set; } = [];
    [Export(PropertyHint.Enum, "128:128,256:256,512:512,1024:1024")] public int MapSize { get; set; } = 256;

    private WaveSimulation _simulation = null!;
    private DisplacementField _field = null!;
    private Texture2DArrayRD _displacements = null!;
    private Texture2DArrayRD _normals = null!;
    private readonly Vector4[] _ripples = new Vector4[RippleField.Capacity];

    public ISea Sea => _field;

    public override void _Ready()
    {
        if (RenderingServer.GetRenderingDevice() is null)
        {
            GD.PushError("이 바다는 Forward+ 또는 Mobile 렌더러가 필요합니다. Compatibility에서는 동작하지 않습니다.");
            SetProcess(false);
            return;
        }

        Mesh = WaterMesh.Create();
        _simulation = new WaveSimulation(Cascades, MapSize);
        _field = new DisplacementField(MapSize, Cascades.Count);
        for (int i = 0; i < Cascades.Count; i++)
        {
            Vector2 tile = Cascades[i].TileLength;
            _field.SetCascade(i, new System.Numerics.Vector2(tile.X, tile.Y), Cascades[i].DisplacementScale);
        }

        _displacements = new Texture2DArrayRD { TextureRdRid = _simulation.DisplacementMap };
        _normals = new Texture2DArrayRD { TextureRdRid = _simulation.NormalMap };

        var material = (ShaderMaterial)MaterialOverride;
        material.SetShaderParameter("displacements", _displacements);
        material.SetShaderParameter("normals", _normals);
        material.SetShaderParameter("num_cascades", Cascades.Count);
        material.SetShaderParameter("map_scales", Cascades
            .Select(c => new Vector4(1f / c.TileLength.X, 1f / c.TileLength.Y, c.DisplacementScale, c.NormalScale))
            .ToArray());
    }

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
    {
        _simulation.Update((float)delta);
        for (int i = 0; i < Cascades.Count; i++)
        {
            if (Cascades[i].DisplacementScale <= 0f) continue;
            int cascade = i;
            _simulation.ReadDisplacement(cascade, map => _field.SetMap(cascade, map));
        }
    }

    public override void _ExitTree()
    {
        if (_simulation is null) return;
        _displacements.TextureRdRid = default;
        _normals.TextureRdRid = default;
        _simulation.Dispose();
    }
}
