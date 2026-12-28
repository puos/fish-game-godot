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
