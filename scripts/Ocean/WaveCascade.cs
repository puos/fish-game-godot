using Godot;

namespace FishingGame.Ocean;

[GlobalClass]
public partial class WaveCascade : Resource
{
    [Export] public Vector2 TileLength { get; set; } = new(50f, 50f);
    [Export(PropertyHint.Range, "0,2,0.01")] public float DisplacementScale { get; set; } = 1f;
    [Export(PropertyHint.Range, "0,2,0.01")] public float NormalScale { get; set; } = 1f;

    [ExportGroup("Wind")]
    [Export(PropertyHint.Range, "0.1,40,0.1,suffix:m/s")] public float WindSpeed { get; set; } = 10f;
    [Export(PropertyHint.Range, "-360,360,1,degrees")] public float WindDirection { get; set; }
    [Export(PropertyHint.Range, "1,1000,1,suffix:km")] public float FetchLength { get; set; } = 150f;

    [ExportGroup("Shape")]
    [Export(PropertyHint.Range, "0,2,0.01")] public float Swell { get; set; } = 0.8f;
    [Export(PropertyHint.Range, "0,1,0.01")] public float Spread { get; set; } = 0.2f;
    [Export(PropertyHint.Range, "0,1,0.01")] public float Detail { get; set; } = 1f;

    [ExportGroup("Foam")]
    [Export(PropertyHint.Range, "0,2,0.01")] public float Whitecap { get; set; } = 0.5f;
    [Export(PropertyHint.Range, "0,10,0.1")] public float FoamAmount { get; set; } = 5f;
}
