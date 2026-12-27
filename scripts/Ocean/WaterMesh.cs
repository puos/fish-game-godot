using Godot;

namespace FishingGame.Ocean;

public static class WaterMesh
{
    private const int Sectors = 180;
    private const int Rings = 160;
    private const float Radius = 1200f;
    private const float Exponent = 2.6f;

    // 가까운 곳은 촘촘하고 먼 곳은 성긴 원판
    public static ArrayMesh Create()
    {
        var vertices = new Vector3[1 + Rings * Sectors];
        var indices = new int[(Sectors + (Rings - 1) * Sectors * 2) * 3];
        int n = 0;

        for (int ring = 0; ring < Rings; ring++)
        {
            float radius = Radius * Mathf.Pow((ring + 1f) / Rings, Exponent);
            for (int sector = 0; sector < Sectors; sector++)
            {
                float angle = Mathf.Tau * sector / Sectors;
                int current = 1 + ring * Sectors + sector;
                int next = 1 + ring * Sectors + (sector + 1) % Sectors;
                vertices[current] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);

                if (ring == 0)
                {
                    (indices[n++], indices[n++], indices[n++]) = (0, current, next);
                    continue;
                }

                int inner = current - Sectors;
                int innerNext = next - Sectors;
                (indices[n++], indices[n++], indices[n++]) = (inner, current, next);
                (indices[n++], indices[n++], indices[n++]) = (inner, next, innerNext);
            }
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.Index] = indices;

        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.CustomAabb = new Aabb(new Vector3(-Radius, -5f, -Radius), new Vector3(Radius * 2f, 10f, Radius * 2f));
        return mesh;
    }
}
