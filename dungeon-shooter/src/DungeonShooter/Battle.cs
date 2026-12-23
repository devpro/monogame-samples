using Microsoft.Xna.Framework;

namespace DungeonShooter;

public enum BattleEventKind
{
    Shot,
    Impact,
    MonsterAwake,
    MonsterAttack,
    MonsterHurt,
    MonsterDeath,
    Explosion,
    PlayerHurt,
    Pickup,
    DoorOpened
}

/// <summary>
/// Something to show or to play. The monster is set when the event is about one.
/// </summary>
public readonly record struct BattleEvent(BattleEventKind Kind, Vector3 Position, Monster? Monster = null);

/// <summary>
/// The rules of the fight on one floor.
/// </summary>
public sealed class Battle
{
    public const int LastDepth = 3;
    public const float RiseTime = 1.3f;
    public const float AttackTime = 0.9f;
    public const float DoorTime = 1.2f;

    private const float StrikeTime = 0.45f;
    private const float HurtTime = 0.35f;
    private const float SightDistance = 17;
    private const float GroupDistance = 12;
    private const int HearingDistance = 9;
    private const float CastDistance = 20;
    private const float ShotRange = 80;
    private const float OrbSpeed = 22;
    private const float FireSpeed = 11;
    private const float BlastRadius = 4.2f;
    private const float BarrelDamage = 90;

    private readonly Random _random;
    private readonly List<Monster> _monsters = [];
    private readonly List<Projectile> _projectiles = [];
    private readonly List<Pickup> _pickups = [];
    private readonly List<Barrel> _barrels = [];
    private readonly List<BattleEvent> _events = [];
    private int[,] _distances;
    private Point _playerTile;
    private float _reload;
    private float? _doorTime;

    public Battle(Random random, int depth, Player player)
    {
        _random = random;
        Depth = depth;
        Level = Level.Generate(random);
        Player = player;
        Player.Enter(Level.Start, GetHeading(Level.FindWayOut() - Level.Start));
        _playerTile = Level.GetTile(Player.Position);
        _distances = Level.MeasureDistances(_playerTile);
        Fill();
    }

    public int Depth { get; }

    public Level Level { get; }

    public Player Player { get; }

    public IReadOnlyList<Monster> Monsters => _monsters;

    public IReadOnlyList<Projectile> Projectiles => _projectiles;

    public IReadOnlyList<Pickup> Pickups => _pickups;

    public IReadOnlyList<Barrel> Barrels => _barrels;

    public Monster? King => _monsters.Find(monster => monster.Kind == MonsterKind.King);

    /// <summary>
    /// Gets how far the door is open, from 0 to 1.
    /// </summary>
    public float DoorOpening => _doorTime is { } time ? MathHelper.Clamp(time / DoorTime, 0, 1) : 0;

    public bool IsWon => _doorTime >= DoorTime;

    public static float GetHeading(Vector2 direction)
    {
        return MathF.Atan2(-direction.X, -direction.Y);
    }

    public IReadOnlyList<BattleEvent> TakeEvents()
    {
        var events = _events.ToList();
        _events.Clear();
        return events;
    }

    public void Update(Orders orders, float elapsed)
    {
        if (_doorTime is not null)
        {
            _doorTime += elapsed;
            return;
        }

        if (Player.IsAlive)
        {
            Player.Move(orders, Level, _barrels, elapsed);
            Player.Select(orders);
            Fire(orders.IsFiring, elapsed);
            Collect();
            OpenDoor();
        }

        var tile = Level.GetTile(Player.Position);
        if (tile != _playerTile)
        {
            _playerTile = tile;
            _distances = Level.MeasureDistances(tile);
        }

        // copies the list, because the king calls new monsters
        foreach (var monster in _monsters.ToList())
        {
            Update(monster, elapsed);
        }

        Separate();
        MoveProjectiles(elapsed);
        BurnBarrels(elapsed);
    }

    private static float Distance(Vector3 position, Vector2 other)
    {
        return Vector2.Distance(new Vector2(position.X, position.Z), other);
    }

    private static Vector3 ToWorld(Vector2 position, float height)
    {
        return new Vector3(position.X, height, position.Y);
    }

    /// <summary>
    /// Finds where a line meets an upright cylinder that stands on the floor.
    /// </summary>
    private static float? FindHit(Vector3 origin, Vector3 direction, Vector2 center, float radius, float height)
    {
        var flat = new Vector2(direction.X, direction.Z);
        var offset = new Vector2(origin.X, origin.Z) - center;
        var a = flat.LengthSquared();
        var b = Vector2.Dot(offset, flat);
        var c = offset.LengthSquared() - (radius * radius);
        var root = (b * b) - (a * c);
        if (a < 0.0001f || root < 0)
        {
            return null;
        }

        var enter = MathF.Max(0, (-b - MathF.Sqrt(root)) / a);
        var leave = (-b + MathF.Sqrt(root)) / a;
        var (from, to) = (origin.Y + (direction.Y * enter), origin.Y + (direction.Y * leave));
        return leave < 0 || MathF.Min(from, to) > height || MathF.Max(from, to) < 0 ? null : enter;
    }

    private void Fill()
    {
        if (Depth == 1)
        {
            _pickups.Add(new Pickup(PickupKind.Repeater, Level.GetCenter(Level.Rooms[1].Center)));
        }
        else if (Depth == 2)
        {
            _pickups.Add(new Pickup(PickupKind.Staff, Level.GetCenter(Level.Rooms[1].Center)));
        }

        if (Depth == LastDepth)
        {
            _monsters.Add(new Monster(MonsterKind.King, Level.GetCenter(Level.KeyRoom.Center)));
        }
        else
        {
            _pickups.Add(new Pickup(PickupKind.Key, Level.GetCenter(Level.KeyRoom.Center)));
        }

        foreach (var room in Level.Rooms.Skip(1))
        {
            var tiles = GetFreeTiles(room);
            var count = (Depth == 1 ? 2 : 3) + (room == Level.KeyRoom && Depth < LastDepth ? 1 : 0);
            for (var i = 0; i < count && tiles.TryPop(out var tile); i++)
            {
                _monsters.Add(new Monster(PickKind(), Level.GetCenter(tile)) { Heading = _random.NextSingle() * MathHelper.TwoPi });
            }

            foreach (var kind in new[] { PickupKind.Health, PickupKind.Ammo })
            {
                if (_random.Next(10) < 7 && tiles.TryPop(out var tile))
                {
                    _pickups.Add(new Pickup(kind, Level.GetCenter(tile)));
                }
            }

            for (var i = _random.Next(3); i > 0 && tiles.TryPop(out var tile); i--)
            {
                _barrels.Add(new Barrel(Level.GetCenter(tile)));
            }
        }
    }

    private Stack<Point> GetFreeTiles(Rectangle room)
    {
        var tiles = new List<Point>();
        for (var x = room.Left; x < room.Right; x++)
        {
            for (var y = room.Top; y < room.Bottom; y++)
            {
                var tile = new Point(x, y);
                var isNearCenter = Math.Abs(x - room.Center.X) + Math.Abs(y - room.Center.Y) < 2;
                if (Level.IsFree(tile) && !isNearCenter
                    && Vector2.Distance(Level.GetCenter(tile), Level.Door.Position) > Level.TileSize * 2)
                {
                    tiles.Add(tile);
                }
            }
        }

        var shuffled = tiles.ToArray();
        _random.Shuffle(shuffled);
        return new Stack<Point>(shuffled);
    }

    private MonsterKind PickKind()
    {
        var roll = _random.Next(10) + ((Depth - 1) * 2);
        return roll switch
        {
            < 5 => MonsterKind.Minion,
            < 8 => MonsterKind.Rogue,
            < 11 => MonsterKind.Mage,
            _ => MonsterKind.Warrior
        };
    }

    private void Fire(bool isFiring, float elapsed)
    {
        // keeps a part of the delay, so that the pace does not depend on the frame rate
        _reload = MathF.Max(_reload - elapsed, isFiring ? -elapsed : 0);
        if (!isFiring || _reload > 0 || !Player.UseAmmo())
        {
            return;
        }

        var weapon = Weapon.Get(Player.Weapon);
        _reload += weapon.Interval;
        _events.Add(new BattleEvent(BattleEventKind.Shot, Player.Eye));
        WakeAround();
        if (Player.Weapon == WeaponKind.Staff)
        {
            _projectiles.Add(new Projectile(
                Player.Eye + (Player.Aim * 0.6f) - new Vector3(0, 0.15f, 0), Player.Aim * OrbSpeed, weapon.Damage, true));
            return;
        }

        var spread = new Vector3(_random.NextSingle() - 0.5f, _random.NextSingle() - 0.5f, _random.NextSingle() - 0.5f) * 2 * weapon.Spread;
        Shoot(Player.Eye, Vector3.Normalize(Player.Aim + spread), weapon.Damage);
    }

    private void Shoot(Vector3 origin, Vector3 direction, float damage)
    {
        var distance = MeasureShot(origin, direction, ShotRange);
        Monster? target = null;
        foreach (var monster in _monsters.Where(monster => monster.IsAlive))
        {
            if (FindHit(origin, direction, monster.Position, monster.Stats.Radius + 0.1f, monster.Stats.Height)
                is { } hit && hit < distance)
            {
                (distance, target) = (hit, monster);
            }
        }

        Barrel? barrel = null;
        foreach (var candidate in _barrels)
        {
            if (FindHit(origin, direction, candidate.Position, Barrel.Radius, Barrel.Height) is { } hit && hit < distance)
            {
                (distance, target, barrel) = (hit, null, candidate);
            }
        }

        _events.Add(new BattleEvent(BattleEventKind.Impact, origin + (direction * distance)));
        if (target is not null)
        {
            Hurt(target, damage);
        }
        else if (barrel is not null)
        {
            barrel.Fuse ??= 0.15f;
        }
    }

    /// <summary>
    /// Measures how far a shot goes before a wall, the floor, the ceiling or an obstacle.
    /// </summary>
    private float MeasureShot(Vector3 origin, Vector3 direction, float range)
    {
        var flat = new Vector2(direction.X, direction.Z);
        var distance = Level.CastRay(new Vector2(origin.X, origin.Z), flat, range);
        if (direction.Y != 0)
        {
            distance = MathF.Min(distance, ((direction.Y > 0 ? Level.Height : 0) - origin.Y) / direction.Y);
        }

        foreach (var obstacle in Level.Obstacles)
        {
            distance = MathF.Min(distance, FindHit(origin, direction, obstacle.Position, obstacle.Radius, obstacle.Height) ?? range);
        }

        return distance;
    }

    private void Hurt(Monster monster, float damage)
    {
        if (!monster.IsAlive)
        {
            return;
        }

        monster.Health -= damage;
        var position = ToWorld(monster.Position, monster.Stats.Height * 0.6f);
        if (monster.Health <= 0)
        {
            Enter(monster, MonsterState.Dead);
            _events.Add(new BattleEvent(BattleEventKind.MonsterDeath, position, monster));
            Drop(monster);
            return;
        }

        _events.Add(new BattleEvent(BattleEventKind.MonsterHurt, position, monster));
        if (monster.State == MonsterState.Asleep)
        {
            Wake(monster);
        }
        else if (monster.State == MonsterState.Chasing && _random.NextSingle() < damage / monster.Stats.Health * 2)
        {
            Enter(monster, MonsterState.Hurt);
        }
    }

    private void Drop(Monster monster)
    {
        if (monster.Kind == MonsterKind.King)
        {
            _pickups.Add(new Pickup(PickupKind.Key, monster.Position));
        }
        else if (_random.Next(4) == 0)
        {
            _pickups.Add(new Pickup(_random.Next(3) == 0 ? PickupKind.Health : PickupKind.Ammo, monster.Position));
        }
    }

    private void Collect()
    {
        for (var i = _pickups.Count - 1; i >= 0; i--)
        {
            var pickup = _pickups[i];
            if (Vector2.Distance(pickup.Position, Player.Position) < 1.2f && Player.Take(pickup.Kind))
            {
                _pickups.RemoveAt(i);
                _events.Add(new BattleEvent(BattleEventKind.Pickup, ToWorld(pickup.Position, 1)));
            }
        }
    }

    private void OpenDoor()
    {
        if (Player.HasKey && Vector2.Distance(Player.Position, Level.Door.Position) < 2.2f)
        {
            _doorTime = 0;
            _events.Add(new BattleEvent(BattleEventKind.DoorOpened, ToWorld(Level.Door.Position, 1)));
        }
    }

    private void WakeAround()
    {
        foreach (var monster in _monsters.Where(monster => monster.State == MonsterState.Asleep))
        {
            var tile = Level.GetTile(monster.Position);
            if (_distances[tile.X, tile.Y] is >= 0 and <= HearingDistance)
            {
                Wake(monster);
            }
        }
    }

    /// <summary>
    /// Wakes a monster and the ones around it, so that the player meets a group.
    /// </summary>
    private void WakeGroup(Monster monster)
    {
        foreach (var other in _monsters.Where(other => other.State == MonsterState.Asleep
            && Vector2.Distance(other.Position, monster.Position) < GroupDistance
            && Level.HasLineOfSight(other.Position, monster.Position)).ToList())
        {
            Wake(other);
        }
    }

    private void Wake(Monster monster)
    {
        Enter(monster, MonsterState.Rising);
        _events.Add(new BattleEvent(BattleEventKind.MonsterAwake, ToWorld(monster.Position, 1), monster));
    }

    private static void Enter(Monster monster, MonsterState state)
    {
        (monster.State, monster.StateTime, monster.HasStruck) = (state, 0, false);
    }

    private void Update(Monster monster, float elapsed)
    {
        monster.StateTime += elapsed;
        monster.Reload -= elapsed;
        var offset = Player.Position - monster.Position;
        var distance = offset.Length();
        switch (monster.State)
        {
            case MonsterState.Asleep:
                if (Player.IsAlive && distance < SightDistance && Level.HasLineOfSight(monster.Position, Player.Position))
                {
                    WakeGroup(monster);
                }

                break;
            case MonsterState.Rising:
                Turn(monster, offset, elapsed);
                if (monster.StateTime > RiseTime)
                {
                    Enter(monster, MonsterState.Chasing);
                    // waits a little, so that a group does not attack all at once
                    monster.Reload = _random.NextSingle();
                }

                break;
            case MonsterState.Hurt:
                if (monster.StateTime > HurtTime)
                {
                    Enter(monster, MonsterState.Chasing);
                }

                break;
            case MonsterState.Chasing:
                Chase(monster, offset, distance, elapsed);
                break;
            case MonsterState.Attacking:
                Turn(monster, offset, elapsed * 0.4f);
                if (monster.StateTime > StrikeTime && !monster.HasStruck)
                {
                    monster.HasStruck = true;
                    Strike(monster, offset, distance);
                }

                if (monster.StateTime > AttackTime)
                {
                    Enter(monster, MonsterState.Chasing);
                }

                break;
        }
    }

    private void Chase(Monster monster, Vector2 offset, float distance, float elapsed)
    {
        if (!Player.IsAlive)
        {
            return;
        }

        var isSeen = Level.HasLineOfSight(monster.Position, Player.Position);
        var canCast = monster.Kind is MonsterKind.Mage or MonsterKind.King && isSeen && distance < CastDistance && monster.Reload <= 0;
        if ((isSeen && distance < monster.Stats.Reach) || canCast)
        {
            Enter(monster, MonsterState.Attacking);
            _events.Add(new BattleEvent(BattleEventKind.MonsterAttack, ToWorld(monster.Position, 1.5f), monster));
            return;
        }

        if (monster.Kind == MonsterKind.King && !monster.HasCalled && monster.Health < monster.Stats.Health / 2)
        {
            monster.HasCalled = true;
            CallHelp(monster);
        }

        // keeps a mage at a distance, where its fire can be avoided
        var isFarEnough = monster.Kind == MonsterKind.Mage && isSeen && distance < 9;
        var direction = isFarEnough ? Vector2.Zero : FindWay(monster, offset, distance);
        Turn(monster, isFarEnough ? offset : direction, elapsed);
        monster.Position += direction * monster.Stats.Speed * elapsed;
    }

    /// <summary>
    /// Finds the direction to the player: straight when nothing is in the way, or else from tile to tile.
    /// </summary>
    private Vector2 FindWay(Monster monster, Vector2 offset, float distance)
    {
        var tile = Level.GetTile(monster.Position);
        if (Level.IsWall(tile) || Level.CanWalk(monster.Position, Player.Position, monster.Stats.Radius))
        {
            return offset / MathF.Max(distance, 0.01f);
        }

        var best = tile;
        foreach (var next in Level.Sides.Select(step => tile + step).Where(next => Level.IsFree(next)))
        {
            var isNearer = _distances[next.X, next.Y] >= 0
                && (_distances[best.X, best.Y] < 0 || _distances[next.X, next.Y] < _distances[best.X, best.Y]);
            best = isNearer ? next : best;
        }

        var way = Level.GetCenter(best) - monster.Position;
        return way.LengthSquared() < 0.0001f ? Vector2.Zero : Vector2.Normalize(way);
    }

    private static void Turn(Monster monster, Vector2 direction, float elapsed)
    {
        if (direction != Vector2.Zero)
        {
            var turn = MathHelper.WrapAngle(GetHeading(direction) - monster.Heading);
            monster.Heading = MathHelper.WrapAngle(monster.Heading + (turn * (1 - MathF.Exp(-10 * elapsed))));
        }
    }

    private void Strike(Monster monster, Vector2 offset, float distance)
    {
        var stats = monster.Stats;
        var isInReach = distance < stats.Reach + 0.4f && Level.HasLineOfSight(monster.Position, Player.Position);
        if (isInReach)
        {
            HurtPlayer(stats.Damage);
        }
        else if (monster.Kind is MonsterKind.Mage or MonsterKind.King)
        {
            var isKing = monster.Kind == MonsterKind.King;
            var origin = ToWorld(monster.Position, isKing ? 2.4f : 1.6f);
            var aim = Vector3.Normalize(Player.Eye - new Vector3(0, 0.3f, 0) - origin);
            foreach (var angle in isKing ? new[] { -0.28f, 0, 0.28f } : [0])
            {
                var direction = Vector3.TransformNormal(aim, Matrix.CreateRotationY(angle));
                _projectiles.Add(new Projectile(
                    origin + (direction * stats.Radius), direction * FireSpeed, MonsterStats.Get(MonsterKind.Mage).Damage, false));
            }
        }

        monster.Reload = monster.Kind == MonsterKind.King ? 1.6f : 1.4f + _random.NextSingle();
    }

    private void CallHelp(Monster king)
    {
        foreach (var side in Level.Sides)
        {
            var position = king.Position + (side.ToVector2() * 3);
            if (Level.IsFree(Level.GetTile(position)))
            {
                var minion = new Monster(MonsterKind.Minion, position);
                _monsters.Add(minion);
                Wake(minion);
            }
        }
    }

    private void HurtPlayer(float damage)
    {
        if (Player.IsAlive && _doorTime is null)
        {
            Player.Suffer(damage);
            _events.Add(new BattleEvent(BattleEventKind.PlayerHurt, Player.Eye));
        }
    }

    /// <summary>
    /// Keeps the monsters apart from each other, from the player and from the walls.
    /// </summary>
    private void Separate()
    {
        var awake = _monsters.Where(monster => monster.State is not (MonsterState.Dead or MonsterState.Asleep)).ToList();
        for (var i = 0; i < awake.Count; i++)
        {
            for (var j = i + 1; j < awake.Count; j++)
            {
                var (a, b) = (awake[i], awake[j]);
                var pushed = Level.PushAway(a.Position, b.Position, a.Stats.Radius + b.Stats.Radius);
                var push = (pushed - a.Position) / 2;
                a.Position += push;
                b.Position -= push;
            }
        }

        foreach (var monster in awake)
        {
            var position = Level.PushAway(monster.Position, Player.Position, monster.Stats.Radius + Player.Radius);
            foreach (var barrel in _barrels)
            {
                position = Level.PushAway(position, barrel.Position, monster.Stats.Radius + Barrel.Radius);
            }

            // keeps the king out of the walls like the others, but lets it through the corridors
            monster.Position = Level.KeepOut(position, MathF.Min(0.9f, monster.Stats.Radius));
        }
    }

    private void MoveProjectiles(float elapsed)
    {
        for (var i = _projectiles.Count - 1; i >= 0; i--)
        {
            var projectile = _projectiles[i];
            var speed = projectile.Velocity.Length();
            var direction = projectile.Velocity / speed;
            var step = speed * elapsed;
            var distance = MeasureShot(projectile.Position, direction, step);
            var hasHit = distance < step;
            if (projectile.IsFromPlayer)
            {
                hasHit |= _monsters.Any(monster => monster.IsAlive
                    && FindHit(projectile.Position, direction, monster.Position, monster.Stats.Radius + 0.2f, monster.Stats.Height)
                        < distance);
                hasHit |= _barrels.Any(barrel =>
                    FindHit(projectile.Position, direction, barrel.Position, Barrel.Radius, Barrel.Height) < distance);
            }
            else if (FindHit(projectile.Position, direction, Player.Position, Player.Radius + 0.15f, 1.9f) < distance)
            {
                hasHit = true;
                HurtPlayer(projectile.Damage);
            }

            projectile.Position += direction * distance;
            if (!hasHit)
            {
                continue;
            }

            _projectiles.RemoveAt(i);
            if (projectile.IsFromPlayer)
            {
                Explode(projectile.Position, projectile.Damage);
            }
            else
            {
                _events.Add(new BattleEvent(BattleEventKind.Impact, projectile.Position));
            }
        }
    }

    private void BurnBarrels(float elapsed)
    {
        foreach (var barrel in _barrels.Where(barrel => barrel.Fuse is not null).ToList())
        {
            barrel.Fuse -= elapsed;
            if (barrel.Fuse <= 0)
            {
                _barrels.Remove(barrel);
                Explode(ToWorld(barrel.Position, 0.8f), BarrelDamage);
            }
        }
    }

    private void Explode(Vector3 position, float damage)
    {
        _events.Add(new BattleEvent(BattleEventKind.Explosion, position));
        foreach (var monster in _monsters.Where(monster => monster.IsAlive).ToList())
        {
            var share = GetBlast(position, monster.Position, monster.Stats.Radius);
            if (share > 0)
            {
                Hurt(monster, damage * share);
            }
        }

        // burns the player less, because the staff is hard to use at close range
        HurtPlayerByBlast(damage * 0.4f * GetBlast(position, Player.Position, Player.Radius));
        foreach (var barrel in _barrels.Where(barrel => GetBlast(position, barrel.Position, Barrel.Radius) > 0))
        {
            barrel.Fuse ??= 0.2f;
        }
    }

    private void HurtPlayerByBlast(float damage)
    {
        if (damage > 0)
        {
            HurtPlayer(damage);
        }
    }

    private float GetBlast(Vector3 position, Vector2 target, float radius)
    {
        var distance = MathF.Max(0, Distance(position, target) - radius);
        var isReached = distance < BlastRadius && Level.HasLineOfSight(new Vector2(position.X, position.Z), target);
        return isReached ? 1 - (distance / BlastRadius * 0.7f) : 0;
    }
}
