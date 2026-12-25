namespace FallenKeep;

/// <summary>
/// Says how strong and how quick a knight is.
/// </summary>
/// <param name="Damage">What a quick strike takes away.</param>
/// <param name="WindUp">The pace of a strike before it can hit. A slow one gives time to roll away.</param>
/// <param name="Pace">The pace of the rest of a strike.</param>
/// <param name="Balance">The damage that he bears before he staggers.</param>
/// <param name="Grace">The time after a hit in which nothing hurts, so that two foes cannot hold a knight still.</param>
public sealed record Build(
    float Health, float Stamina, float Damage, float WindUp, float Pace, float Balance, float Grace, float WalkSpeed, float JogSpeed, float SprintSpeed, float Size)
{
    /// <summary>
    /// Gets the souls that he leaves when he falls.
    /// </summary>
    public int Souls { get; init; }

    public static Build Hero { get; } = new(100, 100, 24, 1, 1, 0, 0.7f, 1.9f, 5, 7.6f, 1);

    public static Build Soldier { get; } = new(90, 1000, 16, 0.40f, 0.75f, 30, 0, 1.5f, 3.6f, 5.5f, 1) { Souls = 60 };

    public static Build BlackKnight { get; } = new(260, 1000, 24, 0.42f, 0.9f, 70, 0, 1.6f, 4, 6, 1.08f) { Souls = 500 };

    public static Build Guardian { get; } = new(560, 1000, 20, 0.45f, 0.85f, 130, 0, 1.7f, 3.8f, 6, 1.28f) { Souls = 1200 };
}
