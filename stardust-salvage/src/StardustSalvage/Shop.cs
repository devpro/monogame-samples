namespace StardustSalvage;

/// <summary>
/// The choices in the stall: a grid of two columns, with the ammo, the armor and the weapons, then the upgrades of a weapon that the hero has.
/// </summary>
public sealed class Shop(Profile profile)
{
    public const int Ammo = 0;
    public const int Armor = 1;
    public const int FirstWeapon = 2;
    public const int Columns = 2;

    public static int Count => FirstWeapon + WeaponSpec.All.Count;

    public int Chosen { get; private set; } = GetFirst(profile);

    /// <summary>
    /// Gets if the player chooses an upgrade now, and not an article.
    /// </summary>
    public bool IsUpgrading { get; private set; }

    public Upgrade Upgrade { get; private set; }

    public WeaponSpec? Spec => Chosen >= FirstWeapon ? WeaponSpec.All[Chosen - FirstWeapon] : null;

    public Weapon? Weapon => Spec is { } spec ? profile.Get(spec.Kind) : null;

    public void Move(int x, int y)
    {
        if (IsUpgrading)
        {
            Upgrade = (Upgrade)(((int)Upgrade + y + 3) % 3);
            return;
        }

        var (column, row, rows) = (Chosen % Columns, Chosen / Columns, Count / Columns);
        Chosen = ((row + y + rows) % rows * Columns) + ((column + x + Columns) % Columns);
    }

    /// <summary>
    /// Goes back from the upgrades to the articles, and tells if there was something to leave.
    /// </summary>
    public bool Leave()
    {
        var wasUpgrading = IsUpgrading;
        IsUpgrading = false;
        return wasUpgrading;
    }

    /// <summary>
    /// Buys what is chosen, or opens the upgrades of a weapon, and tells if something was bought.
    /// </summary>
    public bool Press()
    {
        if (Spec is null)
        {
            return Chosen == Ammo ? profile.BuyAmmo() : profile.BuyArmor();
        }

        if (Weapon is not { } weapon)
        {
            return profile.BuyWeapon(Spec.Kind);
        }

        if (IsUpgrading)
        {
            return profile.BuyUpgrade(weapon, Upgrade);
        }

        IsUpgrading = true;
        return false;
    }

    /// <summary>
    /// Says what the button does now, or why it does nothing.
    /// </summary>
    public (string Text, bool IsPossible) GetOffer()
    {
        if (Chosen == Ammo)
        {
            return profile.AmmoPrice == 0 ? ("All the weapons are full", false)
                : profile.Cogs == 0 ? ("No cogs left", false)
                : profile.Cogs < profile.AmmoPrice ? ($"Fill a part for {profile.Cogs} cogs", true) : ($"Fill all for {profile.AmmoPrice} cogs", true);
        }

        if (Chosen == Armor)
        {
            return profile.ArmorPrice is { } price ? Pay(price) : ("The best armor is on", false);
        }

        if (Weapon is not { } weapon)
        {
            return profile.IsOnSale(Spec!.Kind) ? Pay(Spec.Price) : ("Not ready yet", false);
        }

        if (!IsUpgrading)
        {
            return ("Choose an upgrade", true);
        }

        return weapon.Tiers[(int)Upgrade] >= Weapon.LastTier ? ("This is the best one", false)
            : profile.Glass < Profile.GlassPrice ? ($"{Profile.GlassPrice - profile.Glass} more glass needed", false) : ($"Upgrade for {Profile.GlassPrice} glass", true);

        (string, bool) Pay(int price)
        {
            return profile.Cogs < price ? ($"{price - profile.Cogs} more cogs needed", false) : ($"Buy for {price} cogs", true);
        }
    }

    /// <summary>
    /// Starts on what the hero needs most: ammo, else a new weapon.
    /// </summary>
    private static int GetFirst(Profile profile)
    {
        var isLow = profile.Weapons.Exists(weapon => weapon.Ammo < weapon.MaxAmmo * 0.5f);
        var next = WeaponSpec.All.FirstOrDefault(spec => profile.IsOnSale(spec.Kind) && spec.Price <= profile.Cogs);
        return isLow || next is null ? Ammo : FirstWeapon + (int)next.Kind;
    }
}
