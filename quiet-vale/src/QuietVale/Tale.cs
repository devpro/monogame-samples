using Microsoft.Xna.Framework;

namespace QuietVale;

public enum Command
{
    Ember,
    Frost,
    Dawn,
    Crescendo,
    Potion,
    Shield
}

/// <summary>
/// What the player wants during one step.
/// </summary>
public readonly record struct Orders(
    Vector2 Move = default, bool IsAttacking = false, bool IsBlocking = false, bool IsDashing = false, bool IsUsing = false, bool IsChoosing = false,
    Command? Command = null);

public enum TaleEventKind
{
    Slash,
    Dash,
    Hit,
    Heal,
    Block,
    PerfectBlock,
    Blow,
    Cast,
    Burst,
    Frost,
    Crescendo,
    Shield,
    Death,
    Awake,
    LevelUp,
    StoneGrows,
    StoneTaken,
    ChestOpened,
    EchoHeard,
    Rest,
    GateOpened,
    AreaFound,
    Fall,
    Return,
    BossDown,
    Finished,
    Refused
}

public sealed record TaleEvent(TaleEventKind Kind, Fighter? Actor, Vector2 Position, int Amount = 0, string Text = "");

public enum BoltKind
{
    Neve,
    Ember,
    Dark
}

public sealed class Bolt(BoltKind kind, Vector2 position, Vector2 velocity, int damage, Fighter? target)
{
    public BoltKind Kind { get; } = kind;

    public Vector2 Position { get; set; } = position;

    public Vector2 Velocity { get; set; } = velocity;

    public int Damage { get; } = damage;

    public Fighter? Target { get; } = target;

    public float Life { get; set; } = 2.6f;
}

public sealed record TaleData
{
    public Chapter Chapter { get; init; }

    public List<string> Flags { get; init; } = [];

    public string Shrine { get; init; } = "";

    public int Level { get; init; } = 1;

    public int Experience { get; init; }

    public int Potions { get; init; }

    public Dictionary<StoneKind, int> Stones { get; init; } = [];

    public StoneKind SwordStone { get; init; }

    public StoneKind Spell { get; init; }

    public float PlayTime { get; init; }
}

/// <summary>
/// The rules of the tale: the walk, the fights, the stones and the story. It knows neither the screen nor the keys.
/// </summary>
public sealed class Tale
{
    public const int MaxBreath = 100;
    public const int MaxCrescendo = 100;
    public const float FallTime = 3.2f;
    public const float ShieldWait = 22;
    public const string SharpSword = "Sharp sword";
    public const string Tune = "Tune";
    public const string Candle = "Candle";
    public const string OskThanks = "Osk thanks";

    /// <summary>
    /// Is the pace of the world while the player chooses an order. It is not zero, so that the fight still breathes.
    /// </summary>
    public const float ChoosingPace = 0.04f;

    private const float SightRange = 11;
    private const float LeashRange = 30;
    private const float PerfectBlockTime = 0.22f;
    private const int ShieldStrength = 45;

    private static readonly (FighterKind Kind, float X, float Y)[] s_foes =
    [
        (FighterKind.Minion, 1, 19), (FighterKind.Minion, -3, -7), (FighterKind.Minion, 3, -11),
        (FighterKind.Minion, 31, 1), (FighterKind.Minion, 41, -7), (FighterKind.Rogue, 33, -4), (FighterKind.Warrior, 69, 24),
        (FighterKind.Minion, 63, 32),
        (FighterKind.Minion, -47, 6), (FighterKind.Minion, -50, 13), (FighterKind.Rogue, -53, 7), (FighterKind.Warrior, -58, 10),
        (FighterKind.Mage, -60, 14),
        (FighterKind.Rogue, -8, -36), (FighterKind.Minion, -3, -41), (FighterKind.Minion, -17, -40), (FighterKind.Minion, -27, -46),
        (FighterKind.Warrior, -26, -39), (FighterKind.Mage, -30, -43), (FighterKind.Rogue, 21, -35), (FighterKind.Rogue, 26, -41),
        (FighterKind.Mage, 19, -42), (FighterKind.Warrior, 3, -54), (FighterKind.Minion, 7, -53), (FighterKind.Minion, -42, -56),
        (FighterKind.Rogue, -46, -49),
        (FighterKind.Warrior, -21, -109), (FighterKind.Mage, -26, -107), (FighterKind.Rogue, -18, -114), (FighterKind.Minion, -28, -113),
        (FighterKind.Warrior, 33, -99), (FighterKind.Rogue, 36, -93), (FighterKind.Mage, 38, -98)
    ];

    private readonly Random _random;
    private readonly HashSet<string> _flags = [];
    private readonly List<Stone> _stones = [];
    private readonly List<Fighter> _foes = [];
    private readonly List<Bolt> _bolts = [];
    private readonly List<TaleEvent> _events = [];
    private readonly Queue<Line> _banter = new();
    private readonly List<Fighter> _struck = [];
    private int _line;
    private int _combo;
    private float _dashWait;
    private float _comboWait;
    private float _neveWait;
    private float _calmTime;
    private float _subtitleTime;
    private int _calls;
    private Vector2 _dashWay;

    public Tale(Random random, TaleData? data = null)
    {
        _random = random;
        Hero = new Fighter(FighterKind.Hero, new Vector2(0, 61)) { Facing = new Vector2(0, -1) };
        Neve = new Fighter(FighterKind.Neve, Landmarks.Get(Landmarks.Neve).Position);
        if (data is null)
        {
            _stones.Add(new Stone(StoneKind.Ember));
            Talk = Story.Opening;
        }
        else
        {
            Chapter = data.Chapter;
            _flags.UnionWith(data.Flags);
            _stones.AddRange(data.Stones.Select(stone => new Stone(stone.Key, stone.Value)).OrderBy(stone => stone.Kind));
            SwordStone = data.SwordStone;
            Spell = FindStone(data.Spell)?.Kind ?? Spell;
            Level = data.Level;
            Experience = data.Experience;
            PlayTime = data.PlayTime;
            Shrine = Landmarks.List.FirstOrDefault(mark => mark.Kind == LandmarkKind.Shrine && mark.Name == data.Shrine) ?? Shrine;
            Hero.Position = Shrine.Position + new Vector2(0, 2);
            Neve.Position = HasNeve ? Hero.Position + new Vector2(1.6f, 0.6f) : Neve.Position;
        }

        Potions = data?.Potions ?? PotionSize;
        Hero.MaxHealth = GetMaxHealth();
        Hero.Health = Hero.MaxHealth;
        FillWithFoes();
    }

    public Valley Valley { get; } = new();

    public Fighter Hero { get; }

    public Fighter Neve { get; }

    public IReadOnlyList<Fighter> Foes => _foes;

    public IReadOnlyList<Bolt> Bolts => _bolts;

    public IReadOnlyList<Stone> Stones => _stones;

    public StoneKind SwordStone { get; private set; }

    /// <summary>
    /// Gets the spell that is ready, which a single button casts.
    /// </summary>
    public StoneKind Spell { get; private set; }

    public Chapter Chapter { get; private set; }

    public int Level { get; private set; } = 1;

    public int Experience { get; private set; }

    public int NextLevel => 45 * Level;

    public int Potions { get; private set; }

    public int PotionSize => 3 + (Has(Landmarks.PondChest) ? 1 : 0);

    public float Breath { get; private set; } = 60;

    public float Crescendo { get; private set; }

    /// <summary>
    /// Gets what the shield of Neve can still stop.
    /// </summary>
    public int Shield { get; private set; }

    public float ShieldTime { get; private set; }

    public float ShieldDelay { get; private set; }

    public float PlayTime { get; private set; }

    public Landmark Shrine { get; private set; } = Landmarks.Get("Shrine of the village");

    public Talk? Talk { get; private set; }

    public Line? CurrentLine => Talk?.Lines[_line];

    /// <summary>
    /// Gets the number of the words that are said now in the talk, from zero.
    /// </summary>
    public int LineIndex => _line;

    /// <summary>
    /// Gets the one who talks with the hero.
    /// </summary>
    public Vector2? Partner { get; private set; }

    /// <summary>
    /// Gets the words that are said while the hero walks.
    /// </summary>
    public Line? Subtitle => _banter.TryPeek(out var line) ? line : null;

    public bool HasNeve => Chapter != Chapter.TheQuiet;

    public bool IsGateOpen => Chapter >= Chapter.TheChoirmaster;

    public Fighter? Boss => _foes.FirstOrDefault(foe => foe.IsBoss);

    public bool IsFighting => _foes.Exists(foe => foe.IsAlive && foe.IsAngry);

    public int Echoes => _flags.Count(flag => flag.StartsWith("Echo", StringComparison.Ordinal));

    /// <summary>
    /// Gets the damage of a blow of the sword, before its stone.
    /// </summary>
    public int Attack => 9 + (2 * Level) + (Has(SharpSword) ? 7 : 0);

    public bool Has(string flag)
    {
        return _flags.Contains(flag);
    }

    public Stone? FindStone(StoneKind kind)
    {
        return _stones.Find(stone => stone.Kind == kind);
    }

    public IReadOnlyList<TaleEvent> TakeEvents()
    {
        var events = _events.ToArray();
        _events.Clear();
        return events;
    }

    public TaleData GetData()
    {
        return new TaleData
        {
            Chapter = Chapter,
            Flags = [.. _flags.Order()],
            Shrine = Shrine.Name,
            Level = Level,
            Experience = Experience,
            Potions = Potions,
            Stones = _stones.ToDictionary(stone => stone.Kind, stone => stone.Growth),
            SwordStone = SwordStone,
            Spell = Spell,
            PlayTime = PlayTime
        };
    }

    /// <summary>
    /// Puts another stone in the sword.
    /// </summary>
    public void SetSwordStone(StoneKind kind)
    {
        if (FindStone(kind) is not null)
        {
            SwordStone = kind;
        }
    }

    /// <summary>
    /// Goes to the next spell, or back, among the stones that are found.
    /// </summary>
    public void ChangeSpell(int step)
    {
        var index = _stones.FindIndex(stone => stone.Kind == Spell) + step;
        Spell = _stones[((index % _stones.Count) + _stones.Count) % _stones.Count].Kind;
        _ = _stones.Count > 1 && _flags.Add("Did choose");
    }

    /// <summary>
    /// Gets what to do next, and the places to look for it.
    /// </summary>
    public (string Text, IReadOnlyList<Vector2> Targets) GetGoal()
    {
        switch (Chapter)
        {
            case Chapter.TheQuiet:
                return ("Talk to Maud, by the well", [Landmarks.Get(Landmarks.Maud).Position]);
            case Chapter.TheSongs:
                var missing = Landmarks.List.Where(mark => mark.Kind == LandmarkKind.Stone && !Has(mark.Name)).ToList();
                var place = missing[0].Name == Landmarks.FrostStone ? "wood" : "pond";
                var text = missing.Count == 2 ? "Find the songs of the wood and of the pond" : $"Find the song of the {place}";
                return (text, [.. missing.Select(mark => mark.Position)]);
            case Chapter.TheGate:
                return ("Open the pass to Stillgrave", [Landmarks.Get("Gate").Position]);
            case Chapter.TheChoirmaster:
                return (Has("Met") ? "Stop the Choirmaster" : "Find who keeps the songs", [Valley.Arena]);
            case Chapter.TheWayHome:
                return ("Carry the last song to the well", [Valley.Well]);
            default:
                return ("The Vale sings again", []);
        }
    }

    /// <summary>
    /// Tells if something is still there for the hero.
    /// </summary>
    public bool IsThere(Landmark mark)
    {
        return mark.Kind switch
        {
            LandmarkKind.Person => mark.Name != Landmarks.Neve || !HasNeve,
            LandmarkKind.Stone or LandmarkKind.Echo or LandmarkKind.Chest => !Has(mark.Name),
            LandmarkKind.Gate => !IsGateOpen,
            LandmarkKind.Grave => Has(Candle) && !Has(mark.Name),
            LandmarkKind.Well => Chapter == Chapter.TheWayHome,
            _ => true
        };
    }

    /// <summary>
    /// Finds what the hero can use here. Nothing can be used in a fight.
    /// </summary>
    public Landmark? FindUse()
    {
        return Talk is not null || !Hero.IsAlive || _foes.Exists(foe => foe.IsAlive && foe.IsAngry && Vector2.Distance(foe.Position, Hero.Position) < 14)
            ? null
            : Landmarks.List.Where(mark => mark.Kind != LandmarkKind.Echo && IsThere(mark) && Vector2.Distance(mark.Position, Hero.Position) < mark.Reach)
                .MinBy(mark => Vector2.Distance(mark.Position, Hero.Position));
    }

    /// <summary>
    /// Goes to the next words of a talk.
    /// </summary>
    public void Continue()
    {
        if (Talk is null)
        {
            return;
        }

        _line++;
        if (_line < Talk.Lines.Count)
        {
            return;
        }

        var end = Talk.End;
        Talk = null;
        _line = 0;
        Finish(end);
    }

    public void Step(Orders orders, float elapsed)
    {
        if (Talk is not null)
        {
            // stops everybody, because a runner would go on running on the spot while the words are read
            foreach (var fighter in _foes.Append(Hero).Append(Neve))
            {
                fighter.IsMoving = false;
            }

            return;
        }

        PlayTime += elapsed;
        StepBanter(elapsed);
        if (orders.Command is { } command)
        {
            Obey(command);
        }

        var time = elapsed * (orders.IsChoosing ? ChoosingPace : 1);
        StepHero(orders, time);
        StepNeve(time);
        foreach (var foe in _foes.ToArray())
        {
            StepFoe(foe, time);
        }

        StepBolts(time);
        _foes.RemoveAll(foe => foe.State == FighterState.Dead && foe.StateTime > 3);
        LookAround(elapsed);
    }

    /// <summary>
    /// Tells why an order cannot be given now, or nothing when it can.
    /// </summary>
    public string? GetObstacle(Command command)
    {
        return command switch
        {
            Command.Potion => Potions == 0 ? "Empty" : Hero.Health == Hero.MaxHealth ? "Full health" : null,
            Command.Crescendo => Crescendo < MaxCrescendo ? $"{(int)Crescendo}%" : null,
            Command.Shield => !HasNeve ? "Alone" : ShieldDelay > 0 ? $"{MathF.Ceiling(ShieldDelay)} s" : null,
            _ => FindStone((StoneKind)command) is not { } stone ? "Not found" : Breath < stone.Cost ? "Breath"
                : stone.Kind == StoneKind.Dawn && Hero.Health == Hero.MaxHealth ? "Full health" : null
        };
    }

    private static float Distance(Fighter one, Fighter other)
    {
        return Vector2.Distance(one.Position, other.Position);
    }

    private int GetMaxHealth()
    {
        return 100 + (12 * (Level - 1)) + (Has(Landmarks.GraveChest) ? 25 : 0);
    }

    private void Add(TaleEventKind kind, Fighter? actor, Vector2 position, int amount = 0, string text = "")
    {
        _events.Add(new TaleEvent(kind, actor, position, amount, text));
    }

    private void Say(string key)
    {
        if (_flags.Add($"Said {key}"))
        {
            foreach (var line in Story.GetBanter(key))
            {
                _banter.Enqueue(line);
            }
        }
    }

    private void StepBanter(float elapsed)
    {
        if (!_banter.TryPeek(out var line))
        {
            return;
        }

        _subtitleTime += elapsed;
        if (_subtitleTime > 1.8f + (line.Text.Length * 0.055f))
        {
            _banter.Dequeue();
            _subtitleTime = 0;
        }
    }

    private void FillWithFoes()
    {
        _foes.Clear();
        _bolts.Clear();
        _calls = 0;
        if (Chapter >= Chapter.TheWayHome)
        {
            return;
        }

        foreach (var (kind, x, y) in s_foes)
        {
            var foe = new Fighter(kind, FindFree(new Vector2(x, y)));
            var angle = _random.NextSingle() * MathHelper.TwoPi;
            foe.Facing = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            foe.Enter(FighterState.Asleep);
            _foes.Add(foe);
        }

        var boss = new Fighter(FighterKind.Choirmaster, Valley.Arena + new Vector2(0, -6));
        boss.Enter(FighterState.Asleep);
        _foes.Add(boss);
    }

    private Vector2 FindFree(Vector2 point)
    {
        for (var i = 0; i < 200; i++)
        {
            // turns around the point, further and further
            var place = point + (new Vector2(MathF.Cos(i * 2.4f), MathF.Sin(i * 2.4f)) * (0.35f * MathF.Sqrt(i) * 1.2f));
            if (Valley.IsFree(place, 0.7f))
            {
                return place;
            }
        }

        return point;
    }

    private void Finish(TalkEnd end)
    {
        switch (end)
        {
            case TalkEnd.NeveJoins:
                Chapter = Chapter.TheSongs;
                break;
            case TalkEnd.OpenGate:
                Chapter = Chapter.TheChoirmaster;
                Add(TaleEventKind.GateOpened, null, Valley.Gate);
                break;
            case TalkEnd.StartFight:
                _flags.Add("Met");
                WakeBoss();
                break;
            case TalkEnd.ResumeFight:
                Boss?.Enter(FighterState.Recover, 1.2f);
                break;
            case TalkEnd.FreeSongs:
                Chapter = Chapter.TheWayHome;
                _foes.RemoveAll(foe => !foe.IsBoss);
                _bolts.Clear();
                Boss?.Enter(FighterState.Dead);
                Hero.Health = Hero.MaxHealth;
                // starts again from the graves, so that the way home is walked in full
                Shrine = Landmarks.Get("Shrine of the graves");
                Say("Way home");
                Add(TaleEventKind.BossDown, null, Valley.Arena);
                break;
            case TalkEnd.GiveSong:
                Talk = Story.GetEnd(Has(Tune), Has(Landmarks.LisGrave));
                break;
            case TalkEnd.Finish:
                Chapter = Chapter.TheEnd;
                Shrine = Landmarks.Get("Shrine of the village");
                Add(TaleEventKind.Finished, null, Hero.Position);
                break;
            case TalkEnd.Sharpen:
                _flags.Add(SharpSword);
                Learn(30);
                Add(TaleEventKind.ChestOpened, null, Hero.Position, 0, "Sharp sword: +7 attack");
                break;
            case TalkEnd.TakeCandle:
                _flags.Add(Candle);
                Add(TaleEventKind.ChestOpened, null, Hero.Position, 0, "A candle for Lis");
                break;
            case TalkEnd.LightCandle:
                _flags.Add(Landmarks.LisGrave);
                Learn(30);
                Add(TaleEventKind.EchoHeard, null, Landmarks.Get(Landmarks.LisGrave).Position);
                break;
            case TalkEnd.ThankRowan:
                _flags.Add(OskThanks);
                Learn(30);
                Add(TaleEventKind.ChestOpened, null, Hero.Position, 0, "Osk will sleep tonight");
                break;
            case TalkEnd.LearnTune:
                _flags.Add(Tune);
                Learn(30);
                Add(TaleEventKind.ChestOpened, null, Hero.Position, 0, "Tune of Pim: the Crescendo rises faster");
                break;
        }
    }

    private void WakeBoss()
    {
        if (Boss is { } boss)
        {
            boss.IsAngry = true;
            boss.Enter(FighterState.Recover, 0.8f);
            Add(TaleEventKind.Awake, boss, boss.Position);
        }
    }

    private void Use(Landmark mark)
    {
        Hero.Turn(mark.Position);
        Partner = mark.Position;
        switch (mark.Kind)
        {
            case LandmarkKind.Person:
                Talk = Story.GetTalk(mark.Name, Chapter, Has);
                break;
            case LandmarkKind.Well:
                Talk = Story.AtTheWell;
                break;
            case LandmarkKind.Gate when Chapter == Chapter.TheGate:
                Talk = Story.OpenGate;
                break;
            case LandmarkKind.Gate:
                Talk = Story.ClosedGate;
                break;
            case LandmarkKind.Grave:
                Talk = Story.LightCandle;
                break;
            case LandmarkKind.Shrine:
                Rest(mark);
                break;
            case LandmarkKind.Stone:
                TakeStone(mark);
                break;
            case LandmarkKind.Chest:
                OpenChest(mark);
                break;
        }
    }

    private void Rest(Landmark shrine)
    {
        Shrine = shrine;
        _flags.Add(shrine.Name);
        Hero.Health = Hero.MaxHealth;
        Potions = PotionSize;
        Breath = MaxBreath;
        FillWithFoes();
        if (HasNeve && Story.GetRest(shrine.Name, Chapter) is var (key, talk) && _flags.Add(key))
        {
            Partner = Neve.Position;
            Hero.Turn(Neve.Position);
            Neve.Turn(Hero.Position);
            Talk = talk;
        }

        Add(TaleEventKind.Rest, Hero, shrine.Position, 0, shrine.Name);
    }

    private void TakeStone(Landmark mark)
    {
        if (_foes.Exists(foe => foe.IsAlive && Vector2.Distance(foe.Position, mark.Position) < 12))
        {
            Add(TaleEventKind.Refused, Hero, mark.Position, 0, "The silent ones are too near");
            return;
        }

        _flags.Add(mark.Name);
        _stones.Add(new Stone(Enum.Parse<StoneKind>(mark.Name)));
        Spell = _stones[^1].Kind;
        Chapter = _stones.Count == 3 ? Chapter.TheGate : Chapter;
        Breath = MaxBreath;
        Learn(40);
        Talk = mark.Name == Landmarks.FrostStone ? Story.TakeFrost : Story.TakeDawn;
        Add(TaleEventKind.StoneTaken, Hero, mark.Position, 0, mark.Name);
    }

    private void OpenChest(Landmark mark)
    {
        _flags.Add(mark.Name);
        var gift = mark.Name switch
        {
            Landmarks.TowerChest => "Silver flute",
            Landmarks.WoodChest => "Star iron",
            Landmarks.PondChest => "One more potion",
            _ => "Heart charm: +25 health"
        };
        if (mark.Name == Landmarks.PondChest)
        {
            Potions++;
        }

        if (mark.Name == Landmarks.GraveChest)
        {
            Hero.MaxHealth = GetMaxHealth();
            Hero.Health += 25;
        }

        Say(mark.Name switch { Landmarks.TowerChest => "Flute", Landmarks.WoodChest => "Star iron", _ => mark.Name });
        Learn(15);
        Add(TaleEventKind.ChestOpened, Hero, mark.Position, 0, gift);
    }

    private void Learn(int amount)
    {
        Experience += amount;
        while (Experience >= NextLevel)
        {
            Experience -= NextLevel;
            Level++;
            var gain = GetMaxHealth() - Hero.MaxHealth;
            Hero.MaxHealth += gain;
            Hero.Health = Math.Min(Hero.MaxHealth, Hero.Health + (Hero.MaxHealth / 2));
            Add(TaleEventKind.LevelUp, Hero, Hero.Position, Level);
        }
    }

    private void LookAround(float elapsed)
    {
        if (!Hero.IsAlive)
        {
            return;
        }

        if (Valley.FindArea(Hero.Position) is { } area && _flags.Add(area.Name))
        {
            Add(TaleEventKind.AreaFound, null, area.Center, 0, area.Name);
            if (HasNeve && Chapter < Chapter.TheWayHome)
            {
                Say(area.Place.ToString());
            }
        }

        foreach (var echo in Landmarks.List.Where(mark => mark.Kind == LandmarkKind.Echo && !Has(mark.Name)))
        {
            if (!IsFighting && HasNeve && Vector2.Distance(echo.Position, Hero.Position) < echo.Reach)
            {
                Partner = Neve.Position;
                Talk = Story.GetEcho(Echoes);
                _flags.Add(echo.Name);
                Learn(20);
                Add(TaleEventKind.EchoHeard, null, echo.Position);
                return;
            }
        }

        // keeps the walk to the last fight silent, and gives the way home its own words
        var isWalk = HasNeve && !IsFighting && _banter.Count == 0 && Chapter is not (Chapter.TheChoirmaster or Chapter.TheEnd);
        _calmTime = isWalk ? _calmTime + elapsed : 0;
        var isHome = Chapter == Chapter.TheWayHome;
        if (_calmTime > (isHome ? 4 : 12))
        {
            _calmTime = 0;
            var keys = isHome ? Story.HomeWalks : Story.Walks;
            if (keys.FirstOrDefault(key => !Has($"Said {key}")) is { } next)
            {
                Say(next);
            }
        }

        if (Chapter == Chapter.TheChoirmaster && Boss is { State: FighterState.Asleep } && Vector2.Distance(Hero.Position, Valley.Arena) < 9)
        {
            if (Has("Met"))
            {
                WakeBoss();
            }
            else
            {
                Partner = Boss.Position;
                Hero.Turn(Boss.Position);
                Boss.Turn(Hero.Position);
                Talk = Story.MeetAldous;
            }
        }
    }

    private void Obey(Command command)
    {
        if (!Hero.IsAlive || Hero.State is FighterState.Dash or FighterState.Stunned)
        {
            return;
        }

        if (command <= Command.Dawn && FindStone((StoneKind)command) is not null)
        {
            // keeps the spell ready, also when it cannot be cast yet
            _ = (StoneKind)command != Spell && _flags.Add("Did choose");
            Spell = (StoneKind)command;
        }

        if (GetObstacle(command) is { } obstacle)
        {
            Add(TaleEventKind.Refused, Hero, Hero.Position, 0, obstacle == "Breath" ? "Strike to get your breath back" : "");
            return;
        }

        _flags.Add("Did command");
        switch (command)
        {
            case Command.Potion:
                Potions--;
                Heal(50 + (3 * Level));
                break;
            case Command.Shield:
                Shield = ShieldStrength + (5 * Level);
                ShieldTime = 9;
                ShieldDelay = ShieldWait;
                Neve.Enter(FighterState.Cast, 0.7f);
                Add(TaleEventKind.Shield, Neve, Hero.Position);
                break;
            case Command.Crescendo:
                Crescendo = 0;
                Hero.Enter(FighterState.Cast, 0.9f);
                Add(TaleEventKind.Crescendo, Hero, Hero.Position);
                foreach (var foe in FindFoes(Hero.Position, 9))
                {
                    Hurt(foe, Attack * 4);
                    Stun(foe, 1.6f);
                }

                break;
            default:
                Cast(FindStone((StoneKind)command)!);
                break;
        }
    }

    private void Cast(Stone stone)
    {
        Breath -= stone.Cost;
        Hero.Enter(FighterState.Cast, 0.42f);
        switch (stone.Kind)
        {
            case StoneKind.Ember:
                var target = FindTarget(16);
                if (target is not null)
                {
                    Hero.Turn(target.Position);
                }

                _bolts.Add(new Bolt(BoltKind.Ember, Hero.Position + Hero.Facing, Hero.Facing * 15, (int)((24 + (3 * Level)) * stone.Power), target));
                Add(TaleEventKind.Cast, Hero, Hero.Position);
                break;
            case StoneKind.Frost:
                Add(TaleEventKind.Frost, Hero, Hero.Position);
                foreach (var foe in FindFoes(Hero.Position, 7.5f))
                {
                    foe.SlowTime = 5 * stone.Power;
                    Hurt(foe, (int)((12 + (2 * Level)) * stone.Power));
                }

                break;
            default:
                Heal((int)((40 + (4 * Level)) * stone.Power));
                break;
        }
    }

    private void Heal(int amount)
    {
        var gain = Math.Min(amount, Hero.MaxHealth - Hero.Health);
        Hero.Health += gain;
        Add(TaleEventKind.Heal, Hero, Hero.Position, gain);
    }

    private List<Fighter> FindFoes(Vector2 center, float range)
    {
        return [.. _foes.Where(foe => foe.IsAlive && CanBeHurt(foe) && Vector2.Distance(foe.Position, center) < range + foe.Radius)];
    }

    /// <summary>
    /// Tells if an enemy can be hurt. The last one waits for its talk.
    /// </summary>
    private static bool CanBeHurt(Fighter foe)
    {
        return !foe.IsBoss || foe.IsAngry;
    }

    /// <summary>
    /// Finds the enemy that the hero means: the nearest one, and rather in front.
    /// </summary>
    private Fighter? FindTarget(float range)
    {
        return FindFoes(Hero.Position, range).MinBy(foe =>
        {
            var way = foe.Position - Hero.Position;
            var length = way.Length();
            return length * (length < 0.01f ? 1 : 1.6f - (0.6f * Vector2.Dot(way / length, Hero.Facing)));
        });
    }

    private void StepHero(Orders orders, float time)
    {
        Hero.StateTime += time;
        _dashWait -= time;
        _comboWait -= time;
        ShieldDelay = MathF.Max(0, ShieldDelay - time);
        ShieldTime = MathF.Max(0, ShieldTime - time);
        Shield = ShieldTime > 0 ? Shield : 0;
        // gives the breath back slowly, because the blows give much more
        Breath = MathF.Min(MaxBreath, Breath + ((IsFighting ? 2 : 6) * time));
        Hero.IsMoving = false;
        if (!Hero.IsAlive)
        {
            if (Hero.StateTime > FallTime)
            {
                Return();
            }

            return;
        }

        var move = orders.Move.LengthSquared() > 1 ? Vector2.Normalize(orders.Move) : orders.Move;
        if ((Hero.State is FighterState.Dash or FighterState.Slash or FighterState.Cast or FighterState.Stunned) && Hero.StateTime >= Hero.StateDuration)
        {
            Hero.Enter(FighterState.Free);
        }

        if (orders.IsUsing && (Hero.State is FighterState.Free or FighterState.Block) && FindUse() is { } mark)
        {
            Use(mark);
            return;
        }

        if (orders.IsDashing && _dashWait <= 0 && Hero.State != FighterState.Stunned)
        {
            _dashWay = move.LengthSquared() > 0.04f ? Vector2.Normalize(move) : -Hero.Facing;
            Hero.Facing = move.LengthSquared() > 0.04f ? _dashWay : Hero.Facing;
            _dashWait = 0.62f;
            _flags.Add("Did dash");
            Hero.Enter(FighterState.Dash, 0.27f);
            Add(TaleEventKind.Dash, Hero, Hero.Position);
        }

        switch (Hero.State)
        {
            case FighterState.Dash:
                Hero.Position = Valley.Move(Hero.Position, _dashWay * 16.5f * time, Hero.Radius, IsGateOpen);
                return;
            case FighterState.Slash:
                StepSlash(time);
                return;
            case FighterState.Cast or FighterState.Stunned:
                return;
        }

        if (orders.IsBlocking != (Hero.State == FighterState.Block))
        {
            Hero.Enter(orders.IsBlocking ? FighterState.Block : FighterState.Free);
        }

        if (orders.IsAttacking && !orders.IsBlocking && !orders.IsChoosing)
        {
            StartSlash();
            return;
        }

        if (move.LengthSquared() > 0.01f)
        {
            var speed = Hero.Style.Speed * (orders.IsBlocking ? 0.45f : 1);
            Hero.Position = Valley.Move(Hero.Position, move * speed * time, Hero.Radius, IsGateOpen);
            Hero.IsMoving = true;
            if (!orders.IsBlocking || FindTarget(8) is null)
            {
                Hero.Facing = Vector2.Normalize(move);
            }
        }

        if (orders.IsBlocking && FindTarget(8) is { } danger)
        {
            Hero.Turn(danger.Position);
        }
    }

    private void StartSlash()
    {
        _combo = _comboWait > 0 ? (_combo + 1) % 3 : 0;
        _comboWait = 0.9f;
        _struck.Clear();
        _flags.Add("Did slash");
        if (FindTarget(5) is { } target)
        {
            Hero.Turn(target.Position);
        }

        Hero.Enter(FighterState.Slash, _combo == 2 ? 0.5f : 0.36f);
        Add(TaleEventKind.Slash, Hero, Hero.Position, _combo);
    }

    private void StepSlash(float time)
    {
        // goes forward with the blow, but stops in front of the enemy
        var near = FindFoes(Hero.Position, 1.5f).Count > 0;
        if (!near && Hero.StateTime < 0.2f)
        {
            Hero.Position = Valley.Move(Hero.Position, Hero.Facing * 6 * time, Hero.Radius, IsGateOpen);
        }

        if (Hero.StateTime < 0.11f)
        {
            return;
        }

        foreach (var foe in FindFoes(Hero.Position, 2.5f).Where(foe => !_struck.Contains(foe)))
        {
            var way = foe.Position - Hero.Position;
            if (way.LengthSquared() > 0.6f && Vector2.Dot(Vector2.Normalize(way), Hero.Facing) < 0.15f)
            {
                continue;
            }

            _struck.Add(foe);
            Strike(foe);
        }
    }

    private void Strike(Fighter foe)
    {
        var stone = FindStone(SwordStone);
        switch (stone?.Kind)
        {
            case StoneKind.Ember:
                foe.BurnTime = 3;
                break;
            case StoneKind.Frost:
                foe.SlowTime = MathF.Max(foe.SlowTime, 1.6f * stone.Power);
                break;
            case StoneKind.Dawn when Hero.Health < Hero.MaxHealth:
                Hero.Health = Math.Min(Hero.MaxHealth, Hero.Health + (int)(2 * stone.Power));
                break;
        }

        Breath = MathF.Min(MaxBreath, Breath + 8);
        RaiseCrescendo(2.5f);
        Hurt(foe, (int)(Attack * (_combo == 2 ? 1.6f : 1) * (0.9f + (0.2f * _random.NextSingle()))));
        if (_combo == 2 && !foe.IsBoss)
        {
            Stun(foe, 0.55f);
        }

        if (!foe.IsBoss)
        {
            foe.Position = Valley.Move(foe.Position, Hero.Facing * (_combo == 2 ? 0.9f : 0.25f), foe.Radius, IsGateOpen);
        }
    }

    private void RaiseCrescendo(float amount)
    {
        Crescendo = MathF.Min(MaxCrescendo, Crescendo + (amount * (Has(Tune) ? 1.6f : 1)));
    }

    private void Stun(Fighter foe, float duration)
    {
        if (foe.IsAlive && foe.State != FighterState.Dead)
        {
            foe.Enter(FighterState.Stunned, foe.IsBoss ? duration * 0.6f : duration);
        }
    }

    private void Hurt(Fighter foe, int damage)
    {
        if (!foe.IsAlive || foe.State == FighterState.Dead)
        {
            return;
        }

        WakeAround(foe);
        foe.Health -= damage;
        Add(TaleEventKind.Hit, foe, foe.Position, damage);
        if (foe.IsBoss)
        {
            HurtBoss(foe);
            return;
        }

        if (foe.IsAlive)
        {
            return;
        }

        foe.Health = 0;
        foe.Enter(FighterState.Dead);
        foe.IsAngry = false;
        Add(TaleEventKind.Death, foe, foe.Position);
        Learn(foe.Style.Reward);
        if (FindStone(SwordStone) is { } stone && stone.Learn(foe.Style.Reward))
        {
            Add(TaleEventKind.StoneGrows, Hero, Hero.Position, stone.Level, stone.Kind.ToString());
        }
    }

    private void HurtBoss(Fighter boss)
    {
        if (boss.Health <= boss.MaxHealth / 2 && !Has("Truth"))
        {
            _flags.Add("Truth");
            _bolts.Clear();
            Partner = boss.Position;
            Talk = Story.Truth;
        }

        if (boss.Health <= 0 && Talk is null)
        {
            // stays up for the last words
            boss.Health = 1;
            boss.IsAngry = false;
            boss.Enter(FighterState.Stunned, 1000);
            _bolts.Clear();
            foreach (var foe in _foes.Where(foe => !foe.IsBoss))
            {
                foe.IsAngry = false;
            }

            Partner = boss.Position;
            Talk = Story.GetFarewell(Echoes == 5);
        }

        boss.Health = Math.Max(1, boss.Health);
    }

    private void WakeAround(Fighter foe)
    {
        foreach (var other in _foes.Where(other => other.IsAlive && !other.IsBoss && !other.IsAngry && Distance(other, foe) < 7))
        {
            other.IsAngry = true;
            if (other.State == FighterState.Asleep)
            {
                other.Enter(FighterState.Recover, 0.9f);
                Add(TaleEventKind.Awake, other, other.Position);
            }
        }
    }

    private void HurtHero(Fighter? foe, Vector2 from, int damage)
    {
        if (!Hero.IsAlive || Hero.State == FighterState.Dash)
        {
            return;
        }

        var way = from - Hero.Position;
        var isFront = way.LengthSquared() < 0.01f || Vector2.Dot(Vector2.Normalize(way), Hero.Facing) > 0.1f;
        if (Hero.State == FighterState.Block && isFront)
        {
            _flags.Add("Did block");
            if (Hero.StateTime < PerfectBlockTime)
            {
                Breath = MathF.Min(MaxBreath, Breath + 20);
                RaiseCrescendo(8);
                Add(TaleEventKind.PerfectBlock, Hero, Hero.Position);
                if (foe is not null)
                {
                    Stun(foe, 1.6f);
                }

                return;
            }

            Add(TaleEventKind.Block, Hero, Hero.Position);
            damage = Math.Max(1, damage / 5);
        }

        if (Shield > 0)
        {
            var stopped = Math.Min(Shield, damage);
            Shield -= stopped;
            damage -= stopped;
        }

        if (damage == 0)
        {
            return;
        }

        Hero.Health = Math.Max(0, Hero.Health - damage);
        RaiseCrescendo(damage * 0.9f);
        Add(TaleEventKind.Hit, Hero, Hero.Position, damage);
        if (!Hero.IsAlive)
        {
            Hero.Enter(FighterState.Dead);
            Add(TaleEventKind.Fall, Hero, Hero.Position);
        }
    }

    /// <summary>
    /// Brings the hero back to the last shrine. Nothing is lost, because the stone still sings.
    /// </summary>
    private void Return()
    {
        Hero.Enter(FighterState.Free);
        Hero.Position = FindFree(Shrine.Position + new Vector2(0, 2));
        Hero.Health = Hero.MaxHealth;
        Neve.Position = HasNeve ? FindFree(Hero.Position + new Vector2(1.6f, 0.6f)) : Neve.Position;
        Potions = PotionSize;
        Breath = MaxBreath;
        Crescendo = 0;
        FillWithFoes();
        Add(TaleEventKind.Return, Hero, Hero.Position);
    }

    private void StepNeve(float time)
    {
        Neve.StateTime += time;
        Neve.IsMoving = false;
        _neveWait -= time;
        if (!HasNeve || !Hero.IsAlive)
        {
            return;
        }

        if (Neve.State == FighterState.Cast)
        {
            if (Neve.StateTime < Neve.StateDuration)
            {
                return;
            }

            Neve.Enter(FighterState.Free);
        }

        var target = _foes.Where(foe => foe.IsAlive && foe.IsAngry && Distance(foe, Neve) < 13).MinBy(foe => Distance(foe, Hero));
        if (target is not null && _neveWait <= 0)
        {
            _neveWait = 1.7f;
            Neve.Turn(target.Position);
            Neve.Enter(FighterState.Cast, 0.55f);
            _bolts.Add(new Bolt(BoltKind.Neve, Neve.Position + Neve.Facing, Neve.Facing * 13, 5 + (2 * Level), target));
            return;
        }

        if (Distance(Hero, Neve) > 20)
        {
            // comes back out of sight, because a companion who is lost behind a rock is a burden
            Neve.Position = FindFree(Hero.Position - (Hero.Facing * 3));
            return;
        }

        // walks beside the hero, because behind is where the camera stands
        var side = new Vector2(-Hero.Facing.Y, Hero.Facing.X);
        side *= Vector2.Dot(Neve.Position - Hero.Position, side) < 0 ? -1 : 1;
        var goal = Hero.Position + (side * (target is null ? 2.2f : 4)) + (Hero.Facing * (target is null ? 0.4f : -2));
        var gap = Vector2.Distance(goal, Neve.Position);
        if (gap > (Hero.IsMoving ? 0.4f : 1.6f))
        {
            Neve.Turn(goal);
            var speed = gap > 3 ? 8.4f : gap > 1 ? 6.8f : 5;
            Neve.Position = Valley.Move(Neve.Position, Neve.Facing * speed * time, Neve.Radius, IsGateOpen);
            Neve.IsMoving = true;
        }
    }

    private void StepFoe(Fighter foe, float time)
    {
        var pace = time * foe.Pace;
        foe.StateTime += foe.State == FighterState.Dead ? time : pace;
        foe.IsMoving = false;
        if (foe.State == FighterState.Dead)
        {
            return;
        }

        foe.SlowTime -= time;
        StepBurn(foe, time);
        if (!foe.IsAlive || Talk is not null)
        {
            return;
        }

        var distance = Distance(foe, Hero);
        if (!foe.IsAngry)
        {
            if (!foe.IsBoss && Hero.IsAlive && distance < SightRange && (IsGateOpen || Hero.Position.Y > Valley.RidgeY == foe.Position.Y > Valley.RidgeY))
            {
                WakeAround(foe);
                Say("First fight");
            }
            else if (foe.State != FighterState.Asleep && !foe.IsBoss)
            {
                GoHome(foe, pace);
            }

            return;
        }

        if (!Hero.IsAlive || Vector2.Distance(foe.Position, foe.Home) > LeashRange || distance > LeashRange)
        {
            foe.IsAngry = false;
            foe.Health = foe.MaxHealth;
            foe.Enter(foe.IsBoss ? FighterState.Asleep : FighterState.Free);
            foe.Position = foe.IsBoss ? foe.Home : foe.Position;
            _calls = foe.IsBoss ? 0 : _calls;
            return;
        }

        switch (foe.State)
        {
            case FighterState.Prepare:
                StepPrepare(foe, pace);
                break;
            case FighterState.Recover or FighterState.Stunned when foe.StateTime < foe.StateDuration:
                break;
            default:
                if (foe.State != FighterState.Free)
                {
                    foe.Enter(FighterState.Free);
                }

                Chase(foe, distance, pace);
                break;
        }
    }

    private void StepBurn(Fighter foe, float time)
    {
        if (foe.BurnTime <= 0)
        {
            return;
        }

        foe.BurnTime -= time;
        foe.BurnRest += (2 + (0.6f * Level)) * (FindStone(StoneKind.Ember)?.Power ?? 1) * time;
        if (foe.BurnRest >= 5)
        {
            foe.BurnRest -= 5;
            Hurt(foe, 5);
        }
    }

    private void GoHome(Fighter foe, float pace)
    {
        if (Vector2.Distance(foe.Position, foe.Home) < 1)
        {
            foe.Enter(FighterState.Asleep);
            return;
        }

        foe.Turn(foe.Home);
        Walk(foe, foe.Facing, 0.8f, pace);
    }

    private void Walk(Fighter foe, Vector2 way, float speed, float pace)
    {
        // keeps the enemies apart, so that each of them can be seen
        foreach (var other in _foes.Where(other => other != foe && other.IsAlive && Distance(other, foe) < 1.5f * foe.Style.Size))
        {
            var away = foe.Position - other.Position;
            way += away.LengthSquared() > 0.001f ? Vector2.Normalize(away) * 0.8f : Vector2.UnitX;
        }

        way = way.LengthSquared() > 1 ? Vector2.Normalize(way) : way;
        var before = foe.Position;
        foe.Position = Valley.Move(foe.Position, way * foe.Style.Speed * speed * pace, foe.Radius, IsGateOpen);
        foe.IsMoving = Vector2.Distance(before, foe.Position) > 0.2f * foe.Style.Speed * pace;
    }

    private void Chase(Fighter foe, float distance, float pace)
    {
        foe.Turn(Hero.Position);
        if (foe.IsBoss)
        {
            ChaseAsBoss(foe, distance, pace);
            return;
        }

        var isMage = foe.Kind == FighterKind.Mage;
        // lets two enemies attack at the same time, and the others wait around
        var isTurn = _foes.Count(other => other.IsAlive && other.State == FighterState.Prepare) < 2;
        if (distance < foe.Style.Reach + (isMage ? 0 : 0.2f) && isTurn)
        {
            Prepare(foe, isMage ? FoeMove.Bolt : FoeMove.Strike, foe.Style.PrepareTime);
        }
        else if (isMage && distance < 6)
        {
            Walk(foe, -foe.Facing, 0.8f, pace);
        }
        else if (distance > (isTurn ? foe.Style.Reach * 0.85f : 3.6f))
        {
            Walk(foe, foe.Facing, 1, pace);
        }
    }

    private void ChaseAsBoss(Fighter boss, float distance, float pace)
    {
        var isLate = boss.Health < boss.MaxHealth / 2;
        var haste = isLate ? 0.82f : 1;
        var calls = boss.Health < boss.MaxHealth * 0.35f ? 2 : boss.Health < boss.MaxHealth * 0.75f ? 1 : 0;
        if (_calls < calls)
        {
            _calls = calls;
            Prepare(boss, FoeMove.Call, 1.1f);
        }
        else if (distance < boss.Style.Reach)
        {
            Prepare(boss, _random.Next(3) == 0 ? FoeMove.Sweep : FoeMove.Strike, boss.Style.PrepareTime * haste);
        }
        else if (distance > 5 && _random.NextSingle() < 1.8f * pace)
        {
            Prepare(boss, isLate && _random.Next(2) == 0 ? FoeMove.Step : FoeMove.Fan, 0.85f * haste);
        }
        else
        {
            Walk(boss, boss.Facing, isLate ? 1.25f : 1, pace);
        }
    }

    private void Prepare(Fighter foe, FoeMove move, float duration)
    {
        foe.Attack = move;
        foe.Enter(FighterState.Prepare, duration);
        Add(TaleEventKind.Blow, foe, foe.Position);
    }

    private void StepPrepare(Fighter foe, float pace)
    {
        // follows the hero at the start only, so that a dash to the side works
        if (foe.StateTime < foe.StateDuration * 0.6f)
        {
            foe.Turn(Hero.Position);
        }

        if (foe.StateTime < foe.StateDuration)
        {
            if (foe.Attack == FoeMove.Strike && Distance(foe, Hero) > 1.4f * foe.Style.Size)
            {
                foe.Position = Valley.Move(foe.Position, foe.Facing * 1.6f * pace, foe.Radius, IsGateOpen);
            }

            return;
        }

        Land(foe);
        if (foe.State == FighterState.Prepare)
        {
            foe.Enter(FighterState.Recover, foe.Style.RecoverTime * (0.8f + (0.5f * _random.NextSingle())));
        }
    }

    private void Land(Fighter foe)
    {
        var way = Hero.Position - foe.Position;
        var distance = way.Length();
        var front = distance < 0.01f ? 1 : Vector2.Dot(way / distance, foe.Facing);
        // makes the enemies of the graves stronger than the ones of the fields
        var damage = (int)(foe.Style.Damage * (foe.IsBoss ? 1 : foe.Home.Y < Valley.RidgeY ? 1.5f : foe.Home.Y < -12 ? 1.2f : 1));
        switch (foe.Attack)
        {
            case FoeMove.Strike when distance < foe.Style.Reach + 0.7f && front > 0.4f:
                HurtHero(foe, foe.Position, damage);
                break;
            case FoeMove.Sweep when distance < foe.Style.Reach + 1.2f:
                HurtHero(foe, foe.Position, damage);
                break;
            case FoeMove.Bolt:
                Shoot(foe, foe.Facing, damage);
                break;
            case FoeMove.Fan:
                for (var i = -2; i <= 2; i++)
                {
                    Shoot(foe, Turn(foe.Facing, i * 0.3f), damage * 2 / 3);
                }

                break;
            case FoeMove.Step:
                foe.Position = FindFree(Hero.Position - (Hero.Facing * 2.8f));
                foe.Turn(Hero.Position);
                Prepare(foe, FoeMove.Strike, 0.7f);
                break;
            case FoeMove.Call:
                for (var i = 0; i < 3; i++)
                {
                    var helper = new Fighter(FighterKind.Minion, FindFree(foe.Position + (Turn(foe.Facing, (i - 1) * 1.6f) * 4))) { IsAngry = true };
                    helper.Enter(FighterState.Recover, 1.2f);
                    _foes.Add(helper);
                    Add(TaleEventKind.Awake, helper, helper.Position);
                }

                break;
        }
    }

    private void Shoot(Fighter foe, Vector2 way, int damage)
    {
        _bolts.Add(new Bolt(BoltKind.Dark, foe.Position + (way * foe.Style.Size), way * 9.5f, damage, null));
        Add(TaleEventKind.Cast, foe, foe.Position);
    }

    private static Vector2 Turn(Vector2 way, float angle)
    {
        return Vector2.Transform(way, Matrix.CreateRotationZ(angle));
    }

    private void StepBolts(float time)
    {
        foreach (var bolt in _bolts.ToArray())
        {
            if (bolt.Target is { IsAlive: true } target)
            {
                var speed = bolt.Velocity.Length();
                var way = target.Position - bolt.Position;
                bolt.Velocity = way.LengthSquared() > 0.01f ? Vector2.Normalize(way) * speed : bolt.Velocity;
            }

            bolt.Life -= time;
            bolt.Position += bolt.Velocity * time;
            if (bolt.Kind == BoltKind.Dark)
            {
                if (Vector2.Distance(bolt.Position, Hero.Position) < 0.8f && Hero.State != FighterState.Dash)
                {
                    HurtHero(null, bolt.Position - bolt.Velocity, bolt.Damage);
                    bolt.Life = 0;
                }

                continue;
            }

            if (FindFoes(bolt.Position, 0.6f).Count == 0)
            {
                continue;
            }

            bolt.Life = 0;
            foreach (var foe in FindFoes(bolt.Position, bolt.Kind == BoltKind.Ember ? 3 : 0.6f).Take(bolt.Kind == BoltKind.Ember ? 99 : 1))
            {
                foe.BurnTime = bolt.Kind == BoltKind.Ember ? 4 : foe.BurnTime;
                Hurt(foe, bolt.Damage);
            }

            if (bolt.Kind == BoltKind.Ember)
            {
                Add(TaleEventKind.Burst, null, bolt.Position);
            }
        }

        _bolts.RemoveAll(bolt => bolt.Life <= 0);
    }
}
