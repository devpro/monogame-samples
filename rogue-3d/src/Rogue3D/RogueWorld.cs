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
    LevelUp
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
    bool IsSlashHeld = false);

/// <summary>
/// Holds the rules of the fights. The hero and the monsters act at the same time.
/// </summary>
public sealed class RogueWorld
{
    public const int LastDepth = 5;
    public const int HealthGain = 5;
    public const int AttackGain = 1;

    private const int ViewRadius = 7;
    private const int HuntDistance = 10;
    private const int PotionHealing = 12;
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
    private const float TouchDistance = 0.62f;

    private readonly Random _random;
    private readonly List<Creature> _monsters = [];
    private readonly Dictionary<Point, Item> _items = [];
    private readonly List<string> _messages = [];
    private readonly List<WorldEvent> _events = [];
    private int[,] _distances = new int[0, 0];
    private Point _lookTile;
    private CreatureState _wish;
    private float _wishTime;
    private float _spinDelay;
    private float _dashDelay;
    private float _safeTime;
    private bool[,] _visible = new bool[Dungeon.Width, Dungeon.Height];
    private bool[,] _explored = new bool[Dungeon.Width, Dungeon.Height];

    public RogueWorld(Random random)
    {
        _random = random;
        Dungeon = Dungeon.Generate(random);
        Hero = new Creature(CreatureKind.Hero, Dungeon.Start, 24, 4);
        Populate();
        Look();
        Log("Find the amulet on level " + LastDepth);
    }

    public Dungeon Dungeon { get; private set; }

    public Creature Hero { get; }

    public IReadOnlyList<Creature> Monsters => _monsters;

    public IReadOnlyDictionary<Point, Item> Items => _items;

    public IReadOnlyList<string> Messages => _messages;

    public GameStatus Status { get; private set; } = GameStatus.Playing;

    public int Depth { get; private set; } = 1;

    public int Potions { get; private set; } = 1;

    public int Gold { get; private set; }

    public int Level { get; private set; } = 1;

    public int Experience { get; private set; }

    public int NextLevelExperience => Level * 10;

    /// <summary>
    /// Gets how ready the spin is, from 0 to 1.
    /// </summary>
    public float SpinCharge => 1 - MathHelper.Clamp(_spinDelay / SpinDelay, 0, 1);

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

    public void Place(Creature monster)
    {
        _monsters.Add(monster);
    }

    public void Place(Point position, Item item)
    {
        _items[position] = item;
    }

    public void ClearLevel()
    {
        _monsters.Clear();
        _items.Clear();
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
        if (Dungeon[Hero.Tile] == Tile.Stairs && Vector2.Distance(Hero.Position, Hero.Tile.ToVector2()) < 0.4f)
        {
            Descend();
            return;
        }

        if (Hero.Tile != _lookTile)
        {
            Look();
        }

        foreach (var monster in _monsters)
        {
            Act(monster, elapsed);
            if (!Hero.IsAlive)
            {
                Status = GameStatus.Dead;
                Log($"The {monster.Kind} kills the hero");
                _monsters.ForEach(other => other.IsMoving = false);
                return;
            }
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

        var move = orders.Move.Length() > 1 ? Vector2.Normalize(orders.Move) : orders.Move;
        // turns only between two moves, so that a blow goes where it was aimed
        if (Hero.State == CreatureState.Ready && move.Length() > 0.1f)
        {
            Hero.Facing = Vector2.Normalize(move);
        }

        // lets a dash stop a blow, because a player who sees an attack must be able to leave
        if (_wishTime > 0 && (Hero.State == CreatureState.Ready || (_wish == CreatureState.Dashing && Hero.State != CreatureState.Dashing)))
        {
            Start(_wish, move);
        }
        else if (orders.IsSlashHeld && Hero.State == CreatureState.Ready)
        {
            // comes after the wish, so that a spin or a dash goes first while the key of the slash is down
            Start(CreatureState.Slashing, move);
        }

        var speed = Hero.State switch
        {
            CreatureState.Dashing => Hero.Facing * DashSpeed,
            CreatureState.Slashing => move * HeroSpeed * 0.45f,
            CreatureState.Spinning => move * HeroSpeed * 0.8f,
            _ => move * HeroSpeed
        };
        Hero.IsMoving = speed.Length() > 0.3f;
        Slide(Hero, (speed + Hero.Push) * elapsed);
        Hero.Push *= MathF.Exp(-9 * elapsed);
        StrikeAround();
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
                Aim();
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
    /// </summary>
    private void Aim()
    {
        var target = _monsters.Where(monster => CanReach(Hero, monster, SlashReach + 0.4f, -0.2f))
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
        foreach (var monster in _monsters.Where(monster => CanReach(Hero, monster, isSpin ? SpinReach : SlashReach, isSpin ? -1 : 0.2f)).ToList())
        {
            Strike(monster, isSpin);
        }
    }

    private bool CanReach(Creature attacker, Creature target, float reach, float minimumCosine)
    {
        return Vector2.Distance(attacker.Position, target.Position) <= reach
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
                Separate(monster, _monsters[j], 0.5f);
            }

            if (Hero.State != CreatureState.Dashing)
            {
                Separate(monster, Hero, 0.8f);
            }
        }
    }

    private void Separate(Creature first, Creature second, float share)
    {
        var overlap = TouchDistance - Vector2.Distance(first.Position, second.Position);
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
        monster.Health -= RollDamage(Hero) + (isSpin ? 1 : 0);
        monster.AlertTime = AlertTime;
        if (monster.IsAlive)
        {
            Report(WorldEventKind.Hit, Hero, monster);
            // stops the attack of a light monster, but only a spin moves a warrior
            if (monster.SteadyTime <= 0 && (isSpin || !monster.Style.IsSteady))
            {
                monster.SteadyTime = 2;
                monster.Push = GetDirection(Hero, monster) * 5;
                monster.Enter(CreatureState.Stunned, 0.4f);
            }

            return;
        }

        Report(WorldEventKind.Death, Hero, monster);
        _monsters.Remove(monster);
        Log($"The {monster.Kind} dies");
        Experience += monster.MaxHealth / 2;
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

    private void Descend()
    {
        if (Depth == LastDepth)
        {
            Status = GameStatus.Won;
            return;
        }

        Depth++;
        Dungeon = Dungeon.Generate(_random);
        Hero.Position = Dungeon.Start.ToVector2();
        _visible = new bool[Dungeon.Width, Dungeon.Height];
        _explored = new bool[Dungeon.Width, Dungeon.Height];
        ClearLevel();
        Populate();
        Look();
        Log($"The hero goes down to level {Depth}");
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
                Blow(monster);
                monster.Enter(CreatureState.Recovering, monster.Style.RecoverTime);
                break;
            case CreatureState.Recovering or CreatureState.Stunned when isOver:
                monster.Enter(CreatureState.Ready, 0);
                break;
            case CreatureState.Ready:
                Hunt(monster, elapsed);
                break;
        }
    }

    private void Blow(Creature monster)
    {
        Report(WorldEventKind.Blow, monster);
        if (_safeTime > 0 || !CanReach(monster, Hero, monster.Style.Reach, 0.5f))
        {
            return;
        }

        // gives the hero time to leave, so that a group cannot kill in one moment
        _safeTime = SafeTime;
        Hero.Health -= RollDamage(monster);
        Hero.Push = GetDirection(monster, Hero) * 3;
        Report(Hero.IsAlive ? WorldEventKind.Hit : WorldEventKind.Death, monster, Hero);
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
            Slide(monster, monster.Facing * MathF.Min(offset.Length(), monster.Style.Speed * elapsed));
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
        for (var x = 0; x < Dungeon.Width; x++)
        {
            for (var y = 0; y < Dungeon.Height; y++)
            {
                var position = new Point(x, y);
                var offset = position - _lookTile;
                _visible[x, y] = (offset.X * offset.X) + (offset.Y * offset.Y) <= ViewRadius * ViewRadius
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
        foreach (var room in Dungeon.Rooms.Skip(1))
        {
            var count = _random.Next(1, 3 + ((Depth + 1) / 2));
            for (var i = 0; i < count; i++)
            {
                if (PickFreeTile(room) is { } position)
                {
                    var strength = _random.Next(Depth + 2);
                    var kind = strength < 2 ? CreatureKind.Minion : strength < 5 ? CreatureKind.Rogue : CreatureKind.Warrior;
                    var monster = Creature.CreateMonster(kind, position);
                    // follows the hero, who grows with each level too
                    monster.Attack += Depth / 2;
                    monster.Health = monster.MaxHealth += (Depth - 1) * 2;
                    Place(monster);
                }
            }

            if (PickFreeTile(room) is { } itemPosition)
            {
                var roll = _random.Next(10);
                Place(itemPosition, roll < 5 ? Item.Gold : roll < 9 ? Item.Potion : Item.Sword);
            }
        }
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
