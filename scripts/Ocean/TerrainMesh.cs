using Godot;

namespace FishingGame.Ocean;

public static class TerrainMesh
{
    private const float Size = 160f;
    private const int Segments = 160;
    private const float SeabedHeight = -5f;

    private const float ShelfHeight = -0.8f;
    private const float ShelfSlope = 24f;

    private readonly record struct Shelf(float X, float Z, float Radius);

    // 섬 메시의 바닥을 받치는 얕은 단
    private static readonly Shelf[] Shelves =
    [
        new(1f, 9.4f, 12f),
        new(-18.2f, 3.9f, 5.5f),
    ];

    public static ArrayMesh Create()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);

        const int row = Segments + 1;
        for (int iz = 0; iz < row; iz++)
        {
            for (int ix = 0; ix < row; ix++)
            {
                float x = ((float)ix / Segments - 0.5f) * Size;
                float z = ((float)iz / Segments - 0.5f) * Size;
                tool.AddVertex(new Vector3(x, HeightAt(x, z), z));
            }
        }

        for (int iz = 0; iz < Segments; iz++)
        {
            for (int ix = 0; ix < Segments; ix++)
            {
                int a = iz * row + ix;
                foreach (int index in new[] { a, a + 1, a + row, a + 1, a + row + 1, a + row })
                    tool.AddIndex(index);
            }
        }

        tool.GenerateNormals();
        return tool.Commit();
    }

    private static float HeightAt(float x, float z)
    {
        float height = SeabedHeight;
        foreach (Shelf s in Shelves)
        {
            float distance = new Vector2(x - s.X, z - s.Z).Length();
            float cover = 1f - Mathf.SmoothStep(s.Radius, s.Radius + ShelfSlope, distance);
            height = Mathf.Lerp(height, ShelfHeight, cover);
        }

        float rough = Mathf.Sin(x * 0.9f + z * 0.4f) * Mathf.Cos(z * 1.1f - x * 0.3f)
            + 0.5f * Mathf.Sin(x * 2.3f - z * 1.7f);
        return height + rough * 0.22f;
    }
}
