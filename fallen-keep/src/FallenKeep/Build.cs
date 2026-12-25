namespace FallenKeep;

/// <summary>
/// Those who fight in their own way, and not with the moves of a knight.
/// </summary>
public enum Beast
{
    None,
    Wolf,
    Spider,
    Werewolf,
    Queen
}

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
    /// Gets what a long weapon adds to each strike.
    /// </summary>
    public float Reach { get; init; }

    /// <summary>
    /// Gets the souls that he leaves when he falls.
    /// </summary>
    public int Souls { get; init; }

    public Beast Beast { get; init; }

    /// <summary>
    /// Tells if he holds a shield, which stops the quick strikes from the front.
    /// </summary>
    public bool HasShield { get; init; }

    /// <summary>
    /// Gets the height of the head, over which the marks stand.
    /// </summary>
    public float Tall { get; init; } = 1.8f;

    /// <summary>
    /// Gets the health that a drink gives back.
    /// </summary>
    public float Drink { get; init; } = 55;

    /// <summary>
    /// Gets how many times stronger than a quick strike a stab is.
    /// </summary>
    public float Stab { get; init; } = 4;

    public static Build Hero { get; } = new(100, 100, 24, 1, 1, 0, 0.7f, 1.9f, 5, 7.6f, 1) { Reach = 0.25f };

    public static Build Soldier { get; } = new(90, 1000, 16, 0.40f, 0.75f, 30, 0, 1.5f, 3.6f, 5.5f, 1) { Souls = 60, Reach = 0.25f };

    public static Build BlackKnight { get; } = new(260, 1000, 24, 0.42f, 0.9f, 70, 0, 1.6f, 4, 6, 1.08f) { Souls = 500 };

    /// <summary>
    /// Gets the strength of an empty armour in the depths, which is quicker than a soldier.
    /// </summary>
    public static Build Hollow { get; } = new(110, 1000, 19, 0.44f, 0.85f, 34, 0, 1.5f, 3.9f, 5.8f, 1) { Souls = 95 };

    /// <summary>
    /// Gets the strength of a small foe with a dagger, who comes with others, strikes and steps back.
    /// </summary>
    public static Build Squire { get; } = new(44, 1000, 9, 0.55f, 1, 8, 0, 1.7f, 4.7f, 6.4f, 0.84f) { Souls = 35, Reach = -0.25f };

    /// <summary>
    /// Gets the strength of a man from the north with a spear and a shield.
    /// </summary>
    public static Build Northman { get; } = new(160, 1000, 17, 0.42f, 0.8f, 34, 0, 1.5f, 3.4f, 5.4f, 1) { Souls = 110, Reach = 0.4f, HasShield = true };

    /// <summary>
    /// Gets the strength of the beast of the watchtower, who falls once.
    /// </summary>
    public static Build Werewolf { get; } = new(400, 1000, 24, 0.5f, 0.95f, 80, 0, 1.6f, 4.4f, 7, 1.35f) { Souls = 1200, Beast = Beast.Werewolf, Tall = 1.95f };

    public static Build Wolf { get; } = new(52, 1000, 12, 0.7f, 1, 6, 0, 1.5f, 4.3f, 6.8f, 1) { Souls = 45, Beast = Beast.Wolf, Tall = 0.95f };

    /// <summary>
    /// Gets the strength of the old wolf that leads the others.
    /// </summary>
    public static Build OldWolf { get; } = Wolf with { Health = 130, Damage = 18, Balance = 26, Size = 1.24f, Souls = 220 };

    public static Build Spider { get; } = new(38, 1000, 11, 0.65f, 1, 5, 0, 1.4f, 3.7f, 5, 0.85f) { Souls = 40, Beast = Beast.Spider, Tall = 0.65f };

    /// <summary>
    /// Gets the strength of the mother of the spiders, who sleeps on the hammer of the smith.
    /// </summary>
    public static Build Broodmother { get; } = Spider with { Health = 300, Damage = 22, WindUp = 0.5f, Pace = 0.85f, Balance = 60, JogSpeed = 3.4f, Size = 2.1f, Souls = 600 };

    /// <summary>
    /// Gets the strength of the keeper of the crypt, whose hammer is slow and heavy.
    /// </summary>
    public static Build Keeper { get; } = new(520, 1000, 27, 0.38f, 0.8f, 150, 0, 1.6f, 3.5f, 5.6f, 1.36f) { Souls = 1500, Reach = 0.1f };

    /// <summary>
    /// Gets the strength of the Veiled Queen, who glides over the floor and strikes from far.
    /// </summary>
    public static Build Queen { get; } = new(680, 1000, 24, 0.55f, 0.9f, 120, 0, 1.6f, 3.9f, 6.4f, 1.3f) { Souls = 3000, Reach = 0.4f, Beast = Beast.Queen, Tall = 1.9f };

    /// <summary>
    /// Gets the Queen after half of her life, who is quicker.
    /// </summary>
    public static Build Unveiled { get; } = Queen with { WindUp = 0.68f, Pace = 1, JogSpeed = 4.6f };

    /// <summary>
    /// Gets the strength of a knight who guards the throne, and who moves only when the Queen calls.
    /// </summary>
    public static Build Sentinel { get; } = Soldier with { Health = 120, Souls = 90, Size = 1.08f };

    public static Build Guardian { get; } = new(560, 1000, 20, 0.45f, 0.85f, 130, 0, 1.7f, 3.8f, 6, 1.28f) { Souls = 1200 };
}
