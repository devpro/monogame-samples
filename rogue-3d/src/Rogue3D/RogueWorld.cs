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

public readonly record struct Strike(Creature Attacker, Creature Target);

/// <summary>
/// Holds the rules: the hero acts, then every monster acts.
/// </summary>
public sealed class RogueWorld
{
    public const int LastDepth = 5;

    private const int ViewRadius = 7;
    private const int HuntDistance = 10;
    private const int PotionHealing = 12;
    private const int MaxMessages = 5;

    private readonly Random _random;
    private readonly List<Creature> _monsters = [];
    private readonly Dictionary<Point, Item> _items = [];
    private readonly List<string> _messages = [];
    private readonly List<Strike> _strikes = [];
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

    public bool IsVisible(Point position)
    {
        return Dungeon.Contains(position) && _visible[position.X, position.Y];
    }

    public bool IsExplored(Point position)
    {
        return Dungeon.Contains(position) && _explored[position.X, position.Y];
    }

    /// <summary>
    /// Gives the strikes since the last call, for the animations.
    /// </summary>
    public IReadOnlyList<Strike> TakeStrikes()
    {
        Strike[] strikes = [.. _strikes];
        _strikes.Clear();
        return strikes;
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

    /// <summary>
    /// Moves the hero, or attacks the monster in the way. A wall costs no turn.
    /// </summary>
    public bool Move(Point direction)
    {
        var target = Hero.Position + direction;
        if (Status != GameStatus.Playing || Dungeon[target] == Tile.Wall)
        {
            return false;
        }

        if (FindMonster(target) is { } monster)
        {
            Strike(monster);
            EndTurn();
            return true;
        }

        Hero.Position = target;
        PickUp();
        if (Dungeon[target] == Tile.Stairs)
        {
            Descend();
        }
        else
        {
            EndTurn();
        }

        return true;
    }

    public void Wait()
    {
        if (Status == GameStatus.Playing)
        {
            EndTurn();
        }
    }

    public bool DrinkPotion()
    {
        if (Status != GameStatus.Playing || Potions == 0 || Hero.Health == Hero.MaxHealth)
        {
            return false;
        }

        Potions--;
        Hero.Health = Math.Min(Hero.MaxHealth, Hero.Health + PotionHealing);
        Log("The potion heals the hero");
        EndTurn();
        return true;
    }

    private Creature? FindMonster(Point position)
    {
        return _monsters.Find(monster => monster.Position == position);
    }

    private void Strike(Creature monster)
    {
        var damage = RollDamage(Hero);
        monster.Health -= damage;
        _strikes.Add(new Strike(Hero, monster));
        if (monster.IsAlive)
        {
            Log($"The hero hits the {monster.Kind} for {damage}");
            return;
        }

        _monsters.Remove(monster);
        Log($"The {monster.Kind} dies");
        Experience += monster.MaxHealth;
        while (Experience >= NextLevelExperience)
        {
            Experience -= NextLevelExperience;
            Level++;
            Hero.MaxHealth += 5;
            Hero.Health = Math.Min(Hero.MaxHealth, Hero.Health + 10);
            Hero.Attack++;
            Log($"The hero reaches level {Level}");
        }
    }

    private void PickUp()
    {
        if (!_items.Remove(Hero.Position, out var item))
        {
            return;
        }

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
        Hero.Position = Dungeon.Start;
        _visible = new bool[Dungeon.Width, Dungeon.Height];
        _explored = new bool[Dungeon.Width, Dungeon.Height];
        ClearLevel();
        Populate();
        Look();
        Log($"The hero goes down to level {Depth}");
    }

    private void EndTurn()
    {
        var distances = Dungeon.MeasureDistances(Hero.Position);
        foreach (var monster in _monsters)
        {
            Act(monster, distances);
            if (!Hero.IsAlive)
            {
                Status = GameStatus.Dead;
                Log($"The {monster.Kind} kills the hero");
                break;
            }
        }

        Look();
    }

    private void Act(Creature monster, int[,] distances)
    {
        var distance = distances[monster.Position.X, monster.Position.Y];
        if (distance == 1)
        {
            var damage = RollDamage(monster);
            Hero.Health -= damage;
            _strikes.Add(new Strike(monster, Hero));
            Log($"The {monster.Kind} hits the hero for {damage}");
            return;
        }

        if (distance is < 0 or > HuntDistance || !Dungeon.HasLineOfSight(monster.Position, Hero.Position))
        {
            return;
        }

        foreach (var direction in Directions.All)
        {
            var next = monster.Position + direction;
            if (Dungeon[next] != Tile.Wall && distances[next.X, next.Y] < distance && FindMonster(next) is null)
            {
                monster.Position = next;
                return;
            }
        }
    }

    private int RollDamage(Creature attacker)
    {
        return Math.Max(1, attacker.Attack + _random.Next(-1, 2));
    }

    private void Look()
    {
        for (var x = 0; x < Dungeon.Width; x++)
        {
            for (var y = 0; y < Dungeon.Height; y++)
            {
                var position = new Point(x, y);
                var offset = position - Hero.Position;
                _visible[x, y] = (offset.X * offset.X) + (offset.Y * offset.Y) <= ViewRadius * ViewRadius
                    && Dungeon.HasLineOfSight(Hero.Position, position);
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
            var count = _random.Next(1, 2 + ((Depth + 1) / 2));
            for (var i = 0; i < count; i++)
            {
                if (PickFreeTile(room) is { } position)
                {
                    var strength = _random.Next(Depth + 2);
                    var kind = strength < 2 ? CreatureKind.Minion : strength < 5 ? CreatureKind.Rogue : CreatureKind.Warrior;
                    Place(Creature.CreateMonster(kind, position));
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
