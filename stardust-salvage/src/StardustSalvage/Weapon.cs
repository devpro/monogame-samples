using Microsoft.Xna.Framework;

namespace StardustSalvage;

public enum WeaponKind
{
    Sparker,
    Popper,
    Jukebox,
    Swarm,
    Ribbon,
    Comet
}

public enum Upgrade
{
    Power,
    Pockets,
    Pace
}

/// <summary>
/// What never changes for a weapon. The shop sells it from the world with its rank on, and the training is the damage that gives the next level.
/// </summary>
public sealed record WeaponSpec(
    WeaponKind Kind, string Name, string LastName, int Price, int Rank, float Damage, float Pause, int Ammo, float Training, Color Color, string Hint, string Gift)
{
    public static IReadOnlyList<WeaponSpec> All { get; } =
    [
        new(WeaponKind.Sparker, "Sparker", "Sparkler", 0, 0, 9, 0.17f, 120, 1100, new Color(240, 186, 92), "Fast bolts, good against everything.", "Fires three bolts at once"),
        new(WeaponKind.Popper, "Popper", "Grand Popper", 350, 1, 42, 0.75f, 24, 1000, new Color(226, 122, 84), "Throws a bomb over walls and into groups.", "Each bomb throws four small ones"),
        new(WeaponKind.Jukebox, "Jukebox", "Disco King", 500, 2, 4, 1.6f, 8, 170, new Color(206, 116, 190), "Everybody dances. Even the bosses, for a moment.", "The music plays twice as long"),
        new(WeaponKind.Swarm, "Bee Jar", "Royal Hive", 800, 3, 17, 0.5f, 40, 1700, new Color(224, 198, 84), "Bees that find their target alone.", "Five bees for each shot"),
        new(WeaponKind.Ribbon, "Ribbon", "Long Ribbon", 1300, 4, 58, 0, 260, 2200, new Color(102, 190, 206), "A soft beam that jumps from one enemy to the next.", "Reaches five enemies"),
        new(WeaponKind.Comet, "Comet", "Great Comet", 2200, 6, 210, 1.5f, 10, 2600, new Color(150, 142, 232), "One slow shot. One very large hole.", "The blast is twice as wide")
    ];

    public static WeaponSpec Get(WeaponKind kind)
    {
        return All[(int)kind];
    }
}

/// <summary>
/// A weapon in the bag of the hero. It learns when it hits, up to the fifth level, where it gets a new trick.
/// </summary>
public sealed class Weapon(WeaponKind kind)
{
    public const int LastLevel = 5;
    public const int LastTier = 3;

    public WeaponSpec Spec => WeaponSpec.Get(Kind);

    public WeaponKind Kind { get; } = kind;

    public int Level { get; set; } = 1;

    public float Experience { get; set; }

    public float Ammo { get; set; } = WeaponSpec.Get(kind).Ammo;

    public int[] Tiers { get; set; } = new int[3];

    public bool IsMaster => Level == LastLevel;

    public string Name => IsMaster ? Spec.LastName : Spec.Name;

    public float Damage => Spec.Damage * (1 + (0.32f * (Level - 1))) * (1 + (0.18f * Tiers[(int)Upgrade.Power]));

    public int MaxAmmo => (int)(Spec.Ammo * (1 + (0.1f * (Level - 1))) * (1 + (0.25f * Tiers[(int)Upgrade.Pockets])));

    public float Pause => Spec.Pause / (1 + (0.14f * Tiers[(int)Upgrade.Pace]));

    /// <summary>
    /// Gets what an upgrade changes: the damage, the ammo, or the pace in percent.
    /// </summary>
    public static int GetValue(Weapon weapon, Upgrade upgrade)
    {
        return upgrade switch
        {
            Upgrade.Power => (int)MathF.Round(weapon.Damage),
            Upgrade.Pockets => weapon.MaxAmmo,
            _ => 100 + (14 * weapon.Tiers[(int)Upgrade.Pace])
        };
    }

    /// <summary>
    /// Gets the same weapon with one more upgrade, to show what it would bring.
    /// </summary>
    public Weapon WithUpgrade(Upgrade upgrade)
    {
        var tiers = (int[])Tiers.Clone();
        tiers[(int)upgrade]++;
        return new Weapon(Kind) { Level = Level, Tiers = tiers };
    }

    /// <summary>
    /// Gets the damage that the next level asks for.
    /// </summary>
    public float NextLevel => Spec.Training * MathF.Pow(1.7f, Level - 1);

    /// <summary>
    /// Learns from a hit, and tells if the weapon has reached a new level, which fills it.
    /// </summary>
    public bool Learn(float damage)
    {
        if (IsMaster)
        {
            return false;
        }

        Experience += damage;
        if (Experience < NextLevel)
        {
            return false;
        }

        Experience -= NextLevel;
        Level++;
        Ammo = MaxAmmo;
        return true;
    }
}
