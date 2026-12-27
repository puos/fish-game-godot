using System;

namespace FishingGame.Game;

public enum FishingState
{
    Idle,
    Casting,
    Waiting,
    Bite,
    Reeling,
    Landed,
    Escaped,
}

public sealed record FishSpecies(string Name, float MinWeight, float MaxWeight, float Strength);

public sealed record FishingTuning
{
    public float ChargeSeconds { get; init; } = 1.2f;
    public float MinCast { get; init; } = 4f;
    public float MaxCast { get; init; } = 16f;
    public float FlightSeconds { get; init; } = 1.1f;
    public float MinWait { get; init; } = 2f;
    public float MaxWait { get; init; } = 6f;
    public float BiteSeconds { get; init; } = 1f;
    public float ReelSpeed { get; init; } = 2.2f;
    public float TensionGain { get; init; } = 0.45f;
    public float TensionLoss { get; init; } = 0.6f;
    public float SlackSeconds { get; init; } = 2f;
    public float LandingDistance { get; init; } = 2.5f;
    public float ResultSeconds { get; init; } = 2.5f;
}

public sealed class FishingSession(Random random, FishingTuning tuning)
{
    public static readonly FishSpecies[] Species =
    [
        new("전갱이", 0.2f, 0.6f, 0.5f),
        new("고등어", 0.4f, 1.2f, 0.8f),
        new("참돔", 1.5f, 5f, 1.3f),
    ];

    private float _stateTime;
    private float _wait;
    private float _slackTime;
    private bool _wasHeld;

    public FishingState State { get; private set; }
    public float Power { get; private set; }
    public float Distance { get; private set; }
    public float Tension { get; private set; }
    public FishSpecies? Fish { get; private set; }
    public float Weight { get; private set; }
    public int Caught { get; private set; }
    public float FlightProgress => State == FishingState.Casting ? MathF.Min(_stateTime / tuning.FlightSeconds, 1f) : 1f;

    public event Action<FishingState>? StateChanged;

    public void Update(float delta, bool held)
    {
        bool pressed = held && !_wasHeld;
        bool released = !held && _wasHeld;
        _wasHeld = held;
        _stateTime += delta;

        switch (State)
        {
            case FishingState.Idle:
                if (released && Power > 0f) Cast();
                else if (pressed) Power = 0.01f;
                else if (held && Power > 0f) Power = MathF.Min(Power + delta / tuning.ChargeSeconds, 1f);
                break;

            case FishingState.Casting:
                if (_stateTime >= tuning.FlightSeconds) StartWaiting();
                break;

            case FishingState.Waiting:
                if (pressed) Enter(FishingState.Idle);
                else if (_stateTime >= _wait) Enter(FishingState.Bite);
                break;

            case FishingState.Bite:
                if (pressed) Hook();
                else if (_stateTime >= tuning.BiteSeconds) StartWaiting();
                break;

            case FishingState.Reeling:
                Reel(delta, held);
                break;

            case FishingState.Landed:
            case FishingState.Escaped:
                if (pressed || _stateTime >= tuning.ResultSeconds) Enter(FishingState.Idle);
                break;
        }
    }

    private void Cast()
    {
        Distance = tuning.MinCast + (tuning.MaxCast - tuning.MinCast) * Power;
        Enter(FishingState.Casting);
    }

    private void StartWaiting()
    {
        _wait = tuning.MinWait + (tuning.MaxWait - tuning.MinWait) * random.NextSingle();
        Enter(FishingState.Waiting);
    }

    private void Hook()
    {
        Fish = Species[random.Next(Species.Length)];
        Weight = Fish.MinWeight + (Fish.MaxWeight - Fish.MinWeight) * random.NextSingle();
        Tension = 0.3f;
        _slackTime = 0f;
        Enter(FishingState.Reeling);
    }

    private void Reel(float delta, bool held)
    {
        float struggle = Fish!.Strength * (0.6f + 0.4f * MathF.Sin(_stateTime * 2.4f));

        if (held)
        {
            Tension += tuning.TensionGain * (0.5f + struggle) * delta;
            Distance -= tuning.ReelSpeed * delta;
        }
        else
        {
            Tension = MathF.Max(Tension - tuning.TensionLoss * delta, 0f);
            Distance = MathF.Min(Distance + struggle * 0.6f * delta, tuning.MaxCast);
        }

        _slackTime = Tension <= 0f ? _slackTime + delta : 0f;

        if (Tension >= 1f || _slackTime >= tuning.SlackSeconds)
        {
            Enter(FishingState.Escaped);
        }
        else if (Distance <= tuning.LandingDistance)
        {
            Caught++;
            Enter(FishingState.Landed);
        }
    }

    private void Enter(FishingState state)
    {
        State = state;
        _stateTime = 0f;
        if (state == FishingState.Idle) Power = 0f;
        StateChanged?.Invoke(state);
    }
}
