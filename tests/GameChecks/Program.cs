using System.Numerics;
using FishingGame.Game;

int failures = 0;

void Check(string name, bool passed)
{
    Console.WriteLine($"{(passed ? "통과" : "실패")}  {name}");
    if (!passed) failures++;
}

const float step = 1f / 60f;

var ripples = new RippleField();
ripples.Add(new Vector2(1f, 2f), 1f);
ripples.Update(RippleField.Lifetime * 0.5f);
bool alive = ripples.Ripples[0] == new Vector4(1f, 2f, RippleField.Lifetime * 0.5f, 1f);
ripples.Update(RippleField.Lifetime * 0.5f);
Check("물결은 수명이 다하면 사라진다", alive && ripples.Ripples[0] == Vector4.Zero);
ripples = new RippleField();
for (int i = 0; i <= RippleField.Capacity; i++) ripples.Add(new Vector2(i, 0f), 1f);
Check("물결이 가득 차면 가장 오래된 것부터 바뀐다", ripples.Ripples[0].X == RippleField.Capacity && ripples.Ripples[1].X == 1f);

const int mapSize = 64;
const float tile = 32f;
var field = new DisplacementField(mapSize, 1);
field.SetCascade(0, new Vector2(tile), 1f);
var map = new Half[mapSize * mapSize * 4];
for (int y = 0; y < mapSize; y++)
{
    for (int x = 0; x < mapSize; x++)
    {
        float phase = (x + 0.5f) / mapSize * MathF.Tau;
        int i = (y * mapSize + x) * 4;
        map[i] = (Half)(0.5f * MathF.Cos(phase));
        map[i + 1] = (Half)(0.8f * MathF.Sin(phase));
    }
}
field.SetMap(0, map);

float worst = 0f;
for (int i = 0; i < 400; i++)
{
    var source = new Vector2(i * 0.43f - 90f, i * -0.29f);
    Vector3 d = field.DisplacementAt(source);
    worst = MathF.Max(worst, MathF.Abs(field.HeightAt(source + new Vector2(d.X, d.Z)) - d.Y));
}
Check($"수면 높이 오차 5mm 미만 (최대 {worst * 1000f:F2}mm)", worst < 0.005f);

FishingSession Hooked(int seed)
{
    var session = new FishingSession(new Random(seed), new FishingTuning());
    for (float t = 0f; t < 1.5f; t += step) session.Update(step, true);
    while (session.State != FishingState.Bite) session.Update(step, false);
    session.Update(step, true);
    return session;
}

Check("던지고 입질에 맞춰 누르면 릴링이 시작된다", Hooked(1).State == FishingState.Reeling);

FishingSession careful = Hooked(2);
for (int i = 0; i < 60 * 120 && careful.State == FishingState.Reeling; i++) careful.Update(step, careful.Tension < 0.7f);
Check("장력을 조절하면 낚는다", careful.State == FishingState.Landed && careful.Caught == 1);

FishingSession slack = Hooked(3);
for (int i = 0; i < 60 * 30 && slack.State == FishingState.Reeling; i++) slack.Update(step, false);
Check("계속 놓고 있으면 바늘이 빠진다", slack.State == FishingState.Escaped);

bool snapped = false;
for (int seed = 0; seed < 50 && !snapped; seed++)
{
    FishingSession greedy = Hooked(seed);
    for (int i = 0; i < 60 * 30 && greedy.State == FishingState.Reeling; i++) greedy.Update(step, true);
    snapped = greedy.State == FishingState.Escaped && greedy.Tension >= 1f;
}
Check("무리하게 감으면 줄이 끊어질 수 있다", snapped);

var missed = new FishingSession(new Random(4), new FishingTuning());
missed.Update(step, true);
while (missed.State != FishingState.Bite) missed.Update(step, false);
for (float t = 0f; t < 1.1f; t += step) missed.Update(step, false);
Check("입질을 놓치면 다시 기다린다", missed.State == FishingState.Waiting);

RodSimulation Bent(float load)
{
    var rod = new RodSimulation(2.1f, Vector3.Zero, Vector3.UnitY);
    for (float t = 0f; t < 6f; t += step) rod.Update(step, Vector3.Zero, Vector3.UnitY, new Vector3(0f, 0f, -load));
    return rod;
}

RodSimulation rest = Bent(0f);
RodSimulation light = Bent(100f);
RodSimulation heavy = Bent(350f);
float rodLength = 0f;
for (int i = 1; i < heavy.Nodes.Length; i++) rodLength += Vector3.Distance(heavy.Nodes[i - 1], heavy.Nodes[i]);
Console.WriteLine($"      낚싯대 끝 처짐: 없음 {-rest.Tip.Z:F2}m, 약함 {-light.Tip.Z:F2}m, 강함 {-heavy.Tip.Z:F2}m");
Check("힘이 없으면 낚싯대가 곧다", rest.Tip.Length() > 2.0999f && MathF.Abs(rest.Tip.Z) < 1e-3f);
Check("세게 당길수록 더 휜다", -light.Tip.Z > 0.1f && -heavy.Tip.Z > -light.Tip.Z + 0.1f);
Check("휘어도 길이는 그대로다", MathF.Abs(rodLength - 2.1f) < 0.01f);

var line = new LineSimulation();
line.Reset(new Vector3(0f, 3f, 0f), new Vector3(0f, 0f, -8f));
for (float t = 0f; t < 5f; t += step) line.Update(step, new Vector3(0f, 3f, 0f), new Vector3(0f, 0f, -8f), 0.05f, 0f, new SlopedSea(0f));
bool finite = true, aboveWater = true;
foreach (Vector3 node in line.Nodes)
{
    finite &= float.IsFinite(node.X + node.Y + node.Z);
    aboveWater &= node.Y >= 0f;
}
Vector3 middle = line.Nodes[line.Nodes.Length / 2];
Check("느슨한 줄은 처지고 물 위에 뜬다", finite && aboveWater && middle.Y < 1.4f);

return failures;

file sealed class SlopedSea(float slope) : ISea
{
    public float HeightAt(Vector2 position) => position.X * slope;
}
