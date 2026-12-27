using System;
using System.Numerics;

namespace FishingGame.Game;

// 양 끝이 낚싯대 끝과 찌에 묶인 줄
public sealed class LineSimulation
{
    public const int NodeCount = 28;

    private const float Step = 1f / 120f;
    private const int Iterations = 24;
    private const float Damping = 0.985f;
    private static readonly Vector3 Gravity = new(0f, -9.81f, 0f);

    private readonly Vector3[] _nodes = new Vector3[NodeCount];
    private readonly Vector3[] _previous = new Vector3[NodeCount];
    private float _accumulator;

    public ReadOnlySpan<Vector3> Nodes => _nodes;

    public void Reset(Vector3 from, Vector3 to)
    {
        for (int i = 0; i < NodeCount; i++)
            _nodes[i] = _previous[i] = Vector3.Lerp(from, to, (float)i / (NodeCount - 1));
    }

    // slack: 두 끝의 직선 거리보다 줄이 얼마나 더 긴지 (0.05 = 5%)
    // tautness: 0이면 자유롭게 처지고, 1이면 곧게 펴진다
    public void Update(float delta, Vector3 from, Vector3 to, float slack, float tautness, ISea sea)
    {
        _accumulator = MathF.Min(_accumulator + delta, 0.1f);
        float segment = Vector3.Distance(from, to) * (1f + slack) / (NodeCount - 1);

        for (; _accumulator >= Step; _accumulator -= Step)
        {
            for (int i = 1; i < NodeCount - 1; i++)
            {
                Vector3 velocity = (_nodes[i] - _previous[i]) * Damping;
                _previous[i] = _nodes[i];
                _nodes[i] += velocity + Gravity * (Step * Step);
            }
            for (int i = 1; i < NodeCount - 1; i++)
                _nodes[i] = Vector3.Lerp(_nodes[i], Vector3.Lerp(from, to, (float)i / (NodeCount - 1)), tautness * 0.5f);
            for (int iteration = 0; iteration < Iterations; iteration++) Constrain(from, to, segment);
        }

        for (int i = 1; i < NodeCount - 1; i++)
        {
            float surface = sea.HeightAt(new Vector2(_nodes[i].X, _nodes[i].Z)) + 0.02f;
            if (_nodes[i].Y < surface) _nodes[i].Y = surface;
        }
        _nodes[0] = from;
        _nodes[^1] = to;
    }

    private void Constrain(Vector3 from, Vector3 to, float segment)
    {
        _nodes[0] = from;
        _nodes[^1] = to;
        for (int i = 0; i < NodeCount - 1; i++)
        {
            Vector3 offset = _nodes[i + 1] - _nodes[i];
            float length = offset.Length();
            if (length < 1e-6f) continue;
            Vector3 correction = offset * ((length - segment) / length * 0.5f);
            if (i > 0) _nodes[i] += correction;
            if (i < NodeCount - 2) _nodes[i + 1] -= correction;
        }
    }
}
