using System.Numerics;

namespace FishingGame.Game;

public interface ISea
{
    float HeightAt(Vector2 position);
}
