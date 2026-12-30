using Microsoft.Xna.Framework;

namespace PlanetHopper;

public enum AdventureEventKind
{
    Jump,
    JellyBounce,
    Land,
    Spin,
    CrateBroken,
    Coin,
    Fall,
    Bubble,
    Trapped,
    Pop,
    Hit,
    CreatureDefeated,
    Spore,
    SporeGone,
    Hurt,
    Healed,
    Fainted,
    Drone,
    Bought,
    LevelUp,
    MinionDefeated,
    BossAwake,
    Stomp,
    BossHit,
    BossCalmed,
    Swim,
    Splash,
    Geyser,
    MoonSwap,
    SnowballBroken,
    Bell,
    GateOpen,
    Blocked,
    Roll,
    Dive,
    Charge,
    CrystalBroken,
    Throw,
    Returned,
    FloodCalled,
    Inhale,
    Swallowed,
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
/// The rules of the course: the hero and its health, the crates, the coins and the way to the ship.
/// </summary>
public sealed class Adventure
{
    public const float CrateSize = 1;

    private const float SpinReach = 1.9f;
    private const float StallReach = 2.4f;
    private const float TakeReach = 0.8f;
    private const int CoinsInCrate = 5;
    private const int CoinsInCreature = 4;
    private const int CoinsInBoss = 20;
    private const int CoinsToHeal = 10;

    // gives the reach for each level of the magnet, where zero is no magnet
    private static readonly float[] s_pullReach = [3, 6, 8, 10];

    private readonly Random _random;
    private readonly List<Vector3> _crates;
    private readonly List<Coin> _coins;
    private readonly List<AdventureEvent> _events = [];
    private readonly List<BoundingBox> _solids = [];
    private Vector3 _safePlace;
    private float _clock;
    private bool _wasSwimming;
    private bool _hasStarted;

    public Adventure(Random random, Backpack? backpack = null, LevelKind level = LevelKind.Garden)
    {
        _random = random;
        Level = Level.Get(level);
        Planet = Planet.Get(Level.Planet);
        Course = new Course(level);
        Backpack = backpack ?? new Backpack();
        Health = Backpack.MaxHealth;
        Hero = new Hero(Course.Start, Planet.Gravity, Planet.Grip);
        _safePlace = Course.Start;
        _crates = [.. Course.Crates];
        _coins = [.. Course.Coins.Select(position => new Coin(position, Vector3.Zero, false))];
        TotalCoins = _coins.Count + (_crates.Count * CoinsInCrate) + (Course.Creatures.Count * CoinsInCreature) + (Course.BossHome is null ? 0 : CoinsInBoss);
        Wildlife = new Wildlife(Course.Creatures.Select(item => new Creature(item.Kind, item.Home)), Report, Backpack);
        Boss = Course.BossHome is { } home ? CreateBoss(home) : null;
        FindSolids();
    }

    public Level Level { get; }

    public Planet Planet { get; }

    public Course Course { get; }

    public Hero Hero { get; }

    public Wildlife Wildlife { get; }

    /// <summary>
    /// Gets the boss, if the planet has one.
    /// </summary>
    public Boss? Boss { get; }

    /// <summary>
    /// Tells if the hero is at the ship, which leaves only when the boss is calm.
    /// </summary>
    public bool IsAtShip => Hero.IsGrounded && Vector3.Distance(Hero.Position, Course.Goal) < 2.8f;

    public Backpack Backpack { get; }

    public int Health { get; private set; }

    /// <summary>
    /// Tells if the hero stands at the counter of the stall.
    /// </summary>
    public bool IsAtStall => Hero.IsGrounded && !IsWon && Vector3.Distance(Hero.Position, Course.Stall + new Vector3(0, 0, 0.9f)) < StallReach;

    /// <summary>
    /// Gets the time during which nothing hurts the hero.
    /// </summary>
    public float ShieldTime { get; private set; }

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

    /// <summary>
    /// Buys an offer of the stall, and tells if it is done.
    /// </summary>
    public bool Buy(OfferKind kind)
    {
        if (!IsAtStall || !Backpack.Buy(kind))
        {
            return false;
        }

        Health += kind == OfferKind.Heart ? 1 : 0;
        Report(AdventureEventKind.Bought, Hero.Position);
        return true;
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

        // goes on after the end, so that nothing stops in the air
        _clock += elapsed;
        var ground = FindBlock();
        Course.Flood = Boss?.Flood ?? 0;
        Course.Update(_clock, elapsed);
        FindSolids();
        if (ground is not null)
        {
            Hero.Carry(ground.Move, _solids);
        }

        var wasSpinning = Hero.IsSpinning;
        Hero.Update(orders, _solids, elapsed, Course.GetAir(Hero.Position));
        if (Hero.IsSpinning && !wasSpinning)
        {
            Report(AdventureEventKind.Spin, Hero.Position);
        }

        if (Hero.HasJumped)
        {
            Report(Hero.IsSwimming ? AdventureEventKind.Swim : AdventureEventKind.Jump, Hero.Position);
        }

        if (Hero.IsSwimming != _wasSwimming)
        {
            _wasSwimming = Hero.IsSwimming;
            Report(AdventureEventKind.Splash, Hero.Position);
        }

        if (Hero.HasLeftGround && Course.MoonStones.Count > 0)
        {
            Course.SwapMoons();
            FindSolids();
            Report(AdventureEventKind.MoonSwap, Hero.Position);
        }

        if (Hero.LandingSpeed > 4)
        {
            Report(AdventureEventKind.Land, Hero.Position);
        }

        BounceOnJellyfish();
        RideGeyser();
        TouchGround();
        MeetSnowballs();
        RingBells();
        BreakCrates();
        ShieldTime = MathF.Max(0, ShieldTime - elapsed);
        Wildlife.BubbleTarget = Boss?.BubbleTarget;
        // lets the player look around first, because the creatures wait for the first move
        _hasStarted |= orders != default || Vector3.Distance(Hero.Position, Course.Start) > 1;
        if (_hasStarted && Wildlife.Update(Hero, orders.IsBubblePressed, _solids, elapsed, orders.IsDronePressed) is { } source)
        {
            Hurt(source);
        }

        if (Boss?.Update(Hero, _solids, elapsed) is { } place)
        {
            Hurt(place);
        }

        MoveCoins(elapsed);
        if (!IsWon && IsAtShip && Boss is null or { IsCalm: true })
        {
            IsWon = true;
            Backpack.AddRecord(new LevelRecord(Level.Kind, Time, CoinCount));
            Report(AdventureEventKind.Won, Hero.Position);
        }
    }

    /// <summary>
    /// Finds the height of the ground under a point, for its shadow. There is none over the void.
    /// </summary>
    public float? FindGround(Vector3 position)
    {
        return Wildlife.FindGround(_solids, position);
    }

    private Boss CreateBoss(Vector3 home)
    {
        return Planet.Kind switch
        {
            PlanetKind.Gale => new Duskwing(home, Report),
            PlanetKind.Moon => new Hornhush(home, Report),
            PlanetKind.Snow => new OldRime(home, Report),
            PlanetKind.Sea => new BaronPinch(home, Report),
            PlanetKind.Deep => new Lanternmaw(home, Wildlife, Report),
            _ => new Grandmoss(home, Wildlife, Report)
        };
    }

    /// <summary>
    /// Finds the ferry or the raft that carries the hero.
    /// </summary>
    private Block? FindBlock()
    {
        var feet = Hero.Position;
        return Hero.IsGrounded
            ? Course.Blocks.FirstOrDefault(block => block.IsSolid && MathF.Abs(block.Top.Y - feet.Y) < 0.05f
                && feet.X + Hero.HalfWidth > block.Bounds.Min.X && feet.X - Hero.HalfWidth < block.Bounds.Max.X
                && feet.Z + Hero.HalfWidth > block.Bounds.Min.Z && feet.Z - Hero.HalfWidth < block.Bounds.Max.Z)
            : null;
    }

    private void Report(AdventureEventKind kind, Vector3 position)
    {
        _events.Add(new AdventureEvent(kind, position));
        if (kind == AdventureEventKind.CreatureDefeated)
        {
            DropCoins(position, CoinsInCreature);
        }
        else if (kind == AdventureEventKind.BossCalmed)
        {
            DropCoins(position, CoinsInBoss);
        }
    }

    private void Hurt(Vector3 source)
    {
        if (ShieldTime > 0 || IsWon)
        {
            return;
        }

        Health--;
        ShieldTime = 1.6f;
        Report(AdventureEventKind.Hurt, Hero.Position);
        if (Health > 0)
        {
            var away = new Vector2(Hero.Position.X - source.X, Hero.Position.Z - source.Z);
            away = away.LengthSquared() > 0.0001f ? Vector2.Normalize(away) : Vector2.UnitY;
            Hero.Push(new Vector3(away.X * 5, 5, away.Y * 5));
            return;
        }

        // costs only time, as a fall
        (Health, ShieldTime) = (Backpack.MaxHealth, 2.5f);
        Hero.Place(_safePlace);
        Report(AdventureEventKind.Fainted, _safePlace);
    }

    private void FindSolids()
    {
        _solids.Clear();
        _solids.AddRange(Course.Solids);
        _solids.AddRange(Course.Platforms.Select(platform => platform.Bounds));
        _solids.AddRange(Course.Blocks.Where(block => block.IsSolid).Select(block => block.Bounds));
        _solids.AddRange(Boss?.Solids ?? []);
        _solids.AddRange(_crates.Select(crate =>
            new BoundingBox(
                crate - new Vector3(CrateSize / 2, 0, CrateSize / 2),
                crate + new Vector3(CrateSize / 2, CrateSize, CrateSize / 2))));
    }

    private void BounceOnJellyfish()
    {
        var feet = Hero.Position;
        if (Hero.Velocity.Y < 0 && Course.Jellyfish.Any(jellyfish => MathF.Abs(feet.Y - jellyfish.Position.Y) < 0.6f
            && Vector2.Distance(new Vector2(feet.X, feet.Z), new Vector2(jellyfish.Position.X, jellyfish.Position.Z)) < Jellyfish.Radius + Hero.HalfWidth))
        {
            Hero.Bounce(Jellyfish.Speed);
            Report(AdventureEventKind.JellyBounce, feet);
        }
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
        else if (Hero.IsSwimming)
        {
            // keeps a place in the water too, but never next to a creature
            var isQuiet = ShieldTime <= 0 && Wildlife.Creatures.All(creature => Vector3.Distance(creature.Position, feet) > 9) && Boss is not { IsAwake: true };
            _safePlace = isQuiet ? feet : _safePlace;
        }

        if (feet.Y < Course.SeaLevel && Course.Flood > 0.3f)
        {
            // throws the hero up instead of taking it back, so that a rock is always in reach
            Hurt(feet - new Vector3(0, 0, 0.1f));
            Hero.Bounce(12);
            Report(AdventureEventKind.Splash, feet);
        }
        else if (feet.Y < Course.SeaLevel)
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
        // forgets a stone that the tide covers
        return feet.Y > Course.Depth + Course.Tide && corners.Select(corner => feet + corner).All(point => Course.Solids.Any(solid => MathF.Abs(solid.Max.Y - feet.Y) < 0.1f
            && point.X >= solid.Min.X && point.X <= solid.Max.X && point.Z >= solid.Min.Z && point.Z <= solid.Max.Z));
    }

    private void RideGeyser()
    {
        var feet = Hero.Position;
        var geyser = Course.Geysers.FirstOrDefault(geyser => geyser.IsBlowing && feet.Y > geyser.Position.Y - 0.2f && feet.Y < geyser.Position.Y + 2
            && Vector2.Distance(new Vector2(feet.X, feet.Z), new Vector2(geyser.Position.X, geyser.Position.Z)) < Geyser.Radius);
        if (geyser is not null && Hero.Velocity.Y < 12)
        {
            Hero.Bounce(Geyser.Speed);
            Report(AdventureEventKind.Geyser, geyser.Position);
        }
    }

    private void MeetSnowballs()
    {
        var chest = Hero.Position + new Vector3(0, 0.7f, 0);
        foreach (var snowball in Course.Snowballs.ToList())
        {
            var distance = Vector3.Distance(snowball.Position, chest);
            var isBroken = Hero.IsSpinning && distance < Snowball.Radius + SpinReach - 0.6f;
            if (!isBroken && distance > (Snowball.Radius * snowball.Size) + 0.45f)
            {
                continue;
            }

            Course.Break(snowball);
            Report(AdventureEventKind.SnowballBroken, snowball.Position);
            if (!isBroken)
            {
                Hurt(snowball.Position);
            }
        }
    }

    private void RingBells()
    {
        var chest = Hero.Position + new Vector3(0, 0.7f, 0);
        foreach (var gate in Course.Gates)
        {
            var bell = gate.Bells.FirstOrDefault(bell => !bell.IsRung && Vector3.Distance(bell.Position, chest) < Bell.Reach);
            if (!Hero.IsSpinning || bell is null)
            {
                continue;
            }

            bell.Ring();
            Report(AdventureEventKind.Bell, bell.Position);
            if (gate.IsOpen)
            {
                Report(AdventureEventKind.GateOpen, gate.Top - new Vector3(0, Gate.Height / 2, 0));
            }
        }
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
            DropCoins(center, CoinsInCrate);
        }
    }

    private void DropCoins(Vector3 center, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var angle = (i + _random.NextSingle()) * MathHelper.TwoPi / count;
            var velocity = new Vector3(MathF.Cos(angle) * 3.5f, 5 + (_random.NextSingle() * 2), MathF.Sin(angle) * 3.5f);
            _coins.Add(new Coin(center, velocity, true));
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
            var isPulled = coin.IsLoose ? coin.Age > 0.45f : distance < s_pullReach[Backpack.Magnet.Level];
            if (isPulled)
            {
                // counts only the coins that the hero would not have reached without the magnet
                if (!coin.IsLoose && distance > s_pullReach[0] && Backpack.Magnet.Use())
                {
                    Report(AdventureEventKind.LevelUp, Hero.Position);
                }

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
                Backpack.Purse++;
                Report(AdventureEventKind.Coin, coin.Position);
                if (CoinCount % CoinsToHeal == 0 && Health < Backpack.MaxHealth)
                {
                    Health++;
                    Report(AdventureEventKind.Healed, Hero.Position);
                }
            }
        }
    }
}
