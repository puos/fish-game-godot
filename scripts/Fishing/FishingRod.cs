using System;
using FishingGame.Game;
using Godot;
using NVector3 = System.Numerics.Vector3;

namespace FishingGame.Fishing;

// 손목 동작을 만들고, 휘는 낚싯대를 그린다
public sealed class FishingRod
{
    private const float Length = 2.1f;
    private const float ButtRadius = 0.011f;
    private const float TipRadius = 0.003f;
    private const int Sides = 8;

    private readonly Node3D _grip;
    private readonly ImmediateMesh _mesh = new();
    private readonly RodSimulation _rod;
    private float _angle = RestAngle;

    private const float RestAngle = -48f;
    private const float ChargeAngle = 25f;
    private const float CastAngle = -72f;
    private const float FightAngle = -30f;

    public FishingRod(Node3D grip, MeshInstance3D view)
    {
        _grip = grip;
        view.Mesh = _mesh;
        _grip.RotationDegrees = new Vector3(_angle, 0f, 0f);
        _rod = new RodSimulation(Length, ToNumerics(Origin), ToNumerics(Direction));
    }

    public Vector3 Tip => ToGodot(_rod.Tip);

    private Vector3 Direction => _grip.GlobalBasis.Y.Normalized();
    private Vector3 Origin => _grip.GlobalPosition + Direction * 0.25f;

    public void Update(float delta, FishingSession session, Vector3 lineEnd)
    {
        (float target, float speed) = session.State switch
        {
            FishingState.Idle => (Mathf.Lerp(RestAngle, ChargeAngle, session.Power), 8f),
            FishingState.Casting => (session.FlightProgress < 0.35f ? CastAngle : RestAngle, 14f),
            FishingState.Reeling => (FightAngle, 5f),
            _ => (RestAngle, 4f),
        };
        _angle = Mathf.Lerp(_angle, target, 1f - Mathf.Exp(-speed * delta));
        _grip.RotationDegrees = new Vector3(_angle, 0f, 0f);

        Vector3 pull = Tip.DirectionTo(lineEnd) * PullOf(session) + Vector3.Down * 6f;
        _rod.Update(delta, ToNumerics(Origin), ToNumerics(Direction), ToNumerics(pull));
        Draw();
    }

    private static float PullOf(FishingSession session)
    {
        float seconds = Time.GetTicksMsec() * 0.001f;
        return session.State switch
        {
            FishingState.Bite => 110f * Mathf.Max(0f, Mathf.Sin(seconds * 22f)),
            FishingState.Reeling => session.Tension * (330f + 60f * Mathf.Sin(seconds * 17f) * session.Fish!.Strength),
            FishingState.Waiting => 8f,
            _ => 0f,
        };
    }

    private void Draw()
    {
        ReadOnlySpan<NVector3> nodes = _rod.Nodes;
        _mesh.ClearSurfaces();
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < nodes.Length - 1; i++)
        {
            Vector3 a = ToGodot(nodes[i]);
            Vector3 b = ToGodot(nodes[i + 1]);
            Vector3 along = a.DirectionTo(b);
            Vector3 side = along.Cross(_grip.GlobalBasis.X).Normalized();
            Vector3 up = side.Cross(along);
            float ra = RadiusAt(i);
            float rb = RadiusAt(i + 1);

            for (int s = 0; s < Sides; s++)
            {
                Vector3 n0 = Around(side, up, s);
                Vector3 n1 = Around(side, up, s + 1);
                Add(n0, a + n0 * ra);
                Add(n0, b + n0 * rb);
                Add(n1, b + n1 * rb);
                Add(n0, a + n0 * ra);
                Add(n1, b + n1 * rb);
                Add(n1, a + n1 * ra);
            }
        }
        _mesh.SurfaceEnd();
    }

    private void Add(Vector3 normal, Vector3 position)
    {
        _mesh.SurfaceSetNormal(normal);
        _mesh.SurfaceAddVertex(position);
    }

    private static float RadiusAt(int node) =>
        Mathf.Lerp(ButtRadius, TipRadius, (float)node / (RodSimulation.NodeCount - 1));

    private static Vector3 Around(Vector3 side, Vector3 up, int index)
    {
        float angle = Mathf.Tau * index / Sides;
        return side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
    }

    private static NVector3 ToNumerics(Vector3 v) => new(v.X, v.Y, v.Z);
    private static Vector3 ToGodot(NVector3 v) => new(v.X, v.Y, v.Z);
}
