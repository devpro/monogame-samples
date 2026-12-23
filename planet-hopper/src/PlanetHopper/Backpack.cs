namespace PlanetHopper;

public enum OfferKind
{
    Magnet,
    Drone,
    Heart
}

/// <summary>
/// A gadget, which grows when it is used. The level is zero until the hero has it.
/// </summary>
public sealed class Gadget(int level, int usesForSecondLevel, int usesForThirdLevel)
{
    public const int MaxLevel = 3;

    private int _uses;

    public int Level { get; private set; } = level;

    /// <summary>
    /// Gets how near the next level is, from 0 to 1.
    /// </summary>
    public float Progress => Level switch
    {
        1 => _uses / (float)usesForSecondLevel,
        2 => (_uses - usesForSecondLevel) / (float)(usesForThirdLevel - usesForSecondLevel),
        MaxLevel => 1,
        _ => 0
    };

    public void Unlock()
    {
        Level = Math.Max(Level, 1);
    }

    /// <summary>
    /// Counts a use, and tells if the gadget has grown.
    /// </summary>
    public bool Use()
    {
        if (Level is 0 or MaxLevel)
        {
            return false;
        }

        _uses++;
        var hasGrown = _uses >= (Level == 1 ? usesForSecondLevel : usesForThirdLevel);
        Level += hasGrown ? 1 : 0;
        return hasGrown;
    }
}

/// <summary>
/// Holds what the hero keeps from one flight to the next: the coins to spend, the hearts and the gadgets.
/// </summary>
public sealed class Backpack
{
    public const int StartHealth = 4;

    public int Purse { get; set; }

    public int MaxHealth { get; private set; } = StartHealth;

    public Gadget Bubble { get; } = new(1, 3, 7);

    public Gadget Magnet { get; } = new(0, 8, 20);

    public Gadget Drone { get; } = new(0, 2, 5);

    public static int GetPrice(OfferKind kind)
    {
        return kind switch
        {
            OfferKind.Magnet => 15,
            OfferKind.Drone => 25,
            _ => 20
        };
    }

    public bool IsSold(OfferKind kind)
    {
        return kind switch
        {
            OfferKind.Magnet => Magnet.Level > 0,
            OfferKind.Drone => Drone.Level > 0,
            _ => MaxHealth > StartHealth
        };
    }

    /// <summary>
    /// Pays for an offer. Changes nothing when it is sold or too expensive.
    /// </summary>
    public bool Buy(OfferKind kind)
    {
        if (IsSold(kind) || Purse < GetPrice(kind))
        {
            return false;
        }

        Purse -= GetPrice(kind);
        switch (kind)
        {
            case OfferKind.Magnet:
                Magnet.Unlock();
                break;
            case OfferKind.Drone:
                Drone.Unlock();
                break;
            default:
                MaxHealth++;
                break;
        }

        return true;
    }
}
