using System;
using System.Numerics;

namespace FishingGame.Game;

// GPU가 계산한 파도 변위를 CPU에서 읽어 수면 높이를 구한다
public sealed class DisplacementField(int mapSize, int cascadeCount) : ISea
{
    private const int Channels = 4;

    private readonly Half[][] _maps = new Half[cascadeCount][];
    private readonly Vector2[] _uvScales = new Vector2[cascadeCount];
    private readonly float[] _strengths = new float[cascadeCount];

    public void SetCascade(int index, Vector2 tileLength, float strength)
    {
        _uvScales[index] = Vector2.One / tileLength;
        _strengths[index] = strength;
    }

    public void SetMap(int index, Half[] rgba)
    {
        if (rgba.Length != mapSize * mapSize * Channels)
            throw new ArgumentException($"변위 맵 크기가 다릅니다: {rgba.Length}", nameof(rgba));
        _maps[index] = rgba;
    }

    // 파도는 수면을 옆으로도 밀기 때문에, 이 위치로 밀려온 원래 지점을 되짚어 찾는다
    public float HeightAt(Vector2 position)
    {
        Vector2 source = position;
        for (int i = 0; i < 4; i++)
        {
            Vector3 d = DisplacementAt(source);
            source = position - new Vector2(d.X, d.Z);
        }
        return DisplacementAt(source).Y;
    }

    public Vector3 DisplacementAt(Vector2 source)
    {
        Vector3 sum = Vector3.Zero;
        for (int i = 0; i < _maps.Length; i++)
        {
            if (_maps[i] is { } map && _strengths[i] > 0f)
                sum += Sample(map, source * _uvScales[i]) * _strengths[i];
        }
        return sum;
    }

    private Vector3 Sample(Half[] map, Vector2 uv)
    {
        float x = uv.X * mapSize - 0.5f;
        float y = uv.Y * mapSize - 0.5f;
        int x0 = (int)MathF.Floor(x);
        int y0 = (int)MathF.Floor(y);
        float tx = x - x0;
        float ty = y - y0;

        return Vector3.Lerp(
            Vector3.Lerp(Texel(map, x0, y0), Texel(map, x0 + 1, y0), tx),
            Vector3.Lerp(Texel(map, x0, y0 + 1), Texel(map, x0 + 1, y0 + 1), tx),
            ty);
    }

    private Vector3 Texel(Half[] map, int x, int y)
    {
        // mapSize는 2의 거듭제곱이라 음수 좌표도 이렇게 감싸진다
        int i = ((y & (mapSize - 1)) * mapSize + (x & (mapSize - 1))) * Channels;
        return new Vector3((float)map[i], (float)map[i + 1], (float)map[i + 2]);
    }
}
