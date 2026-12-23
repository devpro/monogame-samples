using Microsoft.Xna.Framework;

namespace PlanetHopper;

public enum AdventureEventKind
{
    Jump,
    Land,
    Spin,
    CrateBroken,
    Coin,
    Fall,
    Won
}

public readonly record struct AdventureEvent(AdventureEventKind Kind, Vector3 Position);

/// <summary>
/// A coin. It stays in its place, or flies when it comes out of a crate.
/// </summary>
public sealed class Coin(Vector3 position, Vector3 velocity, bool isLoose)
{
    public Vector3 Position { get; set; } = position;

    public Vector3 Velocity { get; set; } = velocity;

    public bool IsLoose { get; set; } = isLoose;

    public float Age { get; set; }
}

/// <summary>
/// The rules of the course: the hero, the crates, the coins and the way to the ship.
/// </summary>
public sealed class Adventure
{
    public const float CrateSize = 1;

    private const float SpinReach = 1.9f;
    private const float PullReach = 3;
    private const float TakeReach = 0.8f;
    private const int CoinsInCrate = 5;

    private readonly Random _random;
    private readonly List<Vector3> _crates;
    private readonly List<Coin> _coins;
    private readonly List<AdventureEvent> _events = [];
    private readonly List<BoundingBox> _solids = [];
    private Vector3 _safePlace;

    public Adventure(Random random)
    {
        _random = random;
        Hero = new Hero(Course.Start);
        _safePlace = Course.Start;
        _crates = [.. Course.Crates];
        _coins = [.. Course.Coins.Select(position => new Coin(position, Vector3.Zero, false))];
        TotalCoins = _coins.Count + (_crates.Count * CoinsInCrate);
        FindSolids();
    }

    public Course Course { get; } = new();

    public Hero Hero { get; }

    public IReadOnlyList<Vector3> Crates => _crates;

    public IReadOnlyList<Coin> Coins => _coins;

    /// <summary>
    /// Gets everything that stops the hero at this moment.
    /// </summary>
    public IReadOnlyList<BoundingBox> Solids => _solids;

    public int TotalCoins { get; }

    public int CoinCount { get; private set; }

    public float Time { get; private set; }

    public bool IsWon { get; private set; }

    public IReadOnlyList<AdventureEvent> TakeEvents()
    {
        var events = _events.ToList();
        _events.Clear();
        return events;
    }

    public void Update(Orders orders, float elapsed)
    {
        if (IsWon)
        {
            orders = default;
        }
        else
        {
            Time += elapsed;
        }

        foreach (var platform in Course.Platforms)
        {
            platform.Update(elapsed);
        }

        FindSolids();
        var wasSpinning = Hero.IsSpinning;
        Hero.Update(orders, _solids, elapsed);
        if (Hero.IsSpinning && !wasSpinning)
        {
            Report(AdventureEventKind.Spin, Hero.Position);
        }

        if (Hero.HasJumped)
        {
            Report(AdventureEventKind.Jump, Hero.Position);
        }

        if (Hero.LandingSpeed > 4)
        {
            Report(AdventureEventKind.Land, Hero.Position);
        }

        TouchGround();
        BreakCrates();
        MoveCoins(elapsed);
        if (!IsWon && Vector3.Distance(Hero.Position, Course.Goal) < 2.8f && Hero.IsGrounded)
        {
            IsWon = true;
            Report(AdventureEventKind.Won, Hero.Position);
        }
    }

    /// <summary>
    /// Finds the height of the ground under a point, for its shadow. There is none over the void.
    /// </summary>
    public float? FindGround(Vector3 position)
    {
        var tops = _solids.Where(solid => position.X >= solid.Min.X && position.X <= solid.Max.X
            && position.Z >= solid.Min.Z && position.Z <= solid.Max.Z && solid.Max.Y <= position.Y + 0.1f).Select(solid => solid.Max.Y).ToList();
        return tops.Count == 0 ? null : tops.Max();
    }

    private void Report(AdventureEventKind kind, Vector3 position)
    {
        _events.Add(new AdventureEvent(kind, position));
    }

    private void FindSolids()
    {
        _solids.Clear();
        _solids.AddRange(Course.Solids);
        _solids.AddRange(Course.Platforms.Select(platform => platform.Bounds));
        _solids.AddRange(_crates.Select(crate =>
            new BoundingBox(crate - new Vector3(CrateSize / 2, 0, CrateSize / 2), crate + new Vector3(CrateSize / 2, CrateSize, CrateSize / 2))));
    }

    private void TouchGround()
    {
        var feet = Hero.Position;
        if (Hero.IsGrounded)
        {
            var platform = Course.Platforms.FirstOrDefault(platform => MathF.Abs(platform.Bounds.Max.Y - feet.Y) < 0.1f
                && platform.Bounds.Contains(feet - new Vector3(0, 0.2f, 0)) != ContainmentType.Disjoint);
            platform?.Touch();
            _safePlace = IsSafe(feet) ? feet : _safePlace;
        }
        else if (feet.Y < Course.Bottom)
        {
            Report(AdventureEventKind.Fall, _safePlace);
            Hero.Place(_safePlace);
        }
    }

    /// <summary>
    /// Tells if the ground goes on around a place, and never falls.
    /// </summary>
    private bool IsSafe(Vector3 feet)
    {
        const float margin = 0.6f;
        Vector3[] corners = [new(margin, 0, margin), new(-margin, 0, margin), new(margin, 0, -margin), new(-margin, 0, -margin)];
        return corners.Select(corner => feet + corner).All(point => Course.Solids.Any(solid => MathF.Abs(solid.Max.Y - feet.Y) < 0.1f
            && point.X >= solid.Min.X && point.X <= solid.Max.X && point.Z >= solid.Min.Z && point.Z <= solid.Max.Z));
    }

    private void BreakCrates()
    {
        if (!Hero.IsSpinning)
        {
            return;
        }

        foreach (var crate in _crates.Where(crate => Vector3.Distance(crate, Hero.Position) < SpinReach).ToList())
        {
            _crates.Remove(crate);
            var center = crate + new Vector3(0, CrateSize / 2, 0);
            Report(AdventureEventKind.CrateBroken, center);
            for (var i = 0; i < CoinsInCrate; i++)
            {
                var angle = (i + _random.NextSingle()) * MathHelper.TwoPi / CoinsInCrate;
                var velocity = new Vector3(MathF.Cos(angle) * 3.5f, 5 + (_random.NextSingle() * 2), MathF.Sin(angle) * 3.5f);
                _coins.Add(new Coin(center, velocity, true));
            }
        }
    }

    private void MoveCoins(float elapsed)
    {
        var chest = Hero.Position + new Vector3(0, 0.7f, 0);
        for (var i = _coins.Count - 1; i >= 0; i--)
        {
            var coin = _coins[i];
            coin.Age += elapsed;
            var offset = chest - coin.Position;
            var distance = offset.Length();

            // lets the coins of a crate burst first, then brings them all to the hero
            var isPulled = coin.IsLoose ? coin.Age > 0.45f : distance < PullReach;
            if (isPulled)
            {
                coin.IsLoose = true;
                coin.Age = MathF.Max(coin.Age, 0.5f);
                var speed = 6 + (coin.Age * 14);
                coin.Position += offset / MathF.Max(distance, 0.01f) * MathF.Min(distance, speed * elapsed);
            }
            else if (coin.IsLoose)
            {
                coin.Velocity -= new Vector3(0, 18 * elapsed, 0);
                coin.Position += coin.Velocity * elapsed;
            }

            if (Vector3.Distance(chest, coin.Position) < TakeReach && (!coin.IsLoose || coin.Age > 0.45f))
            {
                _coins.RemoveAt(i);
                CoinCount++;
                Report(AdventureEventKind.Coin, coin.Position);
            }
        }
    }
}
