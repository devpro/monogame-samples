using Microsoft.Xna.Framework;

namespace StardustSalvage;

public enum EventKind
{
    Jump,
    Land,
    Dash,
    Strike,
    StrikeHit,
    HammerSlam,
    Shot,
    Lob,
    Empty,
    FoeShot,
    Bite,
    FoeHit,
    FoeDown,
    Burst,
    Fire,
    CrateBroken,
    Cog,
    Health,
    Ammo,
    Glass,
    Star,
    Cell,
    HeroHurt,
    HeroDown,
    HeroFell,
    LevelUp,
    GoalDone,
    Music,
    Roar,
    Sand,
    Slam,
    Crash,
    Shield,
    BossDown,
    Spring,
    Splash,
    LampLit,
    LampOut,
    Treasure,
    Saved,
    Coil,
    Return,
    QuestStep,
    QuestDone,
    QuestLost
}

public readonly record struct MissionEvent(EventKind Kind, Vector3 Place, float Value, WeaponKind Weapon);

/// <summary>
/// The rules of one chapter: the hero, the enemies, the shots and the goals. It never uses the screen, the keys or the clock.
/// </summary>
public sealed class Mission
{
    public const float StallReach = 3.4f;
    private const float RailGap = 40;
    private const float BarrelReach = 5;
    private const float RailEnd = 18;

    private const float FallDepth = 15;
    private const float DownTime = 2.4f;
    private const float AimReach = 46;
    private const float StrikeReach = 2.9f;
    private const float SlamReach = 3.8f;

    // is the time from the feet on the ground to the hammer on the ground
    private const float SlamDelay = 0.06f;

    // closes the stall only for an enemy who could strike now, because the game waits while the stall is open
    private const float StallDanger = 9;
    private const float ShipReach = 2.2f;
    private const float BossGift = 0.09f;
    private const float WaterDepth = 1.1f;
    private const float CoilReach = 6;

    private static readonly Vector3 s_shipHalf = new(4, 2, 3);

    private readonly List<MissionEvent> _events = [];
    private readonly HashSet<int> _takenCells = [];
    private Vector3 _safePlace;
    private float _pause;
    private float _sinceShot = 9;
    private float _safeTime;
    private float _strikeDelay;
    private float _slamDelay;
    private float _downLeft;
    private float _shield;
    private bool _hasEmber;
    private readonly Queue<string> _talks = [];

    public Mission(int chapter, Profile profile, Random random)
    {
        (Chapter, Profile, Random, Zone) = (chapter, profile, random, Chapters.Create(chapter));
        var step = Math.Min(profile.Step, Zone.Goals.Count - 1);
        var done = Zone.Goals.Take(step).ToList();
        foreach (var goal in done.Where(goal => goal.Opens is not null))
        {
            Zone.OpenGates.Add(goal.Opens!);
        }

        foreach (var spot in Zone.Lamps)
        {
            var lamp = new Lamp(spot);
            Lamps.Add(lamp);
            if (done.Exists(goal => goal.Kind == GoalKind.Light && goal.Group == spot.Group))
            {
                lamp.Light();
                Zone.OpenGates.Add(spot.Name);
            }
        }

        if (done.Exists(goal => goal.Kind == GoalKind.Cells))
        {
            _takenCells.UnionWith(Enumerable.Range(0, Zone.Cells.Count));
        }

        // leaves out the groups that are beaten, and the ones that come later in the first world
        var groups = Zone.Goals.Skip(step).Select(goal => goal.Group).ToHashSet();
        var doneGroups = done.Select(goal => goal.Group).ToHashSet();
        foreach (var spawn in Zone.Spawns.Where(spawn => !doneGroups.Contains(spawn.Group) && (chapter > 0 || !groups.Contains(spawn.Group)) && !IsFlooded(spawn.Place)))
        {
            Foes.Add(new Foe(spawn, Zone.Strength, random));
        }

        Crates.AddRange(Zone.Crates.Select(place => new Crate(place)));
        Barrels.AddRange(Zone.Barrels.Select(place => new Barrel(place)));
        Errand = new Errand(this);
        Hero = new Hero(Zone.Goals[step].Start);
        UseTreasures();
        Health = profile.MaxHealth;
        _safePlace = Hero.Position;
        profile.Step = step;
        Begin();
        // brings the guardian back for a tale that starts again after its fight
        Friend = Goal == Zone.Goals[^1] ? Boss.Create(Chapter, Zone.Arena) as Guardian : null;
        Zone.Update(0, Boss?.Solids ?? []);
    }

    public int Chapter { get; }

    public Zone Zone { get; }

    /// <summary>
    /// Gets the quest of the friend in this world.
    /// </summary>
    public Errand Errand { get; }

    public Profile Profile { get; }

    public Random Random { get; }

    public Hero Hero { get; }

    public float Health { get; private set; }

    public float Time { get; private set; }

    public List<Foe> Foes { get; } = [];

    public List<Shot> Shots { get; } = [];

    public List<Wave> Waves { get; } = [];

    public List<Crate> Crates { get; } = [];

    public List<Barrel> Barrels { get; } = [];

    public List<Lamp> Lamps { get; } = [];

    public List<Loot> Loots { get; } = [];

    public List<Jukebox> Jukeboxes { get; } = [];

    public Boss? Boss { get; private set; }

    /// <summary>
    /// Gets the guardian that is free of its mask, and stays to look at the hero.
    /// </summary>
    public Guardian? Friend { get; private set; }

    /// <summary>
    /// Gets the places that the beam of the ribbon links in this step.
    /// </summary>
    public List<Vector3> Ribbon { get; } = [];

    public IReadOnlyList<MissionEvent> Events => _events;

    public IReadOnlySet<int> TakenCells => _takenCells;

    public Goal Goal => Zone.Goals[Math.Min(Profile.Step, Zone.Goals.Count - 1)];

    /// <summary>
    /// Gets how much of the goal is done, for example the crates that are broken.
    /// </summary>
    public int Count { get; private set; }

    public bool IsOver { get; private set; }

    public bool IsDown => _downLeft > 0;

    public float SinceHurt { get; private set; } = 9;

    /// <summary>
    /// Gets or sets the talk that waits to be told.
    /// </summary>
    public string? Talk { get; set; }

    /// <summary>
    /// Gets what the weapon points at.
    /// </summary>
    public Target? Aimed { get; private set; }

    /// <summary>
    /// Gets the place in the middle of the view while the player aims freely, or null when the game chooses the target.
    /// </summary>
    public Vector3? AimPoint { get; private set; }

    public Vector3 Muzzle => Hero.Position + new Vector3(0, 1.05f, 0) + (Hero.Facing * 0.8f);

    public bool IsNearStall => Zone.Stalls.Exists(stall => Vector3.Distance(stall, Hero.Position) < StallReach);

    /// <summary>
    /// Gets if the stall can be opened: it is near, and no enemy is.
    /// </summary>
    public bool IsStallOpen => IsNearStall && IsCalm;

    /// <summary>
    /// Gets if the hero can take the ship to another world: he stands beside it, and no enemy is near.
    /// </summary>
    public bool IsShipOpen => Profile.CanTravel && !IsDown && IsCalm
        && Vector3.Distance(Vector3.Clamp(Hero.Position, Zone.Ship - s_shipHalf, Zone.Ship + s_shipHalf), Hero.Position) < ShipReach;

    /// <summary>
    /// Gets if the hero can talk to the friend of this world.
    /// </summary>
    public bool IsFriendOpen => Errand.IsNearFriend && !IsDown && IsCalm;

    private bool IsCalm => !(Boss is { IsAlive: true } boss && IsClose(boss))
        && !Foes.Exists(foe => foe is { IsAlive: true, IsAwake: true } && foe.Kind != FoeKind.Target && IsClose(foe));

    /// <summary>
    /// Gets if an enemy fights now, which wakes the music.
    /// </summary>
    public bool IsFighting => Boss is { IsAlive: true } || Foes.Exists(foe => foe is { IsAlive: true, IsAwake: true } && foe.Kind != FoeKind.Target && Vector3.Distance(foe.Position, Hero.Position) < 40);

    /// <summary>
    /// Gets the number of things that the goal asks for, or zero.
    /// </summary>
    public int Total => Goal.Kind switch
    {
        GoalKind.Smash => 5,
        GoalKind.Cells => Zone.Cells.Count,
        GoalKind.Light => Zone.Lamps.Count(lamp => lamp.Group == Goal.Group),
        GoalKind.Clear => Zone.Spawns.Count(spawn => spawn.Group == Goal.Group),
        _ => 0
    };

    public bool HasTreasure => Profile.Treasures.Contains((Treasure)Chapter);

    /// <summary>
    /// Gets the place to go to now.
    /// </summary>
    public Vector3 Marker
    {
        get
        {
            if (Goal.Kind == GoalKind.Cells)
            {
                return Zone.Cells.Where((_, i) => !_takenCells.Contains(i)).MinBy(cell => Vector3.DistanceSquared(cell, Hero.Position));
            }

            if (Goal.Kind == GoalKind.Light && Lamps.Where(lamp => !lamp.IsLit && lamp.Spot.Group == Goal.Group).MinBy(lamp => Vector3.DistanceSquared(lamp.Position, Hero.Position)) is { } dark)
            {
                return dark.Position;
            }

            if (Goal.Kind == GoalKind.Clear && Foes.Where(foe => foe.IsAlive && foe.Group == Goal.Group).MinBy(foe => Vector3.DistanceSquared(foe.Position, Hero.Position)) is { } near)
            {
                return near.Position;
            }

            // leads to the start of a rail first, because the goal is on the other side of a gap
            if (Goal.Kind == GoalKind.Reach && Hero.Rail is null && Vector3.Distance(Hero.Position, Goal.Place) > RailGap
                && Zone.Rails.Find(rail => Vector3.Distance(rail.Points[^1], Goal.Place) < RailEnd) is { } way)
            {
                return way.Points[0];
            }

            return Boss?.Position ?? Goal.Place;
        }
    }

    private IEnumerable<Target> Targets => Foes.Where(foe => foe.IsAlive).Concat<Target>(Boss is { IsAlive: true } boss ? boss.Parts.Where(part => part.IsAlive).Append(boss) : [])
        .Concat(Barrels.Where(barrel => barrel.IsAlive)).Concat(Crates.Where(crate => crate.IsAlive)).Concat(Lamps.Where(lamp => lamp.IsAlive));

    /// <summary>
    /// Tells something when no other talk waits.
    /// </summary>
    public void TellLater(string talk)
    {
        _talks.Enqueue(talk);
    }

    public void Tell(EventKind kind, Vector3 place, float value = 0, WeaponKind weapon = WeaponKind.Sparker)
    {
        _events.Add(new MissionEvent(kind, place, value, weapon));
    }

    /// <summary>
    /// Forgets the events that are already shown.
    /// </summary>
    public void ClearEvents()
    {
        _events.Clear();
    }

    /// <summary>
    /// Tells if an enemy may attack now. Only a few do it together, so that the player can follow.
    /// </summary>
    public bool MayAttack(Foe foe)
    {
        return !IsDown && Foes.Count(other => other != foe && other.IsAlive && other.WindUp > 0) < 2;
    }

    public void WakeGroup(Foe foe)
    {
        foreach (var other in Foes.Where(other => other.Group == foe.Group && Vector3.Distance(other.Position, foe.Position) < 16))
        {
            other.Hurt(0);
        }
    }

    public void Call(FoeKind kind, Vector3 place)
    {
        var foe = new Foe(new Spawn(kind, place, "called"), Zone.Strength, Random);
        foe.Hurt(0);
        Foes.Add(foe);
    }

    public void HurtHero(float damage, Vector3 from)
    {
        if (IsDown || _shield > 0 || Hero.DashLeft > 0 || IsOver)
        {
            return;
        }

        Health -= damage * MathF.Pow(Zone.Strength, 0.35f) * (Profile.Treasures.Contains(Treasure.Shell) ? 0.75f : 1);
        (_shield, SinceHurt) = (0.7f, 0);
        Tell(EventKind.HeroHurt, Hero.Center, damage);
        var way = Hero.Position - from;
        way.Y = 0;
        if (Hero.Rail is null)
        {
            Hero.Push(((way.LengthSquared() > 0.01f ? Vector3.Normalize(way) : -Hero.Facing) * 7) + new Vector3(0, 4, 0));
        }

        if (Health <= 0)
        {
            Fail();
        }
    }

    public void Update(Orders orders, float elapsed)
    {
        Ribbon.Clear();
        if (IsOver)
        {
            return;
        }

        var before = Time;
        Time += elapsed;
        CarryHero(before);
        Zone.Update(Time, Boss?.Solids ?? []);
        (_shield, SinceHurt, _sinceShot) = (_shield - elapsed, SinceHurt + elapsed, _sinceShot + elapsed);
        if (IsDown)
        {
            _downLeft -= elapsed;
            if (_downLeft <= 0)
            {
                Restart();
            }
        }
        else
        {
            MoveHero(orders, elapsed);
            UpdateWeapon(orders, elapsed);
        }

        foreach (var foe in Foes)
        {
            foe.Update(this, elapsed);
        }

        Foes.RemoveAll(foe => foe.DownTime > 1.4f);
        Boss?.Update(this, elapsed);
        UpdateShots(elapsed);
        UpdateWaves(elapsed);
        UpdateJukeboxes(elapsed);
        UpdateLoots(elapsed);
        Errand.Update(elapsed);
        UpdateTreasures(elapsed);
        Friend?.Rest(this, elapsed);
        CheckGoal();
    }

    public void Heal()
    {
        Health = Profile.MaxHealth;
    }

    /// <summary>
    /// Tells if a place is still under water. Its enemies come when the water is gone.
    /// </summary>
    private bool IsFlooded(Vector3 place)
    {
        return Zone.Water is { } water && place.Y < water.Level - 0.5f && (water.Gate is null || !Zone.OpenGates.Contains(water.Gate));
    }

    private void UseTreasures()
    {
        Hero.GlideFall = Profile.Treasures.Contains(Treasure.Umbrella) ? 1.5f : 2.4f;
        Hero.JumpPower = Profile.Treasures.Contains(Treasure.Slippers) ? 1.15f : 1;
        Hero.MostAirJumps = Profile.Treasures.Contains(Treasure.Spring) ? 2 : 1;
        _hasEmber = Profile.Treasures.Contains(Treasure.Ember);
    }

    private void UpdateTreasures(float elapsed)
    {
        if (!HasTreasure && !IsDown && Zone.Treasure != Vector3.Zero && Vector3.Distance(Zone.Treasure + new Vector3(0, 0.8f, 0), Hero.Center) < 1.8f)
        {
            Profile.Treasures.Add((Treasure)Chapter);
            Tell(EventKind.Treasure, Zone.Treasure + Vector3.Up);
            UseTreasures();
            TellLater(TreasureSpec.GetTalk((Treasure)Chapter));
        }

        // waits for its turn, because a goal can give its own talk at the same moment
        if (Talk is null && _talks.TryDequeue(out var talk))
        {
            Talk = talk;
        }

        if (Profile.Treasures.Contains(Treasure.Sunstone) && !IsDown && SinceHurt > 4 && !IsFighting)
        {
            Health = MathF.Min(Profile.MaxHealth, Health + (Profile.MaxHealth * 0.05f * elapsed));
        }

        if (Profile.Treasures.Contains(Treasure.Toaster))
        {
            foreach (var weapon in Profile.Weapons)
            {
                weapon.Ammo = MathF.Min(weapon.MaxAmmo, weapon.Ammo + (weapon.MaxAmmo * 0.012f * elapsed));
            }
        }
    }

    private void CarryHero(float before)
    {
        if (!Hero.IsGrounded)
        {
            return;
        }

        foreach (var mover in Zone.Movers)
        {
            var box = mover.GetBox(before);
            var feet = Hero.Position;
            if (feet.X > box.Min.X - Hero.HalfWidth && feet.X < box.Max.X + Hero.HalfWidth && feet.Z > box.Min.Z - Hero.HalfWidth && feet.Z < box.Max.Z + Hero.HalfWidth
                && MathF.Abs(feet.Y - box.Max.Y) < 0.1f)
            {
                Hero.Carry(mover.GetPlace(Time) - mover.GetPlace(before));
                return;
            }
        }
    }

    private void MoveHero(Orders orders, float elapsed)
    {
        Hero.Update(orders, Zone, Profile.HasBoots, elapsed);
        if (Hero.HasSprung)
        {
            Tell(EventKind.Spring, Hero.Position);
        }

        if (Hero.HasJumped)
        {
            Tell(EventKind.Jump, Hero.Position);
        }

        if (Hero.LandingSpeed > 4)
        {
            Tell(EventKind.Land, Hero.Position, Hero.LandingSpeed);
        }

        if (Hero.HasDashed)
        {
            Tell(EventKind.Dash, Hero.Center);
        }

        if (Hero.HasStruck)
        {
            Tell(EventKind.Strike, Hero.Center, Hero.Blow.Damage);
            _strikeDelay = Hero.Blow.Impact;
            FaceNearest();
        }

        if (_strikeDelay > 0)
        {
            _strikeDelay -= elapsed;
            ReturnSnowballs(Hero.Center + (Hero.Facing * 1.1f));
            if (_strikeDelay <= 0)
            {
                // hits before the hero, or all around with a blow that turns
                Strike(Hero.Center + (Hero.Facing * (Hero.Blow.IsRound ? 0.3f : 1.3f)), StrikeReach + (Hero.Blow.IsRound ? 0.4f : -0.6f), Hero.Blow.Damage, Hero.Blow.IsRound);
            }
        }

        if (Hero.HasSlammed)
        {
            _slamDelay = SlamDelay;
        }

        if (_slamDelay > 0)
        {
            _slamDelay -= elapsed;
            if (_slamDelay <= 0)
            {
                Tell(EventKind.HammerSlam, Hero.Position + (Hero.Facing * 1.2f));
                Strike(Hero.Center + (Hero.Facing * 0.6f), SlamReach * (Profile.Treasures.Contains(Treasure.Drum) ? 1.7f : 1), Hero.Blow.Slam, true);
            }
        }

        RememberSafePlace(elapsed);
        var isInWater = Hero.Position.Y < Zone.WaterLevel - WaterDepth;
        if (Hero.Rail is null && (isInWater || Hero.Position.Y < _safePlace.Y - FallDepth))
        {
            Tell(isInWater ? EventKind.Splash : EventKind.HeroFell, Hero.Position);
            Tell(EventKind.HeroFell, Hero.Position);
            Hero.Place(_safePlace, Hero.Heading);
            _shield = 0;
            Health -= 12;
            _shield = 1.5f;
            if (Health <= 0)
            {
                Fail();
            }
        }
    }

    private void RememberSafePlace(float elapsed)
    {
        // takes only a place in the middle of something that does not move
        const float margin = 0.8f;
        var feet = Hero.Position;
        var isSafe = Hero.IsGrounded && feet.Y > Zone.WaterLevel - 0.5f && (MathF.Abs(Zone.GetGround(feet.X, feet.Z) - feet.Y) < 0.1f
            || Zone.Blocks.Exists(block => block.Gate is null && block.Stuff != Stuff.Hidden && Zone.IsThere(block) && MathF.Abs(block.Box.Max.Y - feet.Y) < 0.05f
                && feet.X > block.Box.Min.X + margin && feet.X < block.Box.Max.X - margin && feet.Z > block.Box.Min.Z + margin && feet.Z < block.Box.Max.Z - margin));
        _safeTime = isSafe ? _safeTime + elapsed : 0;
        if (_safeTime > 0.25f)
        {
            _safePlace = feet;
        }
    }

    /// <summary>
    /// Turns the hero to what a blow can reach, because it is hard to face something near with a stick.
    /// </summary>
    private void FaceNearest()
    {
        var nearest = Targets.Where(target => IsAhead(target.Center - Hero.Center, target.Radius)).MinBy(target => Vector3.Distance(target.Center, Hero.Center) - target.Radius);
        if (nearest is not null)
        {
            var way = nearest.Center - Hero.Center;
            Hero.Heading = MathF.Atan2(-way.X, -way.Z);
        }

        bool IsAhead(Vector3 way, float radius)
        {
            var flat = new Vector2(way.X, way.Z);
            return way.Length() < StrikeReach + 0.8f + radius && flat.LengthSquared() > 0.01f && Vector2.Dot(Vector2.Normalize(flat), new Vector2(Hero.Facing.X, Hero.Facing.Z)) > 0.1f;
        }
    }

    private bool IsClose(Target target)
    {
        return Vector3.Distance(target.Center, Hero.Center) < StallDanger + target.Radius;
    }

    private void Strike(Vector3 place, float reach, float damage, bool isRound)
    {
        foreach (var target in Targets.Where(target => Vector3.Distance(target.Center, place) < reach + target.Radius).ToList())
        {
            Tell(EventKind.StrikeHit, target.Center, damage);
            Hit(target, 22 * damage * MathF.Pow(Zone.Strength, 0.8f) * (Profile.HasGoldenHammer ? 1.5f : 1), null);
            var away = new Vector3(target.Center.X - Hero.Center.X, 0, target.Center.Z - Hero.Center.Z);
            (target as Foe)?.Push((isRound && away.LengthSquared() > 0.01f ? Vector3.Normalize(away) : Hero.Facing) * 9 * damage);
        }

        ReturnSnowballs(place);
        if (Profile.Treasures.Contains(Treasure.Coil))
        {
            Tell(EventKind.Coil, Hero.Center, CoilReach);
            foreach (var target in Targets.Where(target => target is Foe or StardustSalvage.Boss && Vector3.Distance(target.Center, Hero.Center) < CoilReach + target.Radius).ToList())
            {
                Hit(target, 16 * MathF.Pow(Zone.Strength, 0.8f), null);
            }
        }
    }

    /// <summary>
    /// Sends a snowball back to the one who rolled it.
    /// </summary>
    private void ReturnSnowballs(Vector3 place)
    {
        foreach (var ball in Shots.Where(shot => shot is { Kind: ShotKind.Snowball, IsFoe: true } && Vector3.Distance(shot.Place, place) < StrikeReach + 1).ToList())
        {
            var way = Boss is { } boss ? boss.Position - ball.Place : Hero.Facing;
            way.Y = 0;
            ball.IsOver = true;
            Shots.Add(new Shot(ShotKind.Snowball, ball.Place, Vector3.Normalize(way) * 24, 260 * Zone.Strength / 2.7f) { Life = 3, Goal = Boss });
            Tell(EventKind.Return, ball.Place);
        }
    }

    private void UpdateWeapon(Orders orders, float elapsed)
    {
        _pause -= elapsed;
        // refills the first weapon by itself, so that the hero can always fight
        if (Profile.Get(WeaponKind.Sparker) is { } sparker && _sinceShot > 0.8f)
        {
            sparker.Ammo = MathF.Min(sparker.MaxAmmo, sparker.Ammo + (14 * elapsed));
        }

        (Aimed, AimPoint) = (null, null);
        if (Profile.Current is not null)
        {
            if (orders is { IsAiming: true, Eye: { } eye } && orders.Look != Vector3.Zero)
            {
                AimFreely(eye, Vector3.Normalize(orders.Look));
            }
            else
            {
                Aimed = FindAimed(orders);
            }
        }

        // waits for the end of a blow, because both hands hold the hammer
        if (!orders.IsFiring || Hero.StrikeLeft > 0 || Profile.Current is not { } weapon)
        {
            return;
        }

        if (weapon.Ammo < 1)
        {
            Tell(EventKind.Empty, Hero.Center);
            Profile.Current = Profile.Weapons.Where(other => other.Ammo >= 1).MaxBy(other => other.Kind == WeaponKind.Jukebox ? -1 : (int)other.Kind) ?? weapon;
            _pause = 0.3f;
            return;
        }

        _sinceShot = 0;
        if (weapon.Kind == WeaponKind.Ribbon)
        {
            weapon.Ammo = MathF.Max(0, weapon.Ammo - (22 * elapsed));
            Burn(weapon, elapsed);
            return;
        }

        if (_pause > 0)
        {
            return;
        }

        _pause = weapon.Pause;
        weapon.Ammo--;
        Shoot(weapon, orders);
    }

    /// <summary>
    /// Finds the enemy nearest to the middle of the view. The help is wide, because a stick is less precise than a mouse.
    /// </summary>
    private Target? FindAimed(Orders orders)
    {
        var look = orders.Look == Vector3.Zero ? Hero.Facing : Vector3.Normalize(orders.Look);
        var narrowest = orders.IsAiming ? 0.955f : 0.8f;
        Target? best = null;
        var bestScore = float.MinValue;
        foreach (var target in Targets.Where(target => target.CanBeAimed))
        {
            var way = target.Center - Hero.Center;
            var distance = way.Length();
            if (distance > AimReach || distance < 0.1f)
            {
                continue;
            }

            // looks at the ground plan more than at the height, because the camera looks down
            var flat = Vector2.Dot(Vector2.Normalize(new Vector2(way.X, way.Z)), Vector2.Normalize(new Vector2(look.X, look.Z)));
            var score = flat - (distance * 0.004f) - (target is Barrel or Lamp ? 0.12f : 0);
            if (flat > narrowest - (target.Radius / distance * 0.3f) && score > bestScore && Zone.IsClear(Hero.Center, target.Center))
            {
                (best, bestScore) = (target, score);
            }
        }

        return best;
    }

    /// <summary>
    /// Finds what is in the middle of the view: a target, a wall, the ground, or only air.
    /// </summary>
    private void AimFreely(Vector3 eye, Vector3 look)
    {
        const float length = 60;
        // starts beside the hero, because a thing between the eye and the hero is behind the weapon
        var from = eye + (look * MathF.Max(0, Vector3.Dot(Hero.Center - eye, look) + 0.6f));
        if (Zone.IsInside(from))
        {
            // starts at the weapon in a steep look down, whose line meets the ground before the hero
            from = Muzzle;
        }

        var free = Zone.GetFreeWay(from, look, length);
        // goes on in small steps, because the ground is measured in large ones
        for (var i = 0; i < 20 && free < length && !Zone.IsInside(from + (look * free)); i++)
        {
            free += 0.1f;
        }

        var point = from + (look * free);
        var nearest = free;
        foreach (var target in Targets)
        {
            var along = Vector3.Dot(target.Center - from, look);
            var beside = from + (look * along) - target.Center;
            // accepts a near miss, because the bodies are a little larger than their spheres
            if (along < 0 || along - target.Radius > nearest || beside.Length() > target.Radius + 0.2f)
            {
                continue;
            }

            nearest = MathF.Max(0, along - target.Radius);
            point = target.Center + (beside * 0.8f);
            Aimed = target.CanBeAimed ? target : null;
        }

        AimPoint = point;
    }

    private Vector3 GetAimPoint(Orders orders)
    {
        if (AimPoint is { } free)
        {
            return free;
        }

        if (Aimed is not null)
        {
            return Aimed.Center;
        }

        // shoots flat when nothing is aimed at, because the camera looks at the feet of the hero
        var look = orders.Look == Vector3.Zero ? Hero.Facing : Vector3.Normalize(orders.Look);
        var way = Vector3.Normalize(new Vector3(look.X, MathF.Max(look.Y + 0.25f, -0.2f), look.Z));
        return Muzzle + (way * 30);
    }

    private void Shoot(Weapon weapon, Orders orders)
    {
        var from = Muzzle;
        var point = GetAimPoint(orders);
        var way = Vector3.Normalize(point - from);
        var isMaster = weapon.IsMaster;
        Tell(weapon.Kind is WeaponKind.Popper or WeaponKind.Jukebox ? EventKind.Lob : EventKind.Shot, from, 0, weapon.Kind);
        switch (weapon.Kind)
        {
            case WeaponKind.Sparker:
                for (var i = isMaster ? -1 : 0; i <= (isMaster ? 1 : 0); i++)
                {
                    Shots.Add(new Shot(ShotKind.Bolt, from, Vector3.Transform(way, Matrix.CreateRotationY(i * 0.07f)) * 46, weapon.Damage * (isMaster ? 0.6f : 1)) { Weapon = weapon, Life = 1.2f });
                }

                break;
            case WeaponKind.Popper:
                Shots.Add(Lob(ShotKind.Bomb, from, point, weapon, 3.6f));
                break;
            case WeaponKind.Jukebox:
                Shots.Add(Lob(ShotKind.Record, from, point, weapon, 0));
                break;
            case WeaponKind.Swarm:
                for (var i = 0; i < (isMaster ? 5 : 3); i++)
                {
                    var side = Vector3.Transform(way, Matrix.CreateRotationY((i - 1) * 0.5f)) + new Vector3(0, 0.3f, 0);
                    Shots.Add(new Shot(ShotKind.Bee, from, side * 13, weapon.Damage) { Weapon = weapon, Goal = Aimed, Life = 3 });
                }

                break;
            case WeaponKind.Comet:
                Shots.Add(new Shot(ShotKind.Comet, from, way * 24, weapon.Damage) { Weapon = weapon, Blast = isMaster ? 10 : 6, Life = 3 });
                break;
        }
    }

    private static Shot Lob(ShotKind kind, Vector3 from, Vector3 to, Weapon weapon, float blast)
    {
        const float weight = 22;
        var way = to - from;
        if (way.Length() > 24)
        {
            way *= 24 / way.Length();
        }

        var time = MathHelper.Clamp(way.Length() / 19, 0.4f, 1.2f);
        return new Shot(kind, from, (way / time) + new Vector3(0, weight * time / 2, 0), weapon.Damage) { Weapon = weapon, Weight = weight, Blast = blast };
    }

    private void Burn(Weapon weapon, float elapsed)
    {
        const float reach = 17;
        Ribbon.Add(Muzzle);
        var next = Aimed is { } first && Vector3.Distance(first.Center, Muzzle) < reach + first.Radius ? first : null;
        if (next is null)
        {
            var way = AimPoint is { } point ? Vector3.Normalize(point - Muzzle) : Hero.Facing;
            Ribbon.Add(Muzzle + (way * Zone.GetFreeWay(Muzzle, way, reach)));
            return;
        }

        var reached = new List<Target>();
        for (var i = 0; i < (weapon.IsMaster ? 5 : 3) && next is not null; i++)
        {
            reached.Add(next);
            Ribbon.Add(next.Center);
            var from = next.Center;
            next = Targets.Where(target => target.CanBeAimed && !reached.Contains(target) && Vector3.Distance(target.Center, from) < 8).MinBy(target => Vector3.DistanceSquared(target.Center, from));
        }

        foreach (var target in reached)
        {
            Hit(target, weapon.Damage * (1 + (0.14f * weapon.Tiers[(int)Upgrade.Pace])) * elapsed, weapon);
        }
    }

    private void Hit(Target target, float damage, Weapon? weapon)
    {
        if (!target.IsAlive)
        {
            return;
        }

        var before = target.Health;
        var real = target.Hurt(damage);
        if (target is Crate crate)
        {
            Break(crate);
            return;
        }

        if (target is Lamp lamp)
        {
            Tell(EventKind.LampLit, lamp.Center);
            Zone.OpenGates.Add(lamp.Spot.Name);
            return;
        }

        if (target is Barrel)
        {
            Tell(EventKind.Fire, target.Position);
            Burst(target.Center, BarrelReach, 60 * Zone.Strength, null);
            if (Vector3.Distance(Hero.Center, target.Center) < BarrelReach)
            {
                HurtHero(14, target.Center);
            }

            return;
        }

        Tell(EventKind.FoeHit, target.Center, real);
        if (weapon is not null)
        {
            Learn(weapon, real);
        }

        if (target.IsAlive)
        {
            // drops help each time a boss loses a part of its health, so that a long fight does not end without ammo
            var part = target.MaxHealth * BossGift;
            if (target is Boss && (int)(before / part) > (int)(target.Health / part))
            {
                Throw(LootKind.Ammo, target.Center, 1);
                if (Health < Profile.MaxHealth * 0.6f)
                {
                    Throw(LootKind.Health, target.Center, 1);
                }
            }

            return;
        }

        switch (target)
        {
            case Foe foe:
                Tell(EventKind.FoeDown, foe.Center, foe.Radius);
                Pour(foe.Center, (int)(foe.Spec.Cogs * Zone.Wealth));
                if (foe.Kind == FoeKind.Brute)
                {
                    Throw(LootKind.Glass, foe.Center, 1);
                }
                else if (Random.NextSingle() < 0.22f)
                {
                    Throw(LootKind.Ammo, foe.Center, 1);
                }

                if (Health < Profile.MaxHealth * 0.6f && Random.NextSingle() < 0.4f)
                {
                    Throw(LootKind.Health, foe.Center, 1);
                }

                break;
            case Boss boss:
                Tell(EventKind.BossDown, boss.Center);
                Pour(boss.Center, (int)(300 * Zone.Wealth));
                Throw(LootKind.Glass, boss.Center, 3);
                foreach (var foe in Foes.Where(foe => foe.IsAlive).ToList())
                {
                    Hit(foe, 99999, null);
                }

                Shots.RemoveAll(shot => shot.IsFoe);
                Waves.Clear();
                break;
            default:
                (Boss as NightOwl)?.Answer(this, target);
                Burst(target.Center, 2, 0, null);
                break;
        }
    }

    private void Break(Crate crate)
    {
        Tell(EventKind.CrateBroken, crate.Center);
        Pour(crate.Center, (int)((10 + Random.Next(8)) * Zone.Wealth));
        if (Health < Profile.MaxHealth * 0.8f && Random.NextSingle() < 0.55f)
        {
            Throw(LootKind.Health, crate.Center, 1);
        }
        else if (Profile.Weapons.Count > 1 && Random.NextSingle() < 0.45f)
        {
            Throw(LootKind.Ammo, crate.Center, 1);
        }

        if (Goal.Kind == GoalKind.Smash)
        {
            Count++;
        }
    }

    private void Pour(Vector3 place, int cogs)
    {
        // makes a rich enemy give more pieces, but never so many that they slow the game down
        var pieces = Math.Clamp(cogs / 4, 3, 26);
        for (var i = 0; i < pieces; i++)
        {
            Throw(LootKind.Cog, place, (cogs / pieces) + (i < cogs % pieces ? 1 : 0));
        }
    }

    private void Throw(LootKind kind, Vector3 place, int value)
    {
        var angle = Random.NextSingle() * MathHelper.TwoPi;
        var speed = 1.5f + (Random.NextSingle() * 3.5f);
        Loots.Add(new Loot(kind, place, new Vector3(MathF.Cos(angle) * speed, 5 + (Random.NextSingle() * 4), MathF.Sin(angle) * speed), value));
    }

    private void Burst(Vector3 place, float radius, float damage, Weapon? weapon)
    {
        Tell(EventKind.Burst, place, radius);
        if (damage <= 0)
        {
            return;
        }

        foreach (var target in Targets.Where(target => Vector3.Distance(target.Center, place) < radius + target.Radius).ToList())
        {
            var near = 1 - (0.5f * MathHelper.Clamp((Vector3.Distance(target.Center, place) - target.Radius) / radius, 0, 1));
            Hit(target, damage * near, weapon);
            var way = target.Center - place;
            (target as Foe)?.Push(way.LengthSquared() > 0.01f ? Vector3.Normalize(new Vector3(way.X, 0, way.Z)) * 8 : Vector3.Zero);
        }
    }

    private void UpdateShots(float elapsed)
    {
        for (var i = 0; i < Shots.Count; i++)
        {
            var shot = Shots[i];
            shot.Age += elapsed;
            shot.Life -= elapsed;
            Steer(shot, elapsed);
            // moves in small steps, because a fast bolt would pass through a thin enemy
            var steps = Math.Max(1, (int)MathF.Ceiling(shot.Speed.Length() * elapsed / 0.5f));
            for (var step = 0; step < steps && !shot.IsOver; step++)
            {
                shot.Place += shot.Speed * (elapsed / steps);
                Collide(shot);
            }

            if (shot.Life <= 0 && !shot.IsOver)
            {
                End(shot, null);
            }
        }

        Shots.RemoveAll(shot => shot.IsOver);
    }

    private void Steer(Shot shot, float elapsed)
    {
        shot.Speed -= new Vector3(0, shot.Weight * elapsed, 0);
        if (shot.Kind == ShotKind.Snowball)
        {
            // rolls over the ground
            var floor = Zone.GetFloor(shot.Place + Vector3.Up, 2);
            shot.Place = shot.Place with { Y = (float.IsInfinity(floor) ? shot.Place.Y - 1 : floor) + SnowBear.BallRadius };
        }

        if (shot.Kind == ShotKind.Rocket && shot.Age > 0.7f)
        {
            var way = Vector3.Normalize(Hero.Center - shot.Place);
            // turns less and less, so that a rocket can be led into the ground
            var turn = MathF.Max(0, 2.6f - (shot.Age * 0.6f)) * elapsed;
            shot.Speed = Vector3.Normalize(Vector3.Lerp(Vector3.Normalize(shot.Speed), way, MathF.Min(1, turn))) * 13.5f;
        }

        if (shot.Kind != ShotKind.Bee)
        {
            return;
        }

        if (shot.Goal is not { IsAlive: true, CanBeAimed: true })
        {
            shot.Goal = Targets.Where(target => target.CanBeAimed && target is not Barrel && Vector3.Distance(target.Center, shot.Place) < 18).MinBy(target => Vector3.DistanceSquared(target.Center, shot.Place));
        }

        if (shot.Goal is { } goal && shot.Age > 0.12f)
        {
            var way = Vector3.Normalize(goal.Center - shot.Place);
            shot.Speed = Vector3.Lerp(shot.Speed, way * 19, 1 - MathF.Exp(-7 * elapsed));
        }
    }

    private void Collide(Shot shot)
    {
        if (shot.IsFoe)
        {
            var reach = shot.Kind switch { ShotKind.Dart => 0.55f, ShotKind.Snowball => 1.5f, _ => 0.8f };
            if (!IsDown && Hero.DashLeft <= 0 && Vector3.Distance(shot.Place, Hero.Center) < reach)
            {
                HurtHero(shot.Damage, shot.Place - shot.Speed);
                End(shot, null);
                return;
            }
        }
        else
        {
            foreach (var target in Targets)
            {
                if (Vector3.DistanceSquared(target.Center, shot.Place) < (target.Radius + 0.15f) * (target.Radius + 0.15f))
                {
                    End(shot, target);
                    return;
                }
            }
        }

        if (Zone.IsInside(shot.Place))
        {
            End(shot, null);
        }
    }

    private void End(Shot shot, Target? target)
    {
        shot.IsOver = true;
        if (shot.IsFoe)
        {
            if (shot.Blast > 0)
            {
                Tell(EventKind.Burst, shot.Place, shot.Blast);
                if (Vector3.Distance(shot.Place, Hero.Center) < shot.Blast)
                {
                    HurtHero(shot.Damage, shot.Place);
                }
            }

            return;
        }

        if (shot.Kind == ShotKind.Record)
        {
            var place = shot.Place - (Vector3.Normalize(shot.Speed) * 0.4f);
            var floor = Zone.GetFloor(place);
            Jukeboxes.Add(new Jukebox(floor > place.Y - 8 ? place with { Y = floor } : place, shot.Weapon!.IsMaster ? 10 : 5));
            Tell(EventKind.Music, place);
            return;
        }

        if (shot.Blast > 0)
        {
            Burst(shot.Place, shot.Blast, shot.Damage, shot.Weapon);
            if (shot is { Kind: ShotKind.Bomb, Weapon.IsMaster: true })
            {
                for (var i = 0; i < 4; i++)
                {
                    var angle = (i * MathHelper.PiOver2) + 0.5f;
                    var from = shot.Place + new Vector3(0, 0.4f, 0);
                    Shots.Add(new Shot(ShotKind.Crumb, from, new Vector3(MathF.Cos(angle) * 5, 7, MathF.Sin(angle) * 5), shot.Damage * 0.35f) { Weapon = shot.Weapon, Weight = 22, Blast = 2.4f });
                }
            }
        }
        else if (target is not null)
        {
            if (shot.Kind == ShotKind.Snowball)
            {
                (target as SnowBear)?.Stun(this);
            }

            Hit(target, shot.Damage, shot.Weapon);
        }
    }

    private void UpdateWaves(float elapsed)
    {
        foreach (var wave in Waves)
        {
            wave.Update(elapsed);
            var distance = new Vector2(Hero.Position.X - wave.Center.X, Hero.Position.Z - wave.Center.Z).Length();
            if (!wave.HasHit && MathF.Abs(distance - wave.Radius) < 0.6f && Hero.Position.Y < wave.Center.Y + Wave.Height && Hero.Position.Y > wave.Center.Y - 2)
            {
                wave.HasHit = true;
                HurtHero(wave.Damage, wave.Center);
            }
        }

        Waves.RemoveAll(wave => wave.IsOver);
    }

    private void UpdateJukeboxes(float elapsed)
    {
        foreach (var box in Jukeboxes)
        {
            box.Life -= elapsed;
            foreach (var target in Targets.Where(target => target is (Foe or StardustSalvage.Boss) && Vector3.Distance(target.Center, box.Place) < Jukebox.Reach + target.Radius).ToList())
            {
                target.DanceLeft = MathF.Max(target.DanceLeft, 0.4f);
                // learns while the others dance, because its own blows are weak
                if (Profile.Get(WeaponKind.Jukebox) is { } weapon)
                {
                    Learn(weapon, 6 * elapsed);
                }
            }
        }

        Jukeboxes.RemoveAll(box => box.Life <= 0);
    }

    private void Learn(Weapon weapon, float damage)
    {
        if (weapon.Learn(damage * (Profile.Treasures.Contains(Treasure.Lens) ? 1.6f : 1)))
        {
            Tell(EventKind.LevelUp, Hero.Center, weapon.Level, weapon.Kind);
        }
    }

    private void UpdateLoots(float elapsed)
    {
        foreach (var loot in Loots)
        {
            loot.Age += elapsed;
            var way = Hero.Center - loot.Place;
            var distance = way.Length();
            if (loot.Age > 0.55f && !IsDown && (distance < (Profile.Treasures.Contains(Treasure.Magnet) ? 18 : 7) || loot.Age > 1.5f))
            {
                // flies faster and faster, so that it always arrives
                loot.Place += way / MathF.Max(0.01f, distance) * MathF.Min(distance, (12 + (loot.Age * 9)) * elapsed);
            }
            else
            {
                loot.Speed -= new Vector3(0, 22 * elapsed, 0);
                var next = loot.Place + (loot.Speed * elapsed);
                var floor = Zone.GetFloor(loot.Place) + 0.25f;
                if (next.Y < floor)
                {
                    next.Y = floor;
                    loot.Speed = new Vector3(loot.Speed.X * 0.5f, -loot.Speed.Y * 0.4f, loot.Speed.Z * 0.5f);
                }

                loot.Place = next;
            }

            if (loot.Age > 0.3f && distance < 1.1f)
            {
                Take(loot);
            }
        }

        Loots.RemoveAll(loot => loot.Age > 90);
        for (var i = 0; i < Zone.Stars.Count; i++)
        {
            var star = $"{Chapter}-{i}";
            if (!Profile.Found.Contains(star) && Vector3.Distance(Zone.Stars[i] + new Vector3(0, 0.6f, 0), Hero.Center) < 1.6f)
            {
                Profile.Found.Add(star);
                Profile.Glass += 2;
                Tell(EventKind.Star, Zone.Stars[i]);
            }
        }
    }

    private void Take(Loot loot)
    {
        // marks it to be removed
        loot.Age = 99;
        switch (loot.Kind)
        {
            case LootKind.Cog:
                // gives one more cog for each four, which a small pile rounds up
                Profile.Cogs += Profile.Treasures.Contains(Treasure.Magnet) ? loot.Value + ((loot.Value + 3) / 4) : loot.Value;
                Tell(EventKind.Cog, loot.Place, loot.Value);
                break;
            case LootKind.Health:
                Health = MathF.Min(Profile.MaxHealth, Health + (Profile.MaxHealth * 0.3f));
                Tell(EventKind.Health, loot.Place);
                break;
            case LootKind.Ammo:
                foreach (var weapon in Profile.Weapons)
                {
                    weapon.Ammo = MathF.Min(weapon.MaxAmmo, weapon.Ammo + (weapon.MaxAmmo * 0.2f));
                }

                Tell(EventKind.Ammo, loot.Place);
                break;
            case LootKind.Glass:
                Profile.Glass += loot.Value;
                Tell(EventKind.Glass, loot.Place, loot.Value);
                break;
        }
    }

    private void Fail()
    {
        if (_hasEmber)
        {
            (_hasEmber, Health, _shield) = (false, Profile.MaxHealth * 0.5f, 2);
            Tell(EventKind.Saved, Hero.Center);
            return;
        }

        (Health, _downLeft) = (0, DownTime);
        Tell(EventKind.HeroDown, Hero.Center);
    }

    private void Restart()
    {
        Hero.Place(Goal.Start, Zone.Heading);
        UseTreasures();
        (Health, _shield, _safePlace) = (Profile.MaxHealth, 1.5f, Goal.Start);
        Shots.Clear();
        Waves.Clear();
        Foes.RemoveAll(foe => foe.Group == "called");
        foreach (var foe in Foes)
        {
            foe.Calm();
        }

        if (Boss is not null)
        {
            // gives back some ammo for the next try
            foreach (var weapon in Profile.Weapons)
            {
                weapon.Ammo = MathF.Max(weapon.Ammo, weapon.MaxAmmo * 0.5f);
            }

            Boss = Boss.Create(Chapter, Zone.Arena);
        }
    }

    private void Begin()
    {
        Count = 0;
        Talk = Goal.Talk;
        UseTreasures();
        if (Chapter == 0 && Profile.Step >= 2)
        {
            Profile.Give(WeaponKind.Sparker);
        }

        if (Goal.Kind == GoalKind.Clear && !Foes.Exists(foe => foe.Group == Goal.Group))
        {
            Foes.AddRange(Zone.Spawns.Where(spawn => spawn.Group == Goal.Group).Select(spawn => new Foe(spawn, Zone.Strength, Random)));
        }

        // gives what an earlier world gives, to a tale that starts later
        if (Chapter > 0)
        {
            Profile.Give(WeaponKind.Sparker);
            Profile.HasBoots |= Chapters.GetRank(Chapter) > 1 || Goal == Zone.Goals[^1];
        }

        Friend = Boss as Guardian;
        Boss = Goal.Kind == GoalKind.Boss ? Boss.Create(Chapter, Zone.Arena) : null;
    }

    private void CheckGoal()
    {
        if (IsDown)
        {
            return;
        }

        var goal = Goal;
        var isDone = false;
        switch (goal.Kind)
        {
            case GoalKind.Reach:
                isDone = Hero.IsGrounded && Vector3.Distance(Hero.Position, goal.Place) < goal.Radius;
                break;
            case GoalKind.Smash:
                isDone = Count >= Total;
                break;
            case GoalKind.Clear:
                Count = Total - Foes.Count(foe => foe.IsAlive && foe.Group == goal.Group);
                isDone = Count >= Total;
                break;
            case GoalKind.Cells:
                for (var i = 0; i < Zone.Cells.Count; i++)
                {
                    if (Vector3.Distance(Zone.Cells[i] + new Vector3(0, 0.7f, 0), Hero.Center) < 1.9f && _takenCells.Add(i))
                    {
                        Tell(EventKind.Cell, Zone.Cells[i]);
                    }
                }

                Count = _takenCells.Count;
                isDone = Count >= Total;
                break;
            case GoalKind.Light:
                Count = Lamps.Count(lamp => lamp.IsLit && lamp.Spot.Group == goal.Group);
                isDone = Count >= Total;
                break;
            case GoalKind.Boss:
                // leaves time to see the end of the giant
                isDone = Boss!.DownTime > 3.2f;
                break;
        }

        if (!isDone)
        {
            return;
        }

        if (goal.Opens is not null)
        {
            Zone.OpenGates.Add(goal.Opens);
        }

        Tell(EventKind.GoalDone, Hero.Center);
        if (Profile.Step + 1 >= Zone.Goals.Count)
        {
            IsOver = true;
            return;
        }

        Profile.Step++;
        Begin();
    }
}
