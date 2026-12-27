using System;
using System.Numerics;

namespace FishingGame.Game;

public readonly record struct RaftPose(float Height, float Pitch, float Roll);

public static class RaftMotion
{
    public const float Size = 3f;

    public static RaftPose PoseAt(ISea sea)
    {
        const float half = Size / 2f;
        float front = sea.HeightAt(new Vector2(0f, -half));
        float back = sea.HeightAt(new Vector2(0f, half));
        float left = sea.HeightAt(new Vector2(-half, 0f));
        float right = sea.HeightAt(new Vector2(half, 0f));

        return new RaftPose(
            (front + back + left + right) / 4f,
            MathF.Atan2(front - back, Size),
            MathF.Atan2(right - left, Size));
    }
}
