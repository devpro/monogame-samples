using Microsoft.Xna.Framework;

namespace Rogue3D;

public enum Item
{
    Potion,
    Gold,
    Sword
}

public enum GameStatus
{
    Playing,
    Won,
    Dead
}

public enum WorldEventKind
{
    Slash,
    Spin,
    Dash,
    Prepare,
    Blow,
    Hit,
    Death,
    Pickup,
    Potion,
    LevelUp,
    BossAwake,
    BossDeath,
    Cast,
    BoltBroken,
    Block,
    PerfectBlock,
    BoltReturned,
    Crash
}

/// <summary>
/// Something to show or to play. The target is the creature that is hit, if there is one.
/// </summary>
public readonly record struct WorldEvent(WorldEventKind Kind, Creature Actor, Creature? Target = null);

/// <summary>
/// What the player asks for in one step.
/// </summary>
public readonly record struct Orders(
    Vector2 Move, bool IsSlashPressed = false, bool IsSpinPressed = false, bool IsDashPressed = false, bool IsPotionPressed = false,
    bool IsSlashHeld = false, bool IsBlockHeld = false);

/// <summary>
/// Holds the rules of the fights. The hero and the monsters act at the same time.
/// </summary>
public sealed class RogueWorld
{
    public const int HealthGain = 5;
    public const int AttackGain = 1;

    private const int ViewRadius = 7;
    // sees further under the sky
    private const int OutsideViewRadius = 11;
    private const int HuntDistance = 10;
    private const int PotionHealing = 12;
    private const int FirstArcherDepth = 3;
    private const int MaxMessages = 5;

    private const float HeroSpeed = 3.7f;
    private const float SlashTime = 0.34f;
    private const float SlashReach = 1.5f;
    private const float SpinTime = 0.5f;
    private const float SpinReach = 1.7f;
    private const float SpinDelay = 1.6f;
    private const float DashTime = 0.22f;
    private const float DashSpeed = 9;
    private const float DashDelay = 0.7f;
    // accepts a press just before the end of the last move, so that quick presses are not lost
    private const float WishTime = 0.2f;
    private const float SafeTime = 0.7f;
    private const float AlertTime = 5;
    private const float BlockSpeed = 0.4f;
    private const float BlockCost = 0.3f;
    private const float BossBlockCost = 0.45f;
    private const float GuardGain = 0.3f;
    // is the part of the guard that a broken shield needs before it is raised again
    private const float GuardMinimum = 0.9f;
    private const float PerfectTime = 0.25f;
    private const float PerfectDelay = 0.6f;
    private const float ParryTime = 1;
    // waits a little on the ladder, so that a fight around it does not send the hero up
    private const float ClimbTime = 0.35f;
    private const float WaterSpeed = 0.65f;
    private const float LeapTime = 0.45f;
    private const float LeapSpeed = 11;
    private const float BoltSpeed = 4.5f;
    private const float ArrowSpeed = 6.5f;
    // is a little slower than a run of the hero to the side of the blade
    private const float WhirlSpeed = 2.7f;
    private const float WhirlTime = 2.4f;
    private const float WhirlDelay = 0.7f;
    private const float ChargeTime = 1.3f;
    private const float ChargeSpeed = 9.5f;
    private const float CrashTime = 2.4f;
    // keeps a fight against archers at a distance that a player sees
    private const float ArcherBackDistance = 3;

    private readonly RunData _start;
    private Random _random;
    private readonly List<Creature> _monsters = [];
    private readonly Dictionary<Point, Item> _items = [];
    private readonly List<Bolt> _bolts = [];
    private readonly List<string> _messages = [];
    private readonly Dictionary<int, SavedLevel> _levels = [];
    private readonly List<WorldEvent> _events = [];
    private int[,] _distances = new int[0, 0];
    private Point _lookTile;
    private CreatureState _wish;
    private float _wishTime;
    private float _spinDelay;
    private float _dashDelay;
    private float _safeTime;
    private float _shieldDownTime = PerfectDelay;
    private bool _isPerfectReady;
    private bool _isGuardBroken;
    private float _climbTime;
    private bool[,] _visible = new bool[Dungeon.Width, Dungeon.Height];
    private bool[,] _explored = new bool[Dungeon.Width, Dungeon.Height];

    public RogueWorld(Random random)
        : this(new RunData { Seed = random.Next() })
    {
    }

    public RogueWorld(RunData run)
    {
        _start = run;
        (Depth, Level, Experience, Potions, Gold) = (run.Depth, run.Level, run.Experience, run.Potions, run.Gold);
        _random = CreateRandom(Depth);
        Dungeon = GenerateLevel();
        Hero = new Creature(CreatureKind.Hero, Dungeon.Start, run.MaxHealth, run.Attack) { Health = run.Health };
        Arrival = run;
        Populate();
        Look();
        Log("Find the amulet on level " + LastDepth);
    }

    public static int LastDepth => Place.Count;

    /// <summary>
    /// Gets the hero as he came to the deepest level, to save the game.
    /// </summary>
    public RunData Arrival { get; private set; }

    public Dungeon Dungeon { get; private set; }

    public Creature Hero { get; }

    public IReadOnlyList<Creature> Monsters => _monsters;

    public IReadOnlyList<Bolt> Bolts => _bolts;

    /// <summary>
    /// Gets the boss that keeps the way out closed, if there is one.
    /// </summary>
    public Creature? Boss => _monsters.Find(monster => monster.IsBoss);

    /// <summary>
    /// Tells if a monster near the hero hunts him, or if a boss is awake.
    /// </summary>
    public bool IsFighting => Hero.IsAlive && _monsters.Exists(monster => monster.IsBoss
        ? monster.IsAwake
        : monster.AlertTime > 0 && Vector2.Distance(monster.Position, Hero.Position) < HuntDistance);

    /// <summary>
    /// Gets the foot of the ladder to the level above, which the first level does not have.
    /// </summary>
    public Point? Ladder => Depth > 1 ? Dungeon.Start : null;

    /// <summary>
    /// Tells if the hero still stands where the last level left him. The way back opens after a step to the side.
    /// </summary>
    public bool IsArriving { get; private set; } = true;

    public Place Place => Place.Get(Depth);

    public IReadOnlyDictionary<Point, Item> Items => _items;

    public IReadOnlyList<string> Messages => _messages;

    public GameStatus Status { get; private set; } = GameStatus.Playing;

    public int Depth { get; private set; }

    public int Potions { get; private set; }

    public int Gold { get; private set; }

    public int Level { get; private set; }

    public int Experience { get; private set; }

    public int NextLevelExperience => Level * 10;

    /// <summary>
    /// Gets how ready the spin is, from 0 to 1.
    /// </summary>
    public float SpinCharge => 1 - MathHelper.Clamp(_spinDelay / SpinDelay, 0, 1);

    /// <summary>
    /// Gets how many blows the shield can still stop, from 0 to 1.
    /// </summary>
    public float Guard { get; private set; } = 1;

    public bool IsVisible(Point position)
    {
        return Dungeon.Contains(position) && _visible[position.X, position.Y];
    }

    public bool IsExplored(Point position)
    {
        return Dungeon.Contains(position) && _explored[position.X, position.Y];
    }

    /// <summary>
    /// Gives the events since the last call, for the animations and the sounds.
    /// </summary>
    public IReadOnlyList<WorldEvent> TakeEvents()
    {
        WorldEvent[] events = [.. _events];
        _events.Clear();
        return events;
    }

    public void Add(Creature monster)
    {
        _monsters.Add(monster);
    }

    public void Add(Point position, Item item)
    {
        _items[position] = item;
    }

    public void ClearLevel()
    {
        _monsters.Clear();
        _items.Clear();
        _bolts.Clear();
    }

    public void Update(Orders orders, float elapsed)
    {
        if (Status != GameStatus.Playing)
        {
            return;
        }

        _spinDelay -= elapsed;
        _dashDelay -= elapsed;
        _safeTime -= elapsed;
        ActHero(orders, elapsed);
        PickUp();
        if (UseStairs(elapsed))
        {
            return;
        }

        if (Hero.Tile != _lookTile)
        {
            Look();
        }

        // copies the list, because the king calls new monsters
        foreach (var monster in _monsters.ToArray())
        {
            if (monster.IsBoss)
            {
                ActBoss(monster, elapsed);
            }
            else
            {
                Act(monster, elapsed);
            }
        }

        MoveBolts(elapsed);
        if (!Hero.IsAlive)
        {
            Status = GameStatus.Dead;
            _monsters.ForEach(monster => monster.IsMoving = false);
            return;
        }

        KeepApart();
    }

    private void ActHero(Orders orders, float elapsed)
    {
        Hero.PassTime(elapsed);
        ReadWish(orders, elapsed);
        if (orders.IsPotionPressed)
        {
            DrinkPotion();
        }

        if (Hero.State != CreatureState.Ready && Hero.StateTime >= Hero.StateDuration)
        {
            Hero.Enter(CreatureState.Ready, 0);
        }

        UpdateGuard(orders, elapsed);
        var move = orders.Move.Length() > 1 ? Vector2.Normalize(orders.Move) : orders.Move;
        // turns only between two moves, so that a blow goes where it was aimed
        if (Hero.State == CreatureState.Ready && move.Length() > 0.1f)
        {
            Hero.Facing = Vector2.Normalize(move);
        }

        // lets a dash stop a blow, because a player who sees an attack must be able to leave
        if (_wishTime > 0 && (Hero.State is CreatureState.Ready or CreatureState.Blocking
            || (_wish == CreatureState.Dashing && Hero.State != CreatureState.Dashing)))
        {
            Start(_wish, move);
        }
        else if (orders.IsBlockHeld && !_isGuardBroken && CanRaiseShield())
        {
            // needs a real press for a perfect block, because quick presses would stop every blow for free
            _isPerfectReady = _shieldDownTime > PerfectDelay;
            Hero.Enter(CreatureState.Blocking, float.PositiveInfinity);
        }
        else if (orders.IsSlashHeld && Hero.State == CreatureState.Ready)
        {
            // comes after the wish, so that a spin or a dash goes first while the key of the slash is down
            Start(CreatureState.Slashing, move);
        }

        if (Hero.State == CreatureState.Blocking)
        {
            FaceDanger(move);
        }

        var speed = Hero.State switch
        {
            CreatureState.Blocking => move * HeroSpeed * BlockSpeed,
            CreatureState.Dashing => Hero.Facing * DashSpeed,
            CreatureState.Slashing => move * HeroSpeed * 0.45f,
            CreatureState.Spinning => move * HeroSpeed * 0.8f,
            _ => move * HeroSpeed * GetGroundSpeed(Hero)
        };
        Hero.IsMoving = speed.Length() > 0.3f;
        Slide(Hero, (speed + Hero.Push) * elapsed);
        Hero.Push *= MathF.Exp(-9 * elapsed);
        StrikeAround();
    }

    private void UpdateGuard(Orders orders, float elapsed)
    {
        if (Hero.State == CreatureState.Blocking && (!orders.IsBlockHeld || _isGuardBroken))
        {
            Hero.Enter(CreatureState.Ready, 0);
        }

        if (Hero.State == CreatureState.Blocking)
        {
            _shieldDownTime = 0;
            return;
        }

        _shieldDownTime += elapsed;
        Guard = MathF.Min(1, Guard + (GuardGain * elapsed));
        _isGuardBroken &= Guard < GuardMinimum;
    }

    /// <summary>
    /// Tells if the shield can come up, also at the end of a blow that already struck.
    /// </summary>
    private bool CanRaiseShield()
    {
        return Hero.State == CreatureState.Ready || (Hero.State is CreatureState.Slashing or CreatureState.Spinning && Hero.HasStruck);
    }

    /// <summary>
    /// Turns the shield to the nearest danger, because the player steps back while the hero looks ahead.
    /// </summary>
    private void FaceDanger(Vector2 move)
    {
        var danger = _monsters.Where(monster => Vector2.Distance(monster.Position, Hero.Position)
                    < (monster.IsBoss ? 9 : monster.Kind == CreatureKind.Archer ? monster.Style.Reach : 3.5f)
                && Dungeon.HasLineOfSight(Hero.Tile, monster.Tile))
            .OrderBy(monster => monster.State == CreatureState.Preparing ? 0 : 1)
            .ThenBy(monster => Vector2.Distance(monster.Position, Hero.Position)).FirstOrDefault();
        if (danger is not null)
        {
            Hero.Facing = GetDirection(Hero, danger);
        }
        else if (move.Length() > 0.1f)
        {
            Hero.Facing = Vector2.Normalize(move);
        }
    }

    private void ReadWish(Orders orders, float elapsed)
    {
        _wishTime -= elapsed;
        CreatureState? wish = orders.IsDashPressed ? CreatureState.Dashing
            : orders.IsSpinPressed ? CreatureState.Spinning
            : orders.IsSlashPressed ? CreatureState.Slashing : null;
        if (wish is { } state)
        {
            (_wish, _wishTime) = (state, WishTime);
        }
    }

    private void Start(CreatureState state, Vector2 move)
    {
        switch (state)
        {
            case CreatureState.Slashing:
                Aim(move);
                Hero.Enter(state, SlashTime);
                Report(WorldEventKind.Slash, Hero);
                break;
            case CreatureState.Spinning when _spinDelay <= 0:
                _spinDelay = SpinDelay;
                Hero.Enter(state, SpinTime);
                Report(WorldEventKind.Spin, Hero);
                break;
            case CreatureState.Dashing when _dashDelay <= 0:
                _dashDelay = DashDelay;
                _safeTime = MathF.Max(_safeTime, DashTime + 0.1f);
                Hero.Facing = move.Length() > 0.1f ? Vector2.Normalize(move) : Hero.Facing;
                Hero.Enter(state, DashTime);
                Report(WorldEventKind.Dash, Hero);
                break;
            default:
                return;
        }

        _wishTime = 0;
    }

    /// <summary>
    /// Turns the hero to the nearest monster that is more or less ahead, because the keys only give eight directions.
    /// Without a direction, the hero turns to a monster on any side.
    /// </summary>
    private void Aim(Vector2 move)
    {
        var minimumCosine = move.Length() > 0.1f ? -0.2f : -1;
        var target = _monsters.Where(monster => CanReach(Hero, monster, SlashReach + 0.4f, minimumCosine))
            .MinBy(monster => Vector2.Distance(monster.Position, Hero.Position));
        if (target is not null)
        {
            Hero.Facing = GetDirection(Hero, target);
        }
    }

    /// <summary>
    /// Hits every monster that the sword reaches, once in each move and when the blade passes.
    /// </summary>
    private void StrikeAround()
    {
        var isSpin = Hero.State == CreatureState.Spinning;
        if ((!isSpin && Hero.State != CreatureState.Slashing) || Hero.HasStruck || Hero.Progress < 0.3f)
        {
            return;
        }

        Hero.HasStruck = true;
        foreach (var bolt in _bolts.Where(bolt => !bolt.IsReturned && Vector2.Distance(bolt.Position, Hero.Position) < SpinReach))
        {
            bolt.IsGone = true;
            Report(WorldEventKind.BoltBroken, Hero);
        }

        foreach (var monster in _monsters.Where(monster => CanReach(Hero, monster, isSpin ? SpinReach : SlashReach, isSpin ? -1 : 0.2f)).ToList())
        {
            Strike(monster, isSpin);
        }
    }

    private bool CanReach(Creature attacker, Creature target, float reach, float minimumCosine)
    {
        return Vector2.Distance(attacker.Position, target.Position) <= reach + target.Size - Hero.Size
            && Vector2.Dot(attacker.Facing, GetDirection(attacker, target)) >= minimumCosine
            && Dungeon.HasLineOfSight(attacker.Tile, target.Tile);
    }

    private static Vector2 GetDirection(Creature from, Creature to)
    {
        var offset = to.Position - from.Position;
        return offset.Length() > 0.001f ? Vector2.Normalize(offset) : from.Facing;
    }

    /// <summary>
    /// Moves a creature, and lets it slide along the walls.
    /// </summary>
    private void Slide(Creature creature, Vector2 move)
    {
        var position = creature.Position;
        var tile = creature.Tile;
        var nextX = position + new Vector2(move.X, 0);
        if (IsFree(nextX))
        {
            position.X = nextX.X;
        }
        else if (MathF.Abs(move.Y) < MathF.Abs(move.X) * 0.5f && Dungeon[tile + new Point(Math.Sign(move.X), 0)] != Tile.Wall)
        {
            // slips around the corner, because a corridor is not much wider than the creature
            position.Y += MathHelper.Clamp(tile.Y - position.Y, -MathF.Abs(move.X), MathF.Abs(move.X));
        }

        var nextY = position + new Vector2(0, move.Y);
        if (IsFree(nextY) && move.Y != 0)
        {
            position.Y = nextY.Y;
        }
        else if (MathF.Abs(move.X) < MathF.Abs(move.Y) * 0.5f && Dungeon[tile + new Point(0, Math.Sign(move.Y))] != Tile.Wall)
        {
            position.X += MathHelper.Clamp(tile.X - position.X, -MathF.Abs(move.Y), MathF.Abs(move.Y));
        }

        creature.Position = position;
    }

    private bool IsFree(Vector2 position)
    {
        var (left, right) = ((int)MathF.Round(position.X - Creature.Radius), (int)MathF.Round(position.X + Creature.Radius));
        var (top, bottom) = ((int)MathF.Round(position.Y - Creature.Radius), (int)MathF.Round(position.Y + Creature.Radius));
        return Dungeon[new Point(left, top)] != Tile.Wall && Dungeon[new Point(right, top)] != Tile.Wall
            && Dungeon[new Point(left, bottom)] != Tile.Wall && Dungeon[new Point(right, bottom)] != Tile.Wall;
    }

    /// <summary>
    /// Pushes the creatures out of each other. The hero goes through the monsters during a dash.
    /// </summary>
    private void KeepApart()
    {
        for (var i = 0; i < _monsters.Count; i++)
        {
            var monster = _monsters[i];
            for (var j = i + 1; j < _monsters.Count; j++)
            {
                Separate(monster, _monsters[j], monster.IsBoss ? 0 : _monsters[j].IsBoss ? 1 : 0.5f);
            }

            if (Hero.State != CreatureState.Dashing)
            {
                Separate(monster, Hero, monster.IsBoss ? 0 : 0.8f);
            }
        }
    }

    private void Separate(Creature first, Creature second, float share)
    {
        var overlap = first.Size + second.Size - Vector2.Distance(first.Position, second.Position);
        if (overlap > 0)
        {
            var direction = GetDirection(first, second);
            Slide(first, -direction * overlap * share);
            Slide(second, direction * overlap * (1 - share));
        }
    }

    private void DrinkPotion()
    {
        if (Potions == 0 || Hero.Health == Hero.MaxHealth)
        {
            return;
        }

        Potions--;
        Hero.Health = Math.Min(Hero.MaxHealth, Hero.Health + PotionHealing);
        Log("The potion heals the hero");
        Report(WorldEventKind.Potion, Hero);
    }

    private void Report(WorldEventKind kind, Creature actor, Creature? target = null)
    {
        _events.Add(new WorldEvent(kind, actor, target));
    }

    private Creature? FindMonster(Point position)
    {
        return _monsters.Find(monster => monster.Tile == position);
    }

    private void Strike(Creature monster, bool isSpin)
    {
        // skips the monsters that fell with their king in the same blow
        if (!monster.IsAlive)
        {
            return;
        }

        monster.Health -= RollDamage(Hero) + (isSpin ? 1 : 0);
        monster.AlertTime = AlertTime;
        if (monster.IsAlive)
        {
            Report(WorldEventKind.Hit, Hero, monster);
            // stops the attack of a light monster, but only a spin moves a warrior
            if (monster.SteadyTime <= 0 && !monster.IsBoss && (isSpin || !monster.Style.IsSteady))
            {
                monster.SteadyTime = 2;
                monster.Push = GetDirection(Hero, monster) * 5;
                monster.Enter(CreatureState.Stunned, 0.4f);
            }

            return;
        }

        Report(WorldEventKind.Death, Hero, monster);
        _monsters.Remove(monster);
        Log($"{monster.Name} dies");
        if (monster.IsBoss)
        {
            EndBossFight(monster);
        }

        Experience += monster.MaxHealth / (monster.IsBoss ? 4 : 2);
        while (Experience >= NextLevelExperience)
        {
            Experience -= NextLevelExperience;
            Level++;
            Hero.MaxHealth += HealthGain;
            Hero.Health = Math.Min(Hero.MaxHealth, Hero.Health + 10);
            Hero.Attack += AttackGain;
            Log($"The hero reaches level {Level}");
            Report(WorldEventKind.LevelUp, Hero);
        }
    }

    private void PickUp()
    {
        if (!_items.Remove(Hero.Tile, out var item))
        {
            return;
        }

        Report(WorldEventKind.Pickup, Hero);
        switch (item)
        {
            case Item.Potion:
                Potions++;
                Log("The hero finds a potion");
                break;
            case Item.Gold:
                var amount = _random.Next(5, 15) * Depth;
                Gold += amount;
                Log($"The hero finds {amount} gold");
                break;
            case Item.Sword:
                Hero.Attack += 2;
                Log("The hero finds a better sword");
                break;
        }
    }

    private bool UseStairs(float elapsed)
    {
        var tile = Hero.Tile;
        IsArriving &= tile == Dungeon.Start || tile == Dungeon.End;
        var isCentered = !IsArriving && Vector2.Distance(Hero.Position, tile.ToVector2()) < 0.4f;
        _climbTime = isCentered && tile == Ladder ? _climbTime + elapsed : 0;
        if (_climbTime > ClimbTime)
        {
            Enter(Depth - 1);
            return true;
        }

        if (isCentered && Boss is null && Dungeon[tile] == Tile.Stairs)
        {
            Descend();
            return true;
        }

        return false;
    }

    private void Descend()
    {
        if (Depth == LastDepth)
        {
            Status = GameStatus.Won;
            return;
        }

        Enter(Depth + 1);
    }

    /// <summary>
    /// Goes to another level, and finds it as the hero left it.
    /// </summary>
    private void Enter(int depth)
    {
        _levels[Depth] = new SavedLevel(Dungeon, [.. _monsters], new Dictionary<Point, Item>(_items), _explored);
        var isUp = depth < Depth;
        Depth = depth;
        ClearLevel();
        _visible = new bool[Dungeon.Width, Dungeon.Height];
        if (_levels.TryGetValue(depth, out var level))
        {
            (Dungeon, _explored) = (level.Dungeon, level.Explored);
            _monsters.AddRange(level.Monsters);
            foreach (var (tile, item) in level.Items)
            {
                _items[tile] = item;
            }
        }
        else
        {
            _random = CreateRandom(depth);
            Dungeon = GenerateLevel();
            _explored = new bool[Dungeon.Width, Dungeon.Height];
            // finds nobody above the level where a saved game starts, because the hero already came through
            if (depth >= _start.Depth)
            {
                Populate();
                Arrival = _start with
                {
                    Depth = depth,
                    Level = Level,
                    Experience = Experience,
                    Health = Hero.Health,
                    MaxHealth = Hero.MaxHealth,
                    Attack = Hero.Attack,
                    Potions = Potions,
                    Gold = Gold
                };
            }
        }

        Hero.Position = (isUp ? Dungeon.End : Dungeon.Start).ToVector2();
        IsArriving = true;
        _climbTime = 0;
        Look();
        Log($"The hero {(isUp ? "climbs back to" : "enters")} {Place.Name}");
    }

    private Dungeon GenerateLevel()
    {
        return Place.IsOutside
            ? Dungeon.GenerateOutside(_random, Place.Boss is not null, Place.Ground == Ground.Graveyard)
            : Dungeon.Generate(_random, Place.Boss is not null, Place.IsCave);
    }

    private Random CreateRandom(int depth)
    {
        // gives each level its own numbers, so that it does not depend on what happened before
        return new Random(unchecked(_start.Seed + (depth * 7919)));
    }

    private float GetGroundSpeed(Creature creature)
    {
        return Dungeon.Pools.Any(pool => pool.Contains(creature.Position)) ? WaterSpeed : 1;
    }

    private void Act(Creature monster, float elapsed)
    {
        monster.PassTime(elapsed);
        monster.IsMoving = false;
        Slide(monster, monster.Push * elapsed);
        monster.Push *= MathF.Exp(-9 * elapsed);
        var isOver = monster.StateTime >= monster.StateDuration;
        switch (monster.State)
        {
            case CreatureState.Preparing when isOver:
                monster.Enter(CreatureState.Recovering, monster.Style.RecoverTime);
                // comes last, because a perfect block stuns the monster
                Blow(monster);
                break;
            case CreatureState.Recovering or CreatureState.Stunned when isOver:
                monster.Enter(CreatureState.Ready, 0);
                break;
            case CreatureState.Ready:
                Hunt(monster, elapsed);
                break;
            case CreatureState.Preparing when monster.Kind == CreatureKind.Archer && monster.Progress < 0.6f:
                // follows the hero at first, then keeps its aim, so that a late step to the side avoids the arrow
                monster.Facing = GetDirection(monster, Hero);
                break;
            case CreatureState.Recovering when monster.Kind == CreatureKind.Archer
                && Vector2.Distance(monster.Position, Hero.Position) < ArcherBackDistance:
                monster.Facing = GetDirection(monster, Hero);
                Slide(monster, -monster.Facing * monster.Style.Speed * elapsed);
                break;
        }
    }

    private void Blow(Creature monster)
    {
        Report(WorldEventKind.Blow, monster);
        if (monster.Kind == CreatureKind.Archer)
        {
            _bolts.Add(new Bolt(monster, monster.Position + (monster.Facing * 0.4f), monster.Facing * ArrowSpeed));
            return;
        }

        if (CanReach(monster, Hero, monster.Style.Reach, 0.5f))
        {
            HurtHero(monster, GetDirection(monster, Hero));
        }
    }

    private void HurtHero(Creature attacker, Vector2 direction)
    {
        if (_safeTime > 0 || !Hero.IsAlive)
        {
            return;
        }

        if (Block(attacker, direction))
        {
            return;
        }

        // gives the hero time to leave, so that a group cannot kill in one moment
        _safeTime = SafeTime;
        Hero.Health -= RollDamage(attacker);
        Hero.Push = direction * (attacker.IsBoss ? 5 : 3);
        Report(Hero.IsAlive ? WorldEventKind.Hit : WorldEventKind.Death, attacker, Hero);
        if (!Hero.IsAlive)
        {
            Log($"{attacker.Name} kills the hero");
        }
    }

    /// <summary>
    /// Stops a blow from the front with the shield. A shield raised at the last moment costs nothing and stuns the attacker.
    /// </summary>
    private bool Block(Creature attacker, Vector2 direction)
    {
        if (!IsBehindShield(direction))
        {
            return false;
        }

        var isPerfect = IsPerfectBlock();
        Report(isPerfect ? WorldEventKind.PerfectBlock : WorldEventKind.Block, Hero, attacker);
        if (isPerfect)
        {
            if (!attacker.IsBoss)
            {
                attacker.Enter(CreatureState.Stunned, ParryTime);
            }

            return true;
        }

        Hero.Push = direction * 1.5f;
        Guard -= attacker.IsBoss ? BossBlockCost : BlockCost;
        if (Guard <= 0)
        {
            (Guard, _isGuardBroken) = (0, true);
            Log("The shield is down for a moment");
        }

        return true;
    }

    private bool IsBehindShield(Vector2 direction)
    {
        return Hero.State == CreatureState.Blocking && Vector2.Dot(Hero.Facing, -direction) >= 0.1f;
    }

    private bool IsPerfectBlock()
    {
        return _isPerfectReady && Hero.StateTime < PerfectTime;
    }

    private void ActBoss(Creature boss, float elapsed)
    {
        boss.PassTime(elapsed);
        boss.IsMoving = false;
        if (!boss.IsAwake)
        {
            if (Dungeon.Rooms[^1].Contains(Hero.Tile) || boss.Health < boss.MaxHealth)
            {
                boss.IsAwake = true;
                boss.Enter(CreatureState.Recovering, 1.2f);
                Log($"{boss.Name} wakes up");
                Report(WorldEventKind.BossAwake, boss);
            }

            return;
        }

        var isOver = boss.StateTime >= boss.StateDuration;
        switch (boss.State)
        {
            case CreatureState.Preparing when isOver:
                Execute(boss, boss.Move!);
                break;
            case CreatureState.Preparing when boss.Progress < 0.6f:
                // follows the hero at first, then keeps its aim, so that a late step to the side avoids the blow
                boss.Facing = GetDirection(boss, Hero);
                break;
            case CreatureState.Dashing when isOver:
                boss.Enter(CreatureState.Recovering, boss.Move!.RecoverTime);
                break;
            case CreatureState.Dashing:
                var last = boss.Position;
                var speed = boss.Move!.Kind == BossMoveKind.Charge ? ChargeSpeed : LeapSpeed;
                Slide(boss, boss.Facing * speed * elapsed);
                KeepInRoom(boss);
                if (boss.Move.Kind == BossMoveKind.Charge && Vector2.Distance(boss.Position, last) < speed * elapsed * 0.4f)
                {
                    // is the best moment to strike back
                    boss.Enter(CreatureState.Stunned, CrashTime);
                    Report(WorldEventKind.Crash, boss);
                    break;
                }

                if (!boss.HasStruck && Vector2.Distance(boss.Position, Hero.Position) < boss.Move.Reach)
                {
                    boss.HasStruck = true;
                    HurtHero(boss, GetDirection(boss, Hero));
                }

                break;
            case CreatureState.Spinning when isOver:
                boss.Enter(CreatureState.Recovering, boss.Move!.RecoverTime);
                break;
            case CreatureState.Spinning:
                Whirl(boss, elapsed);
                break;
            case CreatureState.Recovering or CreatureState.Stunned when isOver:
                boss.Enter(CreatureState.Ready, 0);
                break;
            case CreatureState.Ready:
                Decide(boss, elapsed);
                break;
        }

        KeepInRoom(boss);
    }

    /// <summary>
    /// Goes after the hero with a turning blade, which strikes at a regular pace.
    /// </summary>
    private void Whirl(Creature boss, float elapsed)
    {
        var offset = Hero.Position - boss.Position;
        if (offset.Length() > 0.8f)
        {
            Slide(boss, Vector2.Normalize(offset) * WhirlSpeed * elapsed);
        }

        if (boss.StateTime >= boss.NextBlow)
        {
            boss.NextBlow += WhirlDelay;
            Report(WorldEventKind.Blow, boss);
            if (CanReach(boss, Hero, boss.Move!.Reach, boss.Move.MinimumCosine))
            {
                HurtHero(boss, GetDirection(boss, Hero));
                // stops after a hit, because a hero in a corner could not leave the blade
                boss.Enter(CreatureState.Recovering, boss.Move.RecoverTime);
            }
        }
    }

    /// <summary>
    /// Keeps a boss in its room, because it is too large for a corridor.
    /// </summary>
    private void KeepInRoom(Creature boss)
    {
        var room = Dungeon.Rooms[^1];
        boss.Position = Vector2.Clamp(
            boss.Position, new Vector2(room.Left + 0.3f, room.Top + 0.3f), new Vector2(room.Right - 1.3f, room.Bottom - 1.3f));
    }

    private void Decide(Creature boss, float elapsed)
    {
        boss.Facing = GetDirection(boss, Hero);
        var distance = Vector2.Distance(boss.Position, Hero.Position);
        if (Dungeon.HasLineOfSight(boss.Tile, Hero.Tile) && BossMove.Choose(boss, distance, _random) is { } move)
        {
            boss.Move = move;
            // goes faster when it is weak
            boss.Enter(CreatureState.Preparing, move.PrepareTime * (boss.Health < boss.MaxHealth / 2 ? 0.85f : 1));
            Report(WorldEventKind.Prepare, boss);
        }
        else if (distance > 1)
        {
            boss.IsMoving = true;
            Slide(boss, boss.Facing * boss.Style.Speed * elapsed);
        }
    }

    private void Execute(Creature boss, BossMove move)
    {
        Report(move.Kind is BossMoveKind.Cast or BossMoveKind.Call ? WorldEventKind.Cast : WorldEventKind.Blow, boss);
        switch (move.Kind)
        {
            case BossMoveKind.Leap:
                boss.Enter(CreatureState.Dashing, LeapTime);
                return;
            case BossMoveKind.Charge:
                boss.Enter(CreatureState.Dashing, ChargeTime);
                return;
            case BossMoveKind.Whirl:
                boss.Enter(CreatureState.Spinning, WhirlTime);
                return;
            case BossMoveKind.Cast:
                foreach (var angle in new[] { -0.4f, 0, 0.4f })
                {
                    var direction = Vector2.Transform(boss.Facing, Matrix.CreateRotationZ(angle));
                    _bolts.Add(new Bolt(boss, boss.Position + (direction * 0.6f), direction * BoltSpeed));
                }

                break;
            case BossMoveKind.Call:
                boss.Calls++;
                foreach (var side in new[] { Directions.Left, Directions.Right })
                {
                    var help = Creature.CreateMonster(CreatureKind.Minion, boss.Tile);
                    help.Attack += GetExtraAttack();
                    help.AlertTime = AlertTime;
                    Slide(help, side.ToVector2() * 0.9f);
                    Add(help);
                }

                break;
            default:
                if (CanReach(boss, Hero, move.Reach, move.MinimumCosine))
                {
                    HurtHero(boss, GetDirection(boss, Hero));
                }

                break;
        }

        boss.Enter(CreatureState.Recovering, move.RecoverTime);
    }

    private void MoveBolts(float elapsed)
    {
        // copies the list, because a bolt that comes back can kill the king, whose bolts all vanish
        foreach (var bolt in _bolts.Where(bolt => !bolt.IsGone).ToArray())
        {
            bolt.Position += bolt.Velocity * elapsed;
            var tile = new Point((int)MathF.Round(bolt.Position.X), (int)MathF.Round(bolt.Position.Y));
            // goes through the hero during a dash, like every other blow
            if (bolt.IsReturned)
            {
                var target = _monsters.Find(monster => Vector2.Distance(bolt.Position, monster.Position) < monster.Size + 0.2f);
                if (target is not null)
                {
                    bolt.IsGone = true;
                    Strike(target, false);
                }
            }
            else if (_safeTime <= 0 && Vector2.Distance(bolt.Position, Hero.Position) < Bolt.Radius)
            {
                var direction = Vector2.Normalize(bolt.Velocity);
                if (IsPerfectBlock() && IsBehindShield(direction))
                {
                    bolt.IsReturned = true;
                    bolt.Velocity = GetDirection(Hero, bolt.Owner) * bolt.Velocity.Length() * 1.4f;
                    Report(WorldEventKind.BoltReturned, Hero);
                }
                else
                {
                    bolt.IsGone = true;
                    HurtHero(bolt.Owner, direction);
                }
            }

            bolt.IsGone |= Dungeon[tile] == Tile.Wall;
        }

        _bolts.RemoveAll(bolt => bolt.IsGone);
    }

    private void EndBossFight(Creature boss)
    {
        Report(WorldEventKind.BossDeath, boss);
        Log(Depth == LastDepth ? "The amulet is free" : "The way out is open");
        _bolts.Clear();
        foreach (var monster in _monsters)
        {
            monster.Health = 0;
            Report(WorldEventKind.Death, Hero, monster);
        }

        _monsters.Clear();
        Add(Dungeon.End + new Point(-2, 0), Item.Potion);
        Add(Dungeon.End + new Point(2, 0), Item.Sword);
    }

    private void Hunt(Creature monster, float elapsed)
    {
        var tile = monster.Tile;
        var steps = _distances[tile.X, tile.Y];
        var isSeen = Dungeon.HasLineOfSight(tile, Hero.Tile);
        if (steps is >= 0 and <= HuntDistance && isSeen)
        {
            monster.AlertTime = AlertTime;
        }

        if (monster.AlertTime <= 0 || steps < 0)
        {
            return;
        }

        if (isSeen && Vector2.Distance(monster.Position, Hero.Position) < monster.Style.Reach * 0.85f)
        {
            monster.Facing = GetDirection(monster, Hero);
            monster.Enter(CreatureState.Preparing, monster.Style.PrepareTime);
            Report(WorldEventKind.Prepare, monster);
            return;
        }

        var target = steps <= 1 ? Hero.Position : FindNext(tile, steps).ToVector2();
        var offset = target - monster.Position;
        if (offset.Length() > 0.01f)
        {
            monster.Facing = Vector2.Normalize(offset);
            monster.IsMoving = true;
            Slide(monster, monster.Facing * MathF.Min(offset.Length(), monster.Style.Speed * GetGroundSpeed(monster) * elapsed));
        }
    }

    /// <summary>
    /// Finds the next tile toward the hero, across a corner of the room only when no wall is in the way.
    /// </summary>
    private Point FindNext(Point tile, int steps)
    {
        var best = tile;
        foreach (var x in Directions.All.Where(direction => direction.Y == 0))
        {
            foreach (var y in Directions.All.Where(direction => direction.X == 0))
            {
                Look(tile + x);
                Look(tile + y);
                if (Dungeon[tile + x] != Tile.Wall && Dungeon[tile + y] != Tile.Wall)
                {
                    Look(tile + x + y);
                }
            }
        }

        return best;

        void Look(Point next)
        {
            if (Dungeon[next] != Tile.Wall && _distances[next.X, next.Y] is >= 0 and var distance && distance < steps)
            {
                (best, steps) = (next, distance);
            }
        }
    }

    private int RollDamage(Creature attacker)
    {
        return Math.Max(1, attacker.Attack + _random.Next(-1, 2));
    }

    private void Look()
    {
        _lookTile = Hero.Tile;
        _distances = Dungeon.MeasureDistances(_lookTile);
        var radius = Place.IsOutside ? OutsideViewRadius : ViewRadius;
        for (var x = 0; x < Dungeon.Width; x++)
        {
            for (var y = 0; y < Dungeon.Height; y++)
            {
                var position = new Point(x, y);
                var offset = position - _lookTile;
                _visible[x, y] = (offset.X * offset.X) + (offset.Y * offset.Y) <= radius * radius
                    && Dungeon.HasLineOfSight(_lookTile, position);
            }
        }

        ShowWalls();
        for (var x = 0; x < Dungeon.Width; x++)
        {
            for (var y = 0; y < Dungeon.Height; y++)
            {
                _explored[x, y] |= _visible[x, y];
            }
        }
    }

    /// <summary>
    /// Shows the walls around each visible floor, because the view alone misses some at its limit.
    /// </summary>
    private void ShowWalls()
    {
        for (var x = 1; x < Dungeon.Width - 1; x++)
        {
            for (var y = 1; y < Dungeon.Height - 1; y++)
            {
                if (!_visible[x, y] || Dungeon[new Point(x, y)] == Tile.Wall)
                {
                    continue;
                }

                for (var i = x - 1; i <= x + 1; i++)
                {
                    for (var j = y - 1; j <= y + 1; j++)
                    {
                        _visible[i, j] |= Dungeon[new Point(i, j)] == Tile.Wall;
                    }
                }
            }
        }
    }

    private void Populate()
    {
        var rooms = Dungeon.Rooms.Skip(1);
        if (Place.Boss is { } boss)
        {
            // leaves the room of the boss without other monsters
            rooms = rooms.SkipLast(1);
            Add(Creature.CreateMonster(boss, Dungeon.End));
        }

        foreach (var room in rooms)
        {
            // puts more of them in a clearing, which is larger than a room
            var count = _random.Next(1, 3 + ((Depth + 1) / 2)) + (Place.IsOutside ? 1 : 0);
            for (var i = 0; i < count; i++)
            {
                if (PickFreeTile(room) is { } position)
                {
                    var strength = _random.Next(Depth + 2);
                    var isArcher = Depth >= FirstArcherDepth && _random.Next(4) == 0;
                    var kind = isArcher ? CreatureKind.Archer
                        : strength < 2 ? CreatureKind.Minion : strength < 5 ? CreatureKind.Rogue : CreatureKind.Warrior;
                    var monster = Creature.CreateMonster(kind, position);
                    // follows the hero, who grows with each level too
                    monster.Attack += GetExtraAttack();
                    monster.Health = monster.MaxHealth += (Depth - 1) * 2;
                    Add(monster);
                }
            }

            if (PickFreeTile(room) is { } itemPosition)
            {
                var roll = _random.Next(10);
                Add(itemPosition, roll < 5 ? Item.Gold : roll < 9 ? Item.Potion : Item.Sword);
            }
        }
    }

    private int GetExtraAttack()
    {
        return Depth * 2 / 3;
    }

    private Point? PickFreeTile(Rectangle room)
    {
        var position = new Point(_random.Next(room.Left, room.Right), _random.Next(room.Top, room.Bottom));
        var isFree = Dungeon[position] == Tile.Floor && !_items.ContainsKey(position) && FindMonster(position) is null;
        return isFree ? position : null;
    }

    private void Log(string message)
    {
        _messages.Add(message);
        if (_messages.Count > MaxMessages)
        {
            _messages.RemoveAt(0);
        }
    }
}

/// <summary>
/// A level that the hero left, to find it again.
/// </summary>
internal sealed record SavedLevel(Dungeon Dungeon, IReadOnlyList<Creature> Monsters, IReadOnlyDictionary<Point, Item> Items, bool[,] Explored);
