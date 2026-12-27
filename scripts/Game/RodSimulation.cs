using System;
using System.Numerics;

namespace FishingGame.Game;

// 손잡이 두 점이 고정된 탄성 막대. 끝으로 갈수록 부드럽다
public sealed class RodSimulation
{
    public const int NodeCount = 16;

    private const float Step = 1f / 240f;
    private const int Iterations = 10;
    private const float ButtStiffness = 0.95f;
    private const float TipStiffness = 0.35f;
    private const float Damping = 0.985f;

    private readonly Vector3[] _nodes = new Vector3[NodeCount];
    private readonly Vector3[] _previous = new Vector3[NodeCount];
    private readonly float _segment;
    private float _accumulator;

    public RodSimulation(float length, Vector3 origin, Vector3 direction)
    {
        _segment = length / (NodeCount - 1);
        for (int i = 0; i < NodeCount; i++) _nodes[i] = _previous[i] = origin + direction * (_segment * i);
    }

    public ReadOnlySpan<Vector3> Nodes => _nodes;
    public Vector3 Tip => _nodes[^1];

    public void Update(float delta, Vector3 origin, Vector3 direction, Vector3 tipAcceleration)
    {
        _accumulator = MathF.Min(_accumulator + delta, 0.1f);
        int steps = (int)(_accumulator / Step);
        if (steps == 0) return;
        _accumulator -= steps * Step;

        Vector3 startOrigin = _nodes[0];
        Vector3 startNext = _nodes[1];
        Vector3 endNext = origin + direction * _segment;
        for (int s = 1; s <= steps; s++)
        {
            float t = (float)s / steps;
            Integrate(tipAcceleration);
            Solve(Vector3.Lerp(startOrigin, origin, t), Vector3.Lerp(startNext, endNext, t));
        }
    }

    private void Integrate(Vector3 tipAcceleration)
    {
        for (int i = 2; i < NodeCount; i++)
        {
            Vector3 velocity = (_nodes[i] - _previous[i]) * Damping;
            _previous[i] = _nodes[i];
            _nodes[i] += velocity;
        }
        _nodes[^1] += tipAcceleration * (Step * Step);
    }

    private void Solve(Vector3 first, Vector3 second)
    {
        for (int iteration = 0; iteration < Iterations; iteration++)
        {
            for (int i = 1; i < NodeCount - 1; i++)
            {
                float along = (float)i / (NodeCount - 1);
                float stiffness = float.Lerp(ButtStiffness, TipStiffness, along);
                Vector3 bend = ((_nodes[i - 1] + _nodes[i + 1]) * 0.5f - _nodes[i]) * (stiffness * 0.5f);
                _nodes[i] += bend;
                _nodes[i - 1] -= bend * 0.5f;
                _nodes[i + 1] -= bend * 0.5f;
            }

            _nodes[0] = _previous[0] = first;
            _nodes[1] = _previous[1] = second;
            for (int i = 1; i < NodeCount - 1; i++)
            {
                Vector3 offset = _nodes[i + 1] - _nodes[i];
                _nodes[i + 1] = _nodes[i] + offset * (_segment / offset.Length());
            }
        }
    }
}
