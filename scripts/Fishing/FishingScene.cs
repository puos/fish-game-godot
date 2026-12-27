using System;
using FishingGame.Game;
using FishingGame.Ocean;
using Godot;

namespace FishingGame.Fishing;

public partial class FishingScene : Node3D
{
    private const float Freeboard = 0.2f;
    private const float CastArc = 3f;

    private readonly FishingSession _session = new(new Random(), new FishingTuning());
    private readonly ImmediateMesh _lineMesh = new();
    private readonly LineSimulation _line = new();

    private OceanSurface _ocean = null!;
    private Node3D _raft = null!;
    private FishingRod _rod = null!;
    private Node3D _bobber = null!;
    private Label _message = null!;
    private Label _count = null!;
    private ProgressBar _gauge = null!;
    private Vector3 _castFrom;

    public override void _Ready()
    {
        _ocean = GetNode<OceanSurface>("Ocean");
        _raft = GetNode<Node3D>("Raft");
        _rod = new FishingRod(GetNode<Node3D>("Raft/Grip"), GetNode<MeshInstance3D>("Blank"));
        _bobber = GetNode<Node3D>("Bobber");
        _message = GetNode<Label>("Hud/Message");
        _count = GetNode<Label>("Hud/Count");
        _gauge = GetNode<ProgressBar>("Hud/Gauge");
        GetNode<MeshInstance3D>("Seabed").Mesh = TerrainMesh.Create();
        GetNode<MeshInstance3D>("Line").Mesh = _lineMesh;
        _session.StateChanged += OnStateChanged;
    }

    public override void _Process(double delta)
    {
        _session.Update((float)delta, Input.IsActionPressed("fish"));

        RaftPose pose = RaftMotion.PoseAt(_ocean.Sea);
        float follow = 1f - Mathf.Exp(-6f * (float)delta);
        _raft.Position = _raft.Position.Lerp(new Vector3(0f, pose.Height + Freeboard, 0f), follow);
        _raft.Rotation = _raft.Rotation.Lerp(new Vector3(pose.Pitch, 0f, pose.Roll), follow);

        MoveBobber();
        _rod.Update((float)delta, _session, _bobber.GlobalPosition);
        UpdateLine((float)delta);
        UpdateHud();
    }

    private bool LineIsOut => _session.State is not (FishingState.Idle or FishingState.Escaped);

    private void OnStateChanged(FishingState state)
    {
        if (state != FishingState.Casting) return;
        _castFrom = _rod.Tip;
        _line.Reset(ToNumerics(_castFrom), ToNumerics(_castFrom + Vector3.Down * 0.3f));
    }

    private void MoveBobber()
    {
        _bobber.Visible = LineIsOut;
        if (!LineIsOut)
        {
            _bobber.GlobalPosition = _rod.Tip + Vector3.Down * 0.5f;
            return;
        }

        var flat = new System.Numerics.Vector2(0f, -_session.Distance);
        var target = new Vector3(flat.X, _ocean.Sea.HeightAt(flat), flat.Y);

        float t = _session.FlightProgress;
        if (t < 1f) target = _castFrom.Lerp(target, t) + Vector3.Up * CastArc * 4f * t * (1f - t);
        if (_session.State == FishingState.Bite) target.Y -= 0.12f + 0.08f * Mathf.Sin(Time.GetTicksMsec() * 0.03f);
        _bobber.GlobalPosition = target;
    }

    private void UpdateLine(float delta)
    {
        _lineMesh.ClearSurfaces();
        if (!LineIsOut) return;

        float tautness = _session.State switch
        {
            FishingState.Reeling => Mathf.Min(_session.Tension * 2.5f, 1f),
            FishingState.Bite => 0.4f,
            _ => 0f,
        };
        float slack = Mathf.Lerp(0.03f, 0f, tautness);
        _line.Update(delta, ToNumerics(_rod.Tip), ToNumerics(_bobber.GlobalPosition), slack, tautness, _ocean.Sea);

        _lineMesh.SurfaceBegin(Mesh.PrimitiveType.LineStrip);
        foreach (System.Numerics.Vector3 node in _line.Nodes)
            _lineMesh.SurfaceAddVertex(new Vector3(node.X, node.Y, node.Z));
        _lineMesh.SurfaceEnd();
    }

    private static System.Numerics.Vector3 ToNumerics(Vector3 v) => new(v.X, v.Y, v.Z);

    private void UpdateHud()
    {
        _message.Text = _session.State switch
        {
            FishingState.Idle => _session.Power > 0f ? "놓으면 던집니다" : "마우스 왼쪽이나 스페이스를 누르고 있으세요",
            FishingState.Casting => "",
            FishingState.Waiting => "입질을 기다리는 중… (누르면 회수)",
            FishingState.Bite => "입질! 지금 누르세요",
            FishingState.Reeling => $"누르면 감고, 놓으면 풀립니다 · 남은 거리 {_session.Distance:F1}m",
            FishingState.Landed => $"{_session.Fish!.Name} {_session.Weight:F2}kg을 낚았습니다!",
            FishingState.Escaped => _session.Tension >= 1f ? "줄이 끊어졌습니다" : "바늘이 빠졌습니다",
            _ => "",
        };
        _count.Text = $"잡은 물고기 {_session.Caught}";

        bool reeling = _session.State == FishingState.Reeling;
        _gauge.Visible = reeling || (_session.State == FishingState.Idle && _session.Power > 0f);
        _gauge.Value = reeling ? _session.Tension : _session.Power;
        _gauge.Modulate = reeling && _session.Tension > 0.75f ? Colors.OrangeRed : Colors.White;
    }
}
