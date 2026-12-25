using Microsoft.Xna.Framework;

namespace FallenKeep;

/// <summary>
/// What is kept on the disk.
/// </summary>
/// <param name="Rest">The last fire where the knight has rested, or -1 at the start.</param>
/// <param name="IsBlackKnightBeaten">Is false in a file from before the graveyard.</param>
/// <param name="Souls">Is zero in a file from before the souls, as all that follows.</param>
public sealed record JourneyData(
    int Rest, IReadOnlyList<int> LitFires, bool IsGateOpen, bool IsGuardianBeaten, bool IsBlackKnightBeaten = false,
    int Souls = 0, int Health = 0, int Stamina = 0, int Strength = 0, LostSouls? Lost = null);

/// <summary>
/// The souls that wait where the knight has fallen.
/// </summary>
public sealed record LostSouls(float X, float Z, int Count);

/// <summary>
/// What the knight can make stronger at a fire.
/// </summary>
public enum Trait
{
    Health,
    Stamina,
    Strength
}

/// <summary>
/// Remembers how far the knight has come.
/// </summary>
public sealed class Journey(int fires, JourneyData? data = null)
{
    public const int MostSteps = 20;

    private readonly int[] _steps = [.. new[] { data?.Health, data?.Stamina, data?.Strength }.Select(steps => Math.Clamp(steps ?? 0, 0, MostSteps))];
    private readonly SortedSet<int> _lit = [.. (data?.LitFires ?? []).Where(fire => fire >= 0 && fire < fires)];

    public int Rest { get; private set; } = data is not null && data.Rest < fires ? data.Rest : -1;

    public IReadOnlyCollection<int> LitFires => _lit;

    public bool IsGateOpen { get; set; } = data?.IsGateOpen ?? false;

    public bool IsGuardianBeaten { get; set; } = data?.IsGuardianBeaten ?? false;

    public bool IsBlackKnightBeaten { get; set; } = data?.IsBlackKnightBeaten ?? false;

    /// <summary>
    /// Gets the souls that the knight carries.
    /// </summary>
    public int Souls { get; private set; } = Math.Max(0, data?.Souls ?? 0);

    public LostSouls? Lost { get; private set; } = data?.Lost;

    /// <summary>
    /// Gets the souls for the next step, which grow with each step.
    /// </summary>
    public int Price
    {
        get
        {
            var steps = _steps.Sum();
            return 100 + (35 * steps) + (3 * steps * steps);
        }
    }

    /// <summary>
    /// Gets the strength of the knight, with all that he has won.
    /// </summary>
    public Build Build => GetBuild(_steps);

    public bool CanGrow(Trait trait)
    {
        return Souls >= Price && !IsFull(trait);
    }

    public bool IsFull(Trait trait)
    {
        return _steps[(int)trait] >= MostSteps;
    }

    /// <summary>
    /// Pays the price and makes one trait stronger, or does nothing without enough souls.
    /// </summary>
    public bool Grow(Trait trait)
    {
        if (!CanGrow(trait))
        {
            return false;
        }

        Souls -= Price;
        _steps[(int)trait]++;
        return true;
    }

    /// <summary>
    /// Gets the strength that the knight would have after one more step.
    /// </summary>
    public Build Foresee(Trait trait)
    {
        var steps = _steps.ToArray();
        steps[(int)trait]++;
        return GetBuild(steps);
    }

    public void Gain(int souls)
    {
        Souls += souls;
    }

    /// <summary>
    /// Leaves all souls at the place of a fall. Those of the fall before are gone.
    /// </summary>
    public void Lose(Vector2 place)
    {
        (Lost, Souls) = (Souls > 0 ? new LostSouls(place.X, place.Y, Souls) : null, 0);
    }

    /// <summary>
    /// Takes the lost souls back when the knight is close to them, and tells how many.
    /// </summary>
    public int TakeBack(Vector2 place)
    {
        if (Lost is not { } lost || Vector2.Distance(new Vector2(lost.X, lost.Z), place) > 1.6f)
        {
            return 0;
        }

        (Lost, Souls) = (null, Souls + lost.Count);
        return lost.Count;
    }

    public bool IsLit(int fire)
    {
        return _lit.Contains(fire);
    }

    public void Light(int fire)
    {
        _lit.Add(fire);
        Rest = fire;
    }

    /// <summary>
    /// Makes a lit fire the place where the knight comes back.
    /// </summary>
    public void RestAt(int fire)
    {
        if (IsLit(fire))
        {
            Rest = fire;
        }
    }

    public JourneyData ToData()
    {
        return new JourneyData(Rest, [.. _lit], IsGateOpen, IsGuardianBeaten, IsBlackKnightBeaten, Souls, _steps[0], _steps[1], _steps[2], Lost);
    }

    private static Build GetBuild(int[] steps)
    {
        var hero = Build.Hero;
        return hero with { Health = hero.Health + (12 * steps[0]), Stamina = hero.Stamina + (8 * steps[1]), Damage = hero.Damage + (2 * steps[2]) };
    }
}
