namespace PlanetHopper;

public enum OfferKind
{
    Magnet,
    Drone,
    Heart
}

/// <summary>
/// What the disk keeps of a backpack. A gadget without a use count is not bought.
/// </summary>
public sealed record BackpackData(int Purse, bool HasHeart, int BubbleUses, int? MagnetUses, int? DroneUses,
    IReadOnlyList<PlanetRecord>? Records = null);

/// <summary>
/// A gadget, which grows when it is used. The level is zero until the hero has it.
/// </summary>
public sealed class Gadget(int level, int usesForSecondLevel, int usesForThirdLevel)
{
    public const int MaxLevel = 3;

    public int Uses { get; private set; }

    public int Level { get; private set; } = level;

    /// <summary>
    /// Gets how near the next level is, from 0 to 1.
    /// </summary>
    public float Progress => Level switch
    {
        1 => Uses / (float)usesForSecondLevel,
        2 => (Uses - usesForSecondLevel) / (float)(usesForThirdLevel - usesForSecondLevel),
        MaxLevel => 1,
        _ => 0
    };

    public void Unlock()
    {
        Level = Math.Max(Level, 1);
    }

    /// <summary>
    /// Gives back a number of uses, with the level that they are worth.
    /// </summary>
    public void Restore(int uses)
    {
        Unlock();
        // stops at the last level, because a damaged file can hold any number
        for (var i = 0; i < Math.Min(uses, usesForThirdLevel); i++)
        {
            Use();
        }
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

        Uses++;
        var hasGrown = Uses >= (Level == 1 ? usesForSecondLevel : usesForThirdLevel);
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

    private readonly Dictionary<PlanetKind, PlanetRecord> _records = [];

    public Backpack()
    {
    }

    public Backpack(BackpackData data)
    {
        Purse = Math.Max(0, data.Purse);
        MaxHealth += data.HasHeart ? 1 : 0;
        Bubble.Restore(data.BubbleUses);
        // ignores a planet that does not exist, because a damaged file can hold any number
        foreach (var record in (data.Records ?? []).Where(record => record is not null && Enum.IsDefined(record.Planet)))
        {
            _records[record.Planet] = record;
        }

        if (data.MagnetUses is { } magnetUses)
        {
            Magnet.Restore(magnetUses);
        }

        if (data.DroneUses is { } droneUses)
        {
            Drone.Restore(droneUses);
        }
    }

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

    public BackpackData GetData()
    {
        return new BackpackData(
            Purse, IsSold(OfferKind.Heart), Bubble.Uses, Magnet.Level > 0 ? Magnet.Uses : null, Drone.Level > 0 ? Drone.Uses : null, [.. _records.Values]);
    }

    public PlanetRecord? GetRecord(PlanetKind planet)
    {
        return _records.GetValueOrDefault(planet);
    }

    /// <summary>
    /// Keeps the best time and the most coins, which can come from two flights.
    /// </summary>
    public void AddRecord(PlanetRecord record)
    {
        _records[record.Planet] = GetRecord(record.Planet) is { } last
            ? new PlanetRecord(record.Planet, MathF.Min(last.Time, record.Time), Math.Max(last.Coins, record.Coins))
            : record;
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
