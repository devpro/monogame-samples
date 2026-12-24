namespace Rogue3D;

/// <summary>
/// The hero at the moment of the arrival on a level, which is where a saved game goes on.
/// </summary>
public sealed record RunData
{
    /// <summary>
    /// Gets if a death ends the game. Without it, the hero starts the level again.
    /// </summary>
    public bool IsFinal { get; init; }

    /// <summary>
    /// Gets the number that all the levels come from, so that a saved game finds the same ones.
    /// </summary>
    public int Seed { get; init; }

    public int Depth { get; init; } = 1;

    public int Level { get; init; } = 1;

    public int Experience { get; init; }

    public int Health { get; init; } = 24;

    public int MaxHealth { get; init; } = 24;

    public int Attack { get; init; } = 4;

    public int Potions { get; init; } = 1;

    public int Gold { get; init; }
}
