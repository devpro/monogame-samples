namespace StardustSalvage;

public sealed record WeaponData(WeaponKind Kind, int Level, float Experience, float Ammo, int[] Tiers);

public sealed record ProfileData(
    int Cogs, int Glass, int Armor, int Chapter, int Step, bool IsFinished, bool HasBoots, WeaponKind Current,
    IReadOnlyList<WeaponData> Weapons, IReadOnlyList<string> Found);

/// <summary>
/// What the hero owns and how far the tale is. It is kept from one game to the next.
/// </summary>
public sealed class Profile
{
    public const int LastArmor = 3;
    public const int GlassPrice = 1;

    private static readonly int[] s_armorPrices = [400, 900, 1700];

    public Profile()
    {
    }

    public Profile(ProfileData data)
    {
        (Cogs, Glass, Armor, Chapter, Step) = (Math.Max(0, data.Cogs), Math.Max(0, data.Glass), Math.Clamp(data.Armor, 0, LastArmor), Math.Clamp(data.Chapter, 0, Chapters.Last), Math.Max(0, data.Step));
        (IsFinished, HasBoots) = (data.IsFinished, data.HasBoots);
        foreach (var weapon in (data.Weapons ?? []).Where(weapon => Enum.IsDefined(weapon.Kind)).DistinctBy(weapon => weapon.Kind))
        {
            Weapons.Add(new Weapon(weapon.Kind)
            {
                Level = Math.Clamp(weapon.Level, 1, Weapon.LastLevel),
                Experience = weapon.Experience,
                Ammo = weapon.Ammo,
                Tiers = weapon.Tiers is { Length: 3 } ? [.. weapon.Tiers.Select(tier => Math.Clamp(tier, 0, Weapon.LastTier))] : new int[3]
            });
        }

        Found.UnionWith(data.Found ?? []);
        Current = Get(data.Current) ?? Weapons.FirstOrDefault();
    }

    public int Cogs { get; set; }

    /// <summary>
    /// Gets or sets the pieces of starglass, which are rare and make the weapons better.
    /// </summary>
    public int Glass { get; set; }

    public int Armor { get; private set; }

    public int Chapter { get; set; }

    /// <summary>
    /// Gets or sets the number of goals that are reached in the chapter.
    /// </summary>
    public int Step { get; set; }

    public bool IsFinished { get; set; }

    public bool HasBoots { get; set; }

    public List<Weapon> Weapons { get; } = [];

    public Weapon? Current { get; set; }

    /// <summary>
    /// Gets the names of the hidden stars that are found.
    /// </summary>
    public HashSet<string> Found { get; } = [];

    public float MaxHealth => 100 + (30 * Armor);

    public int? ArmorPrice => Armor < LastArmor ? s_armorPrices[Armor] : null;

    /// <summary>
    /// Gets the price of the ammo that is missing in all the weapons.
    /// </summary>
    public int AmmoPrice => (int)MathF.Ceiling(Weapons.Sum(weapon => (1 - (weapon.Ammo / weapon.MaxAmmo)) * (20 + (weapon.Spec.Price * 0.05f))));

    public Weapon? Get(WeaponKind kind)
    {
        return Weapons.Find(weapon => weapon.Kind == kind);
    }

    public Weapon Give(WeaponKind kind)
    {
        if (Get(kind) is { } known)
        {
            return known;
        }

        var weapon = new Weapon(kind);
        Weapons.Add(weapon);
        Weapons.Sort((a, b) => a.Kind.CompareTo(b.Kind));
        Current = weapon;
        return weapon;
    }

    public bool IsOnSale(WeaponKind kind)
    {
        return Get(kind) is null && (IsFinished || WeaponSpec.Get(kind).Chapter <= Chapter);
    }

    public bool BuyWeapon(WeaponKind kind)
    {
        if (!IsOnSale(kind) || !Pay(WeaponSpec.Get(kind).Price))
        {
            return false;
        }

        Give(kind);
        return true;
    }

    public bool BuyAmmo()
    {
        if (AmmoPrice == 0 || Cogs == 0)
        {
            return false;
        }

        // sells a part of the ammo to a hero who cannot pay for all of it, so that nobody stays with empty weapons
        var share = MathF.Min(1, Cogs / (float)AmmoPrice);
        Cogs -= Math.Min(Cogs, AmmoPrice);
        foreach (var weapon in Weapons)
        {
            weapon.Ammo += (weapon.MaxAmmo - weapon.Ammo) * share;
        }

        return true;
    }

    public bool BuyArmor()
    {
        if (ArmorPrice is not { } price || !Pay(price))
        {
            return false;
        }

        Armor++;
        return true;
    }

    public bool BuyUpgrade(Weapon weapon, Upgrade upgrade)
    {
        if (weapon.Tiers[(int)upgrade] >= Weapon.LastTier || Glass < GlassPrice)
        {
            return false;
        }

        Glass -= GlassPrice;
        weapon.Tiers[(int)upgrade]++;
        return true;
    }

    public ProfileData GetData()
    {
        return new ProfileData(
            Cogs, Glass, Armor, Chapter, Step, IsFinished, HasBoots, Current?.Kind ?? WeaponKind.Sparker,
            [.. Weapons.Select(weapon => new WeaponData(weapon.Kind, weapon.Level, weapon.Experience, weapon.Ammo, weapon.Tiers))], [.. Found.Order()]);
    }

    private bool Pay(int price)
    {
        if (Cogs < price)
        {
            return false;
        }

        Cogs -= price;
        return true;
    }
}
