namespace QuietVale;

public enum StoneKind
{
    Ember,
    Frost,
    Dawn,
    Gale,
    Chime,
    Tide
}

/// <summary>
/// A stone that sings. It gives a spell, and changes the blows of the sword that holds it.
/// </summary>
public sealed class Stone(StoneKind kind, int growth = 0)
{
    public const int LastLevel = 3;

    public StoneKind Kind { get; } = kind;

    /// <summary>
    /// Gets what the stone learned from the fights while it was in the sword.
    /// </summary>
    public int Growth { get; private set; } = growth;

    public int Level => Growth >= 220 ? 3 : Growth >= 70 ? 2 : 1;

    public float Power => 1 + (0.35f * (Level - 1));

    public int Cost => Kind switch
    {
        StoneKind.Ember => 25,
        StoneKind.Frost => 30,
        StoneKind.Gale or StoneKind.Tide => 25,
        _ => 40
    };

    public string Spell => Kind switch
    {
        StoneKind.Ember => "A flame that bursts and burns",
        StoneKind.Frost => "Slows and hurts all around",
        StoneKind.Gale => "Throws everybody back",
        StoneKind.Chime => "Each blow rings twice for a while",
        StoneKind.Tide => "Pulls everybody near, and stuns",
        _ => "Heals the wounds"
    };

    public string SwordGift => Kind switch
    {
        StoneKind.Ember => "The sword burns",
        StoneKind.Frost => "The sword slows",
        StoneKind.Gale => "The sword reaches further",
        StoneKind.Chime => "The third blow rings twice",
        StoneKind.Tide => "Each blow gives more breath",
        _ => "The sword heals its bearer"
    };

    /// <summary>
    /// Adds what a fight teaches, and tells if the stone gets a new level.
    /// </summary>
    public bool Learn(int amount)
    {
        var level = Level;
        Growth += amount;
        return Level > level;
    }
}
