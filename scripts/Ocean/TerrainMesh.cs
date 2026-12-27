using Godot;

namespace FishingGame.Ocean;

public static class TerrainMesh
{
    private const float Size = 160f;
    private const int Segments = 160;
    private const float SeabedHeight = -6f;

    private readonly record struct Mound(float X, float Z, float Height, float Radius);

    private static readonly Mound[] Mounds =
    [
        new(7f, -26f, 9.5f, 9f),
        new(-9f, -19f, 6.4f, 5f),
        new(-24f, -42f, 11f, 12f),
        new(-1.5f, -9f, 4.2f, 5f),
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
        foreach (Mound m in Mounds)
        {
            float dx = x - m.X;
            float dz = z - m.Z;
            height += m.Height * Mathf.Exp(-(dx * dx + dz * dz) / (m.Radius * m.Radius));
        }

        float rough = Mathf.Sin(x * 0.9f + z * 0.4f) * Mathf.Cos(z * 1.1f - x * 0.3f)
            + 0.5f * Mathf.Sin(x * 2.3f - z * 1.7f);
        return height + rough * 0.22f;
    }
}
