using Microsoft.Xna.Framework;

namespace QuietVale;

public enum Command
{
    Ember,
    Frost,
    Dawn,
    Gale,
    Chime,
    Tide,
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
    Refused,
    Gale,
    LampLit,
    LampsOut,
    Traveled,
    Note,
    WrongNote,
    BellRung,
    Split,
    Chime,
    Tide,
    VoiceTaken,
    VoiceHome,
    Hooked,
    Wave,
    MirrorTurned,
    DialSleeps,
    Landed
}

public sealed record TaleEvent(TaleEventKind Kind, Fighter? Actor, Vector2 Position, int Amount = 0, string Text = "");

public enum BoltKind
{
    Neve,
    Ember,
    Dark,
    Harpoon,
    Wave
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
    public const string KnowsHild = "Knows Hild";
    public const string SledBell = "Bell";
    public const int GreatLamps = 4;
    public const string KnowsTolla = "Knows Tolla";
    public const string TunedSword = "Tuned sword";
    public const int GreatBells = 3;
    public const float NoteTime = 0.8f;
    public const float ChimeLength = 9;
    public const string KnowsMorwen = "Knows Morwen";
    public const string ToyBoat = "Toy boat";
    public const string SeaGateShrine = "Shrine of the sea gate";

    public const string KnowsAmma = "Knows Amma";
    public const string SunSword = "Sun sword";
    public const string Blanket = "Blanket";
    public const string Duet = "Duet";
    public const float RayLength = 15;

    /// <summary>
    /// Is the pace of the world while the player chooses an order. It is not zero, so that the fight still breathes.
    /// </summary>
    public const float ChoosingPace = 0.04f;

    private const float SightRange = 11;
    private const float LeashRange = 30;
    private const float PerfectBlockTime = 0.22f;
    private const int ShieldStrength = 45;

    private readonly Random _random;
    private readonly HashSet<string> _flags = [];
    private readonly List<Stone> _stones = [];
    private readonly List<Fighter> _foes = [];
    private readonly List<Bolt> _bolts = [];
    private readonly List<TaleEvent> _events = [];
    private readonly Queue<Line> _banter = new();
    private readonly List<Fighter> _struck = [];
    private readonly HashSet<string> _dark = [];
    private int _line;
    private int _combo;
    private float _dashWait;
    private float _comboWait;
    private float _neveWait;
    private float _calmTime;
    private float _subtitleTime;
    private int _calls;
    private int _nights;
    private float _listenTime;
    private readonly List<FoeMove> _heard = [];
    private bool _isRepeating;
    private float _tuneTime;
    private Vector2 _glide;
    private Vector2 _dashWay;
    private Vector2 _leapPlace;
    private Fighter? _hook;
    private float _wetTime;
    private float _whirlWait;
    private readonly Dictionary<string, int[]> _turns = [];

    public Tale(Random random, TaleData? data = null)
    {
        _random = random;
        Land = Land.Create(data?.Chapter ?? Chapter.TheQuiet);
        Shrine = Land.Marks.First(mark => mark.Kind == LandmarkKind.Shrine);
        Hero = new Fighter(FighterKind.Hero, Land.Start) { Facing = new Vector2(0, -1) };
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
            Shrine = Land.Marks.FirstOrDefault(mark => mark.Kind == LandmarkKind.Shrine && mark.Name == data.Shrine) ?? Shrine;
            Hero.Position = Shrine.Position + new Vector2(0, 2);
            Neve.Position = HasNeve ? Hero.Position + new Vector2(1.6f, 0.6f) : Neve.Position;
        }

        Potions = data?.Potions ?? PotionSize;
        Hero.MaxHealth = GetMaxHealth();
        Hero.Health = Hero.MaxHealth;
        FillWithFoes();
    }

    public Land Land { get; private set; }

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

    /// <summary>
    /// Gets how long Neve waits between two shields.
    /// </summary>
    public float ShieldPause => Has(SledBell) ? 14 : ShieldWait;

    public int PotionSize => 3 + (Has(Landmarks.PondChest) ? 1 : 0)
        + (Has(Landmarks.WaterChest) ? 1 : 0) + (Has(Landmarks.WreckChest) ? 1 : 0);

    public float Breath { get; private set; } = 60;

    public float Crescendo { get; private set; }

    /// <summary>
    /// Gets what the shield of Neve can still stop.
    /// </summary>
    public int Shield { get; private set; }

    public float ShieldTime { get; private set; }

    public float ShieldDelay { get; private set; }

    public float PlayTime { get; private set; }

    public Landmark Shrine { get; private set; }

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

    public bool IsGateOpen => Chapter is (>= Chapter.TheChoirmaster and <= Chapter.TheEnd) or (>= Chapter.TheWarden and <= Chapter.TheThaw)
        or (>= Chapter.TheListener and <= Chapter.TheChorus)
        or (>= Chapter.TheCaptain and <= Chapter.TheSail) or >= Chapter.TheFirst;

    /// <summary>
    /// Gets if the land is free, so that no enemy is left in it.
    /// </summary>
    public bool IsCalm => Chapter is Chapter.TheWayHome or Chapter.TheEnd or Chapter.TheLastLamp or Chapter.TheThaw or Chapter.TheVerse or Chapter.TheChorus
        or Chapter.TheTide or Chapter.TheSail or >= Chapter.TheEvening;

    /// <summary>
    /// Gets the number of great lamps that burn.
    /// </summary>
    public int Lamps => Land.Marks.Count(mark => mark.Kind == LandmarkKind.Lamp && mark.Name != Landmarks.HighLamp && Has(mark.Name));

    /// <summary>
    /// Gets if lamps of the last fight are out, which protects the Warden.
    /// </summary>
    public bool IsDark => _dark.Count > 0;

    /// <summary>
    /// Gets if reflections of the Listener are left, which protects it.
    /// </summary>
    public bool IsSplit => _foes.Exists(foe => foe.Kind == FighterKind.Reflection && foe.IsAlive);

    /// <summary>
    /// Gets the moves of the hero that the Listener heard, and did not repeat yet.
    /// </summary>
    public IReadOnlyList<FoeMove> Heard => _heard;

    /// <summary>
    /// Gets the number of great bells that ring.
    /// </summary>
    public int Bells => Land.Marks.Count(mark => mark.Kind == LandmarkKind.Bell && mark.Name != Landmarks.Heart && Has(mark.Name));

    /// <summary>
    /// Gets the number of lost voices that are home.
    /// </summary>
    public int Voices => Harbour.Voices.Count(voice => Has(GetHome(voice)));

    /// <summary>
    /// Gets the lost voice that follows the hero.
    /// </summary>
    public LostVoice? Carried => Harbour.Voices.FirstOrDefault(voice => Has(voice.Name) && !Has(GetHome(voice)));

    /// <summary>
    /// Gets the number of sun dials that sleep.
    /// </summary>
    public int SleepingDials => Dials.All.Count(dial => Has(dial.Name));

    /// <summary>
    /// Gets how many great things of the land are done, which changes its light.
    /// </summary>
    public int Progress => Land.Kind == LandKind.Island ? SleepingDials : Lamps + Bells + Voices;

    /// <summary>
    /// Gets the bell that plays its tune, or waits for the answer.
    /// </summary>
    public Landmark? Bell { get; private set; }

    public bool IsBellPlaying => Bell is { } bell && _tuneTime < Tunes.Get(bell.Name).Count * NoteTime;

    /// <summary>
    /// Gets the number of notes that the bell has played.
    /// </summary>
    public int HeardNotes { get; private set; }

    /// <summary>
    /// Gets the number of notes that the hero has played back.
    /// </summary>
    public int FoundNotes { get; private set; }

    /// <summary>
    /// Gets if a wrong note was played, after which the colors of the tune are shown.
    /// </summary>
    public bool HasMissed { get; private set; }

    /// <summary>
    /// Gets the note that sounds now, and how loud it is.
    /// </summary>
    public (int Note, float Strength)? Sound => Bell is { } bell && IsBellPlaying && _tuneTime >= 0
        ? (Tunes.Get(bell.Name)[(int)(_tuneTime / NoteTime)], MathF.Sin(MathF.PI * (_tuneTime % NoteTime / NoteTime))) : null;

    /// <summary>
    /// Gets how long each blow still rings twice.
    /// </summary>
    public float ChimeTime { get; private set; }

    /// <summary>
    /// Gets the one who pulls the hero with a rope now.
    /// </summary>
    public Fighter? Puller => Hero.State == FighterState.Stunned ? _hook : null;

    public Fighter? Boss => _foes.FirstOrDefault(foe => foe.IsBoss);

    public bool IsFighting => _foes.Exists(foe => foe.IsAlive && foe.IsAngry);

    public int Echoes => _flags.Count(flag => flag.StartsWith("Echo", StringComparison.Ordinal));

    /// <summary>
    /// Gets the damage of a blow of the sword, before its stone.
    /// </summary>
    public int Attack => 9 + (2 * Level) + (Has(SharpSword) ? 7 : 0) + (Has(TunedSword) ? 7 : 0);

    /// <summary>
    /// Gets the flag of a voice that is home.
    /// </summary>
    public static string GetHome(LostVoice voice)
    {
        return $"{voice.Name} is home";
    }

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
                var missing = Land.Marks.Where(mark => mark.Kind == LandmarkKind.Stone && !Has(mark.Name)).ToList();
                var place = missing[0].Name == Landmarks.FrostStone ? "wood" : "pond";
                var text = missing.Count == 2 ? "Find the songs of the wood and of the pond" : $"Find the song of the {place}";
                return (text, [.. missing.Select(mark => mark.Position)]);
            case Chapter.TheGate:
                return ("Open the pass to Stillgrave", [Landmarks.Get("Gate").Position]);
            case Chapter.TheChoirmaster:
                return (Has("Met") ? "Stop the Choirmaster" : "Find who keeps the songs", [Land.Arena]);
            case Chapter.TheWayHome:
                return ("Carry the last song to the well", [Land.Square]);
            case Chapter.TheEnd:
                return ("The first snow falls. Talk to Maud", [Landmarks.Get(Landmarks.Maud).Position]);
            case Chapter.TheLamps when !Has(KnowsHild):
                return ("Talk to Hild, by the fire", [Landmarks.Get(Landmarks.Hild).Position]);
            case Chapter.TheLamps:
                return ($"Light the great lamps: {Lamps} of {GreatLamps}", FindMarks(LandmarkKind.Lamp));
            case Chapter.ThePass:
                return ("Open the pass to the high lamp", [Landmarks.Get("Pass").Position]);
            case Chapter.TheWarden when IsDark:
                return ("The dark protects the Warden: light the lamps", FindMarks(LandmarkKind.Brazier));
            case Chapter.TheWarden:
                return (Has("Met") ? "Break the ice of the Warden" : "Find who puts out the lamps", [Land.Arena]);
            case Chapter.TheLastLamp:
                return ("Light the high lamp", FindMarks(LandmarkKind.Lamp));
            case Chapter.TheThaw:
                return ("Something hums under the mountain. Talk to Wend", [Landmarks.Get(Landmarks.Wend).Position]);
            case Chapter.TheDeep or Chapter.TheVerse when Bell is not null:
                return (IsBellPlaying ? "Listen, and look at the colors" : $"Touch the crystals in the same order: {FoundNotes} of {Tunes.Get(Bell.Name).Count}", [Bell.Position]);
            case Chapter.TheDeep when !Has(KnowsTolla):
                return ("Talk to Tolla, by the fire", [Landmarks.Get(Landmarks.Tolla).Position]);
            case Chapter.TheDeep:
                return ($"Make the crystal bells ring: {Bells} of {GreatBells}", FindMarks(LandmarkKind.Bell));
            case Chapter.TheDoor:
                return ("Open the lower door", [Landmarks.Get("Door").Position]);
            case Chapter.TheListener when IsSplit:
                return ("Break the reflections: they protect the Listener", [.. _foes.Where(foe => foe.Kind == FighterKind.Reflection && foe.IsAlive).Select(foe => foe.Position)]);
            case Chapter.TheListener:
                return (Has("Met") ? "Calm the Listener" : "Find the one who hums", [Land.Arena]);
            case Chapter.TheVerse:
                return ("Play the end of the song, on the heart", FindMarks(LandmarkKind.Bell));
            case Chapter.TheChorus:
                return ("Some voices are missing. Talk to Tolla", [Landmarks.Get(Landmarks.Tolla).Position]);
            case Chapter.TheRain when !Has(KnowsMorwen):
                return ("Talk to Morwen, by the fire", [Landmarks.Get(Landmarks.Morwen).Position]);
            case Chapter.TheRain when Carried is { } voice:
                // shows all who still wait, because the color of the lantern tells who is the right one
                return ($"Bring the {voice.ColorName} voice to the {voice.ColorName} lantern",
                    [.. Harbour.Voices.Where(other => !Has(GetHome(other))).Select(other => Landmarks.Get(other.Owner).Position)]);
            case Chapter.TheRain:
                return ($"Find the lost voices: {Voices} of {Harbour.Voices.Count} are home", FindMarks(LandmarkKind.Voice));
            case Chapter.TheChain:
                return ("Open the sea gate", [Landmarks.Get("Sea gate").Position]);
            case Chapter.TheCaptain:
                return (Has("Met") ? "Stop the Captain" : "Find who keeps the chain", [Land.Arena]);
            case Chapter.TheTide:
                return ("Turn the wheel of the chain", FindMarks(LandmarkKind.Wheel));
            case Chapter.TheSail:
                return ("The ship is ready. Talk to Marrec", [Landmarks.Get(Landmarks.Marrec).Position]);
            case Chapter.TheNoon when !Has(KnowsAmma):
                return ("Talk to Amma, by the fire", [Landmarks.Get(Landmarks.Amma).Position]);
            case Chapter.TheNoon when Dials.All.FirstOrDefault(dial => !Has(dial.Name) && Vector2.Distance(dial.Center, Hero.Position) < 13) is { } dial:
                // shows the mirror where the light goes wrong, which is always the one to turn
                return ("Turn the mirrors, until the light goes into the pale crystal", [dial.Mirrors[dial.Trace(GetTurns(dial)).Lit - 1]]);
            case Chapter.TheNoon:
                return ($"Put the sun dials to sleep: {SleepingDials} of {Dials.All.Count}", [.. Dials.All.Where(dial => !Has(dial.Name)).Select(dial => dial.Center)]);
            case Chapter.TheStair:
                return ("Open the gate of the first stone", [Landmarks.Get("Stair").Position]);
            case Chapter.TheFirst:
                return (Has("Met") ? "Stop the dance of Solenne" : "Find the one who holds the sun", [Land.Arena]);
            case Chapter.TheEvening:
                return ("Put a hand on the first stone", FindMarks(LandmarkKind.First));
            case Chapter.TheFeast:
                return ("Everybody is here. Talk to Maud, by the well", [Landmarks.Get(Landmarks.Maud).Position]);
            default:
                return ("It is late, and all is well", []);
        }
    }

    private Vector2[] FindMarks(LandmarkKind kind)
    {
        return [.. Land.Marks.Where(mark => mark.Kind == kind && IsThere(mark)).Select(mark => mark.Position)];
    }

    /// <summary>
    /// Tells if something is still there for the hero.
    /// </summary>
    public bool IsThere(Landmark mark)
    {
        return mark.Kind switch
        {
            LandmarkKind.Person => mark.Name switch
            {
                Landmarks.Neve => !HasNeve,
                Landmarks.Wend => Chapter == Chapter.TheThaw,
                Landmarks.Keeper => Chapter == Chapter.TheLastLamp,
                Landmarks.Solenne => Chapter == Chapter.TheEvening,
                Landmarks.Marrec => Chapter is Chapter.TheTide or Chapter.TheSail,
                _ => true
            },
            LandmarkKind.Lamp => !Has(mark.Name) && (mark.Name != Landmarks.HighLamp || Chapter == Chapter.TheLastLamp),
            LandmarkKind.Brazier => _dark.Contains(mark.Name),
            LandmarkKind.Bell => mark != Bell && !Has(mark.Name) && (mark.Name == Landmarks.Heart ? Chapter == Chapter.TheVerse : Has(KnowsTolla)),
            LandmarkKind.Crystal => Bell is { } bell && !IsBellPlaying && mark.Name.StartsWith(bell.Name, StringComparison.Ordinal),
            LandmarkKind.Stone or LandmarkKind.Echo or LandmarkKind.Chest => !Has(mark.Name),
            LandmarkKind.Gate => !IsGateOpen,
            LandmarkKind.Grave => Has(Candle) && !Has(mark.Name),
            LandmarkKind.Well => Chapter == Chapter.TheWayHome,
            LandmarkKind.Voice => Has(KnowsMorwen) && !Has(mark.Name),
            LandmarkKind.Wheel => Chapter == Chapter.TheTide,
            LandmarkKind.Mirror => Has(KnowsAmma) && !Has(Dials.Find(mark.Name)!.Name),
            LandmarkKind.First => Chapter == Chapter.TheEvening,
            _ => true
        };
    }

    /// <summary>
    /// Finds what the hero can use here. Nothing can be used in a fight, except the lamps that the Warden puts out.
    /// </summary>
    public Landmark? FindUse()
    {
        if (IsDark && Talk is null && Hero.IsAlive)
        {
            return Land.Marks.FirstOrDefault(mark => mark.Kind == LandmarkKind.Brazier && IsThere(mark) && Vector2.Distance(mark.Position, Hero.Position) < mark.Reach);
        }

        return Talk is not null || !Hero.IsAlive || _foes.Exists(foe => foe.IsAlive && foe.IsAngry && Vector2.Distance(foe.Position, Hero.Position) < 14)
            ? null
            : Land.Marks.Where(mark => mark.Kind != LandmarkKind.Echo && IsThere(mark) && Vector2.Distance(mark.Position, Hero.Position) < mark.Reach)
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
        StepTune(elapsed);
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
        return 100 + (12 * (Level - 1)) + (Has(Landmarks.GraveChest) ? 25 : 0) + (Has(Landmarks.PineChest) ? 25 : 0) + (Has(Landmarks.ShaftChest) ? 25 : 0)
            + (Has(Landmarks.RopeChest) ? 25 : 0) + (Has(Landmarks.PoolChest) ? 25 : 0);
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
        Forget();
        _nights = 0;
        _dark.Clear();
        _hook = null;
        if (IsCalm)
        {
            return;
        }

        foreach (var (kind, x, y) in Land.Foes)
        {
            var foe = new Fighter(kind, FindFree(new Vector2(x, y)));
            var angle = _random.NextSingle() * MathHelper.TwoPi;
            foe.Facing = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            foe.Enter(FighterState.Asleep);
            _foes.Add(foe);
        }

        var boss = new Fighter(Land.BossKind, Land.Arena + new Vector2(0, -6));
        boss.Enter(FighterState.Asleep);
        _foes.Add(boss);
    }

    private Vector2 FindFree(Vector2 point)
    {
        for (var i = 0; i < 200; i++)
        {
            // turns around the point, further and further
            var place = point + (new Vector2(MathF.Cos(i * 2.4f), MathF.Sin(i * 2.4f)) * (0.35f * MathF.Sqrt(i) * 1.2f));
            if (Land.IsFree(place, 0.7f))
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
                Chapter = Land.Kind switch
                {
                    LandKind.Island => Chapter.TheFirst,
                    LandKind.Harbour => Chapter.TheCaptain,
                    LandKind.Deep => Chapter.TheListener,
                    LandKind.Road => Chapter.TheWarden,
                    _ => Chapter.TheChoirmaster
                };
                Add(TaleEventKind.GateOpened, null, Land.Gate);
                break;
            case TalkEnd.StartFight:
                _flags.Add("Met");
                WakeBoss();
                break;
            case TalkEnd.ResumeFight:
                Boss?.Enter(FighterState.Recover, 1.2f);
                break;
            case TalkEnd.Travel:
                Travel(Chapter.TheLamps);
                break;
            case TalkEnd.Descend:
                Travel(Chapter.TheDeep);
                break;
            case TalkEnd.MeetTolla:
                _flags.Add(KnowsTolla);
                break;
            case TalkEnd.Split:
                Boss?.Enter(FighterState.Recover, 1.2f);
                SplitBoss();
                break;
            case TalkEnd.CalmListener:
                Chapter = Chapter.TheVerse;
                EndFight();
                Shrine = Landmarks.Get("Shrine of the heart");
                break;
            case TalkEnd.FinishDeep:
                Chapter = Chapter.TheChorus;
                Shrine = Landmarks.Get("Shrine of the camp");
                Add(TaleEventKind.Finished, null, Hero.Position);
                break;
            case TalkEnd.TuneSword:
                _flags.Add(TunedSword);
                Learn(50);
                Add(TaleEventKind.ChestOpened, null, Hero.Position, 0, "Tuned sword: +7 attack");
                break;
            case TalkEnd.Sail:
                Travel(Chapter.TheRain);
                break;
            case TalkEnd.MeetMorwen:
                _flags.Add(KnowsMorwen);
                break;
            case TalkEnd.GiveVoice:
                BringHome();
                break;
            case TalkEnd.GiveBoat:
                _flags.Add(ToyBoat);
                Learn(60);
                Add(TaleEventKind.ChestOpened, null, Hero.Position, 0, "The step of Perrin: Rowan runs faster");
                break;
            case TalkEnd.CalmCaptain:
                Chapter = Chapter.TheTide;
                EndFight();
                Shrine = Landmarks.Get(SeaGateShrine);
                break;
            case TalkEnd.FinishRain:
                Chapter = Chapter.TheSail;
                Shrine = Landmarks.Get("Shrine of the quay");
                Add(TaleEventKind.Finished, null, Hero.Position);
                break;
            case TalkEnd.SailSouth:
                Travel(Chapter.TheNoon);
                break;
            case TalkEnd.MeetAmma:
                _flags.Add(KnowsAmma);
                break;
            case TalkEnd.GiveDuet:
                _flags.Add(Duet);
                Add(TaleEventKind.ChestOpened, null, Hero.Position, 0, "Neve sings along: the Crescendo is stronger, and heals");
                break;
            case TalkEnd.SetLens:
                _flags.Add(SunSword);
                Learn(70);
                Add(TaleEventKind.ChestOpened, null, Hero.Position, 0, "Lens in the sword: the third blow is much stronger");
                break;
            case TalkEnd.GiveBlanket:
                _flags.Add(Blanket);
                Learn(70);
                Add(TaleEventKind.ChestOpened, null, Hero.Position, 0, "Shell of Ilo: the breath comes back faster");
                break;
            case TalkEnd.CalmSolenne:
                Chapter = Chapter.TheEvening;
                EndFight();
                Shrine = Landmarks.Get("Shrine of the stair");
                break;
            case TalkEnd.GoHome:
                Travel(Chapter.TheFeast);
                break;
            case TalkEnd.FinishTale:
                Chapter = Chapter.TheLastSong;
                Add(TaleEventKind.Finished, null, Hero.Position);
                break;
            case TalkEnd.MeetHild:
                _flags.Add(KnowsHild);
                break;
            case TalkEnd.DarkenLamps:
                Boss?.Enter(FighterState.Recover, 1.2f);
                PutOutLamps();
                break;
            case TalkEnd.FreeWarden:
                Chapter = Chapter.TheLastLamp;
                EndFight();
                Shrine = Landmarks.Get("Shrine of the pass");
                break;
            case TalkEnd.FinishRoad:
                Chapter = Chapter.TheThaw;
                _flags.Add(Landmarks.HighLamp);
                Shrine = Landmarks.Get("Shrine of the inn");
                Add(TaleEventKind.LampLit, null, Landmarks.Get(Landmarks.HighLamp).Position);
                Add(TaleEventKind.Finished, null, Hero.Position);
                break;
            case TalkEnd.GiveLetters:
                _flags.Add(SledBell);
                Learn(40);
                Add(TaleEventKind.ChestOpened, null, Hero.Position, 0, "Bell of the sled: Neve's shield comes back sooner");
                break;
            case TalkEnd.FreeSongs:
                Chapter = Chapter.TheWayHome;
                EndFight();
                // starts again from the graves, so that the way home is walked in full
                Shrine = Landmarks.Get("Shrine of the graves");
                Say("Way home");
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

    private void EndFight()
    {
        _foes.RemoveAll(foe => !foe.IsBoss);
        _bolts.Clear();
        _dark.Clear();
        Boss?.Enter(FighterState.Dead);
        Hero.Health = Hero.MaxHealth;
        Add(TaleEventKind.BossDown, null, Land.Arena);
    }

    /// <summary>
    /// Goes to the land of another chapter. The hero keeps all that was learned.
    /// </summary>
    private void Travel(Chapter chapter)
    {
        Chapter = chapter;
        Land = Land.Create(chapter);
        Shrine = Land.Marks.First(mark => mark.Kind == LandmarkKind.Shrine);
        // forgets the last fight of the land before, because the next one has its own
        _flags.Remove("Met");
        _flags.Remove("Truth");
        _banter.Clear();
        _glide = Vector2.Zero;
        Hero.Position = Land.Start;
        Hero.Facing = new Vector2(0, -1);
        Hero.Health = Hero.MaxHealth;
        Hero.Enter(FighterState.Free);
        Neve.Position = FindFree(Land.Start + new Vector2(1.6f, 0.6f));
        Neve.Facing = Hero.Facing;
        Potions = PotionSize;
        Breath = MaxBreath;
        FillWithFoes();
        Partner = null;
        Bell = null;
        ChimeTime = 0;
        Talk = Land.Kind switch
        {
            LandKind.Feast => Story.ArriveFeast,
            LandKind.Island => Story.ArriveNoon,
            LandKind.Harbour => Story.ArriveRain,
            LandKind.Deep => Story.ArriveDeep,
            _ => Story.Arrive
        };
        Add(TaleEventKind.Traveled, null, Hero.Position);
    }

    /// <summary>
    /// Takes a lost voice along. A second one waits, because its color would hide the one of the first.
    /// </summary>
    private void TakeVoice(Landmark mark)
    {
        if (Carried is { } other)
        {
            Add(TaleEventKind.Refused, Hero, mark.Position, 0, $"Bring the {other.ColorName} voice home first");
            return;
        }

        if (IsHeld(mark))
        {
            return;
        }

        _flags.Add(mark.Name);
        Talk = Story.GetVoice(mark.Name);
        Add(TaleEventKind.VoiceTaken, null, mark.Position, GetNumber(Carried!));
    }

    /// <summary>
    /// Gets where each mirror of a dial looks now.
    /// </summary>
    public IReadOnlyList<int> GetTurns(Dial dial)
    {
        return _turns.TryGetValue(dial.Name, out var turns) ? turns : dial.Turns;
    }

    private void TurnMirror(Landmark mark)
    {
        if (IsHeld(mark))
        {
            return;
        }

        var dial = Dials.Find(mark.Name)!;
        var turns = _turns[dial.Name] = [.. GetTurns(dial)];
        var index = mark.Note;
        turns[index] = (turns[index] + 1) % Dial.Ways.Length;
        Add(TaleEventKind.MirrorTurned, null, mark.Position);
        if (!dial.Trace(turns).IsDone)
        {
            return;
        }

        _flags.Add(dial.Name);
        Partner = Neve.Position;
        Talk = Story.GetDial(SleepingDials - 1);
        Chapter = SleepingDials == Dials.All.Count ? Chapter.TheStair : Chapter;
        Learn(90);
        Add(TaleEventKind.DialSleeps, null, dial.Crystal, 0, $"{dial.Name}: {SleepingDials} of {Dials.All.Count} sleep");
    }

    private static int GetNumber(LostVoice voice)
    {
        return Harbour.Voices.ToList().IndexOf(voice);
    }

    private void BringHome()
    {
        if (Carried is not { } voice)
        {
            return;
        }

        _flags.Add(GetHome(voice));
        Chapter = Voices == Harbour.Voices.Count ? Chapter.TheChain : Chapter;
        Learn(80);
        Add(TaleEventKind.VoiceHome, null, Harbour.GetLantern(voice), GetNumber(voice), $"{voice.Owner}: {Voices} of {Harbour.Voices.Count} voices are home");
    }

    private void SplitBoss()
    {
        _nights++;
        if (Boss is not { } boss)
        {
            return;
        }

        foreach (var side in new[] { -1, 1 })
        {
            var place = FindFree(boss.Position + (Turn(boss.Facing, side * MathHelper.PiOver2) * 4));
            var reflection = new Fighter(FighterKind.Reflection, place) { IsAngry = true, Facing = boss.Facing };
            reflection.Enter(FighterState.Recover, 1.2f);
            _foes.Add(reflection);
        }

        Add(TaleEventKind.Split, boss, boss.Position);
    }

    private void StartTune(Landmark bell)
    {
        if (bell.Name != Landmarks.Heart && IsHeld(bell))
        {
            return;
        }

        Bell = bell;
        HasMissed = false;
        PlayTune(0.6f);
    }

    private void PlayTune(float delay)
    {
        _tuneTime = -delay;
        HeardNotes = 0;
        FoundNotes = 0;
    }

    private void StepTune(float elapsed)
    {
        if (Bell is not { } bell)
        {
            return;
        }

        if (Vector2.Distance(Hero.Position, bell.Position) > 18 || !Hero.IsAlive || IsFighting)
        {
            Bell = null;
            return;
        }

        _tuneTime += elapsed;
        var notes = Tunes.Get(bell.Name);
        if (HeardNotes < notes.Count && _tuneTime >= HeardNotes * NoteTime)
        {
            var note = notes[HeardNotes];
            HeardNotes++;
            Add(TaleEventKind.Note, null, Landmarks.Get($"{bell.Name} {note}").Position, note);
        }
    }

    private void PlayNote(Landmark crystal)
    {
        var bell = Bell!;
        var notes = Tunes.Get(bell.Name);
        Add(TaleEventKind.Note, null, crystal.Position, crystal.Note);
        if (crystal.Note != notes[FoundNotes])
        {
            // plays it again at once, because a mistake is only a way to learn the tune
            HasMissed = true;
            Add(TaleEventKind.WrongNote, null, crystal.Position, 0, "Not this one. Listen again");
            PlayTune(1.4f);
            return;
        }

        FoundNotes++;
        if (FoundNotes < notes.Count)
        {
            return;
        }

        Bell = null;
        _flags.Add(bell.Name);
        Partner = Neve.Position;
        if (bell.Name == Landmarks.Heart)
        {
            Talk = Story.LastVerse;
            Add(TaleEventKind.BellRung, null, bell.Position);
            return;
        }

        Talk = Story.GetBell(Bells - 1);
        Chapter = Bells == GreatBells ? Chapter.TheDoor : Chapter;
        Learn(60);
        Add(TaleEventKind.BellRung, null, bell.Position, 0, $"{bell.Name}: {Bells} of {GreatBells}");
    }

    private void PutOutLamps()
    {
        _nights++;
        _dark.UnionWith(Land.Marks.Where(mark => mark.Kind == LandmarkKind.Brazier).Select(mark => mark.Name));
        Add(TaleEventKind.LampsOut, null, Land.Arena);
    }

    private void LightBrazier(Landmark mark)
    {
        _dark.Remove(mark.Name);
        Hero.Enter(FighterState.Cast, 0.3f);
        Add(TaleEventKind.LampLit, null, mark.Position);
        if (!IsDark && Boss is { } boss)
        {
            // gives a quiet moment to strike, as the prize of the three lamps
            Stun(boss, 5);
        }
    }

    private void LightLamp(Landmark mark)
    {
        if (mark.Name == Landmarks.HighLamp)
        {
            Partner = Landmarks.Get(Landmarks.Keeper).Position;
            Talk = Story.LightHighLamp;
            return;
        }

        if (IsHeld(mark))
        {
            return;
        }

        Talk = Story.GetLamp(Lamps);
        Partner = Neve.Position;
        _flags.Add(mark.Name);
        Chapter = Lamps == GreatLamps ? Chapter.ThePass : Chapter;
        Learn(40);
        Add(TaleEventKind.LampLit, null, mark.Position, 0, $"{mark.Name}: {Lamps} of {GreatLamps}");
    }

    /// <summary>
    /// Tells if enemies stand around something. Wakes them, because one who sleeps out of sight would hold it for ever.
    /// </summary>
    private bool IsHeld(Landmark mark)
    {
        var holder = _foes.Find(foe => foe.IsAlive && Vector2.Distance(foe.Position, mark.Position) < 12);
        if (holder is not null)
        {
            WakeAround(holder);
            Add(TaleEventKind.Refused, Hero, mark.Position, 0, "The silent ones are too near");
        }

        return holder is not null;
    }

    private void WakeBoss()
    {
        if (Boss is { } boss)
        {
            Forget();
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
            case LandmarkKind.Gate:
                Talk = Chapter switch
                {
                    Chapter.TheGate => Story.OpenGate,
                    Chapter.ThePass => Story.OpenPass,
                    Chapter.TheLamps => Story.ClosedPass,
                    Chapter.TheDoor => Story.OpenDoor,
                    Chapter.TheDeep => Story.ClosedDoor,
                    Chapter.TheChain => Story.OpenSeaGate,
                    Chapter.TheRain => Story.ClosedSeaGate,
                    Chapter.TheStair => Story.OpenStair,
                    Chapter.TheNoon => Story.ClosedStair,
                    _ => Story.ClosedGate
                };
                break;
            case LandmarkKind.Lamp:
                LightLamp(mark);
                break;
            case LandmarkKind.Brazier:
                LightBrazier(mark);
                break;
            case LandmarkKind.Bell:
                StartTune(mark);
                break;
            case LandmarkKind.Crystal:
                PlayNote(mark);
                break;
            case LandmarkKind.Voice:
                TakeVoice(mark);
                break;
            case LandmarkKind.Mirror:
                TurnMirror(mark);
                break;
            case LandmarkKind.First:
                Partner = Neve.Position;
                Talk = Story.LastEvening;
                break;
            case LandmarkKind.Wheel:
                Partner = Landmarks.Get(Landmarks.Marrec).Position;
                Talk = Story.LowerTheChain;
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
        if (IsHeld(mark))
        {
            return;
        }

        _flags.Add(mark.Name);
        _stones.Add(new Stone(Enum.Parse<StoneKind>(mark.Name)));
        Spell = _stones[^1].Kind;
        Chapter = Chapter == Chapter.TheSongs && _stones.Count == 3 ? Chapter.TheGate : Chapter;
        Breath = MaxBreath;
        Learn(40);
        Talk = mark.Name switch
        {
            Landmarks.FrostStone => Story.TakeFrost,
            Landmarks.GaleStone => Story.TakeGale,
            Landmarks.ChimeStone => Story.TakeChime,
            Landmarks.TideStone => Story.TakeTide,
            _ => Story.TakeDawn
        };
        Add(TaleEventKind.StoneTaken, Hero, mark.Position, 0, mark.Name);
    }

    private void OpenChest(Landmark mark)
    {
        _flags.Add(mark.Name);
        var gift = mark.Name switch
        {
            Landmarks.TowerChest => "Silver flute",
            Landmarks.WoodChest => "Star iron",
            Landmarks.PondChest or Landmarks.WaterChest or Landmarks.WreckChest => "One more potion",
            Landmarks.MarketChest => "The toy boat of Perrin",
            Landmarks.LensChest => "The big lens of Bastian",
            Landmarks.BlanketChest => "The blanket of Ilo",
            Landmarks.PoolChest => "Pearl charm: +25 health",
            Landmarks.RopeChest => "Oilskin coat: +25 health",
            Landmarks.WorkingsChest => "The lunch box of Odo",
            Landmarks.ShaftChest => "Crystal charm: +25 health",
            Landmarks.LakeChest => "Skates: faster on the ice",
            Landmarks.CampChest => "The letters of Juna",
            Landmarks.PineChest => "Fur cloak: +25 health",
            _ => "Heart charm: +25 health"
        };
        if (mark.Name is Landmarks.PondChest or Landmarks.WaterChest or Landmarks.WreckChest)
        {
            Potions++;
        }

        if (mark.Name is Landmarks.GraveChest or Landmarks.PineChest or Landmarks.ShaftChest or Landmarks.RopeChest or Landmarks.PoolChest)
        {
            Hero.MaxHealth = GetMaxHealth();
            Hero.Health += 25;
        }

        Say(mark.Name switch
        {
            Landmarks.TowerChest => "Flute",
            Landmarks.WoodChest => "Star iron",
            Landmarks.LakeChest => "Skates",
            Landmarks.CampChest => "Letters",
            Landmarks.WorkingsChest => "Lunch",
            Landmarks.MarketChest => "Toy boat",
            Landmarks.LensChest => "Lens",
            Landmarks.BlanketChest => "Blanket",
            _ => mark.Name
        });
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

        if (Land.FindArea(Hero.Position) is { } area && _flags.Add(area.Name))
        {
            Add(TaleEventKind.AreaFound, null, area.Center, 0, area.Name);
            if (HasNeve && !IsCalm)
            {
                Say(area.Place.ToString());
            }
        }

        foreach (var echo in Land.Marks.Where(mark => mark.Kind == LandmarkKind.Echo && !Has(mark.Name)))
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
        var isWalk = HasNeve && !IsFighting && _banter.Count == 0
            && Chapter is not (Chapter.TheChoirmaster or Chapter.TheEnd or Chapter.TheWarden or Chapter.TheLastLamp or Chapter.TheThaw
                or Chapter.TheListener or Chapter.TheVerse or Chapter.TheChorus or Chapter.TheCaptain or Chapter.TheTide or Chapter.TheSail or >= Chapter.TheFirst);
        _calmTime = isWalk ? _calmTime + elapsed : 0;
        var isHome = Chapter == Chapter.TheWayHome;
        if (_calmTime > (isHome ? 4 : 12))
        {
            _calmTime = 0;
            var keys = isHome ? Story.HomeWalks : Land.Kind switch
            {
                LandKind.Island => Story.NoonWalks,
                LandKind.Harbour => Story.RainWalks,
                LandKind.Deep => Story.DeepWalks,
                LandKind.Road => Story.RoadWalks,
                _ => Story.Walks
            };
            if (keys.FirstOrDefault(key => !Has($"Said {key}")) is { } next)
            {
                Say(next);
            }
        }

        if (Chapter is Chapter.TheChoirmaster or Chapter.TheWarden or Chapter.TheListener or Chapter.TheCaptain or Chapter.TheFirst && Boss is { State: FighterState.Asleep }
            && Vector2.Distance(Hero.Position, Land.Arena) < 9)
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
                Talk = Land.Kind switch
                {
                    LandKind.Island => Story.MeetSolenne,
                    LandKind.Harbour => Story.MeetCaptain,
                    LandKind.Deep => Story.MeetListener,
                    LandKind.Road => Story.MeetWarden,
                    _ => Story.MeetAldous
                };
            }
        }
    }

    private void Obey(Command command)
    {
        if (!Hero.IsAlive || Hero.State is FighterState.Dash or FighterState.Stunned)
        {
            return;
        }

        if (command <= Command.Tide && FindStone((StoneKind)command) is not null)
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
                ShieldDelay = ShieldPause;
                Neve.Enter(FighterState.Cast, 0.7f);
                Add(TaleEventKind.Shield, Neve, Hero.Position);
                break;
            case Command.Crescendo:
                Crescendo = 0;
                Hero.Enter(FighterState.Cast, 0.9f);
                Add(TaleEventKind.Crescendo, Hero, Hero.Position);
                foreach (var foe in FindFoes(Hero.Position, 9))
                {
                    Hurt(foe, Attack * (Has(Duet) ? 5 : 4));
                    Stun(foe, 1.6f);
                }

                if (Has(Duet))
                {
                    Heal(Hero.MaxHealth * 2 / 5);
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
        Hear(stone.Kind switch { StoneKind.Ember => FoeMove.Bolt, StoneKind.Dawn => FoeMove.Mend, StoneKind.Chime => FoeMove.Fan, _ => FoeMove.Ring });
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
            case StoneKind.Chime:
                ChimeTime = ChimeLength * stone.Power;
                Add(TaleEventKind.Chime, Hero, Hero.Position);
                break;
            case StoneKind.Tide:
                Add(TaleEventKind.Tide, Hero, Hero.Position);
                foreach (var foe in FindFoes(Hero.Position, 11))
                {
                    Stun(foe, 1.3f * stone.Power);
                    Hurt(foe, (int)((8 + (2 * Level)) * stone.Power));
                    for (var i = 0; i < 20 && !foe.IsBoss && Distance(foe, Hero) > 2; i++)
                    {
                        // goes in small steps, so that nobody is pulled through a wall
                        foe.Position = Land.Move(foe.Position, Vector2.Normalize(Hero.Position - foe.Position) * 0.5f, foe.Radius, IsGateOpen);
                    }
                }

                break;
            case StoneKind.Gale:
                Add(TaleEventKind.Gale, Hero, Hero.Position);
                foreach (var foe in FindFoes(Hero.Position, 8))
                {
                    var away = foe.Position - Hero.Position;
                    away = away.LengthSquared() > 0.01f ? Vector2.Normalize(away) : Hero.Facing;
                    Stun(foe, 1.5f * stone.Power);
                    Hurt(foe, (int)((10 + (2 * Level)) * stone.Power));
                    for (var i = 0; i < 10 && !foe.IsBoss; i++)
                    {
                        // goes in small steps, so that nobody is thrown through a wall
                        foe.Position = Land.Move(foe.Position, away * 0.5f, foe.Radius, IsGateOpen);
                    }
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
        _wetTime -= time;
        ShieldDelay = MathF.Max(0, ShieldDelay - time);
        ShieldTime = MathF.Max(0, ShieldTime - time);
        ChimeTime = MathF.Max(0, ChimeTime - time);
        Shield = ShieldTime > 0 ? Shield : 0;
        // gives the breath back slowly, because the blows give much more
        Breath = MathF.Min(MaxBreath, Breath + ((IsFighting ? 2 : 6) * (Has(Blanket) ? 2 : 1) * time));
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
            Hear(FoeMove.Charge);
            Add(TaleEventKind.Dash, Hero, Hero.Position);
        }

        switch (Hero.State)
        {
            case FighterState.Dash:
                Hero.Position = Land.Move(Hero.Position, _dashWay * 16.5f * time, Hero.Radius, IsGateOpen);
                return;
            case FighterState.Slash:
                StepSlash(time);
                return;
            case FighterState.Stunned when _hook is { IsAlive: true } hook && Distance(Hero, hook) > 2.6f:
                Hero.Position = Land.Move(Hero.Position, Vector2.Normalize(hook.Position - Hero.Position) * 24 * time, Hero.Radius, IsGateOpen);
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

        var isIce = Land.IsIce(Hero.Position);
        var speed = Hero.Style.Speed * (orders.IsBlocking ? 0.45f : isIce && Has(Landmarks.LakeChest) ? 1.4f : 1) * (Has(ToyBoat) ? 1.1f : 1);
        // goes on gliding for a moment on the ice, and answers at once everywhere else
        _glide = isIce ? Vector2.Lerp(_glide, move * speed, 1 - MathF.Exp(-3.2f * time)) : move * speed;
        if (_glide.LengthSquared() > 0.01f)
        {
            Hero.Position = Land.Move(Hero.Position, _glide * time, Hero.Radius, IsGateOpen);
        }

        if (move.LengthSquared() > 0.01f)
        {
            Hero.IsMoving = true;
            if (!orders.IsBlocking || FindTarget(Boss is { Kind: FighterKind.Captain, IsAngry: true } ? 20 : 8) is null)
            {
                Hero.Facing = Vector2.Normalize(move);
            }
        }

        // looks at the Captain from far away too, because the harpoon crosses the whole breakwater
        if (orders.IsBlocking && FindTarget(Boss is { Kind: FighterKind.Captain, IsAngry: true } ? 20 : 8) is { } danger)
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
        Hear(_combo == 2 ? FoeMove.Sweep : FoeMove.Strike);
        Add(TaleEventKind.Slash, Hero, Hero.Position, _combo);
    }

    private void StepSlash(float time)
    {
        // goes forward with the blow, but stops in front of the enemy
        var near = FindFoes(Hero.Position, 1.5f).Count > 0;
        if (!near && Hero.StateTime < 0.2f)
        {
            Hero.Position = Land.Move(Hero.Position, Hero.Facing * 6 * time, Hero.Radius, IsGateOpen);
        }

        if (Hero.StateTime < 0.11f)
        {
            return;
        }

        var reach = SwordStone == StoneKind.Gale ? 3.4f : 2.5f;
        foreach (var foe in FindFoes(Hero.Position, reach).Where(foe => !_struck.Contains(foe)))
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

        Breath = MathF.Min(MaxBreath, Breath + (SwordStone == StoneKind.Tide ? 13 : 8));
        RaiseCrescendo(2.5f);
        var isStopped = foe.IsGuarded && _combo != 2 && Vector2.Dot(Hero.Facing, foe.Facing) < -0.3f;
        if (isStopped)
        {
            Add(TaleEventKind.Block, foe, foe.Position);
        }

        Hurt(foe, (int)(Attack * (_combo == 2 ? Has(SunSword) ? 2.2f : 1.6f : isStopped ? 0.25f : 1) * (0.9f + (0.2f * _random.NextSingle()))));
        if (ChimeTime > 0 || (_combo == 2 && SwordStone == StoneKind.Chime))
        {
            Hurt(foe, (int)(Attack * 0.6f));
        }

        if (_combo == 2 && !foe.IsBoss)
        {
            Stun(foe, 0.55f);
        }

        if (!foe.IsBoss)
        {
            foe.Position = Land.Move(foe.Position, Hero.Facing * (_combo == 2 ? 0.9f : 0.25f), foe.Radius, IsGateOpen);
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
        damage = foe.IsBoss && (IsDark || IsSplit) ? Math.Max(1, damage / 6) : damage;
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
        if (foe.Kind == FighterKind.Reflection && !IsSplit && Boss is { } boss)
        {
            Stun(boss, 5);
        }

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
            Talk = Land.Kind switch
            {
                LandKind.Island => Story.SolenneTruth,
                LandKind.Harbour => Story.CaptainTruth,
                LandKind.Deep => Story.ListenerTruth,
                LandKind.Road => Story.WardenTruth,
                _ => Story.Truth
            };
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
            Talk = Land.Kind switch
            {
                LandKind.Island => Story.SolenneFarewell,
                LandKind.Harbour => Story.CaptainFarewell,
                LandKind.Deep => Story.ListenerFarewell,
                LandKind.Road => Story.WardenFarewell,
                _ => Story.GetFarewell(Echoes == 5)
            };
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

    private bool IsGuarding(Vector2 from)
    {
        var way = from - Hero.Position;
        return Hero.State == FighterState.Block && (way.LengthSquared() < 0.01f || Vector2.Dot(Vector2.Normalize(way), Hero.Facing) > 0.1f);
    }

    private void HurtHero(Fighter? foe, Vector2 from, int damage)
    {
        if (!Hero.IsAlive || Hero.State == FighterState.Dash)
        {
            return;
        }

        if (IsGuarding(from))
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
            Neve.Position = Land.Move(Neve.Position, Neve.Facing * speed * time, Neve.Radius, IsGateOpen);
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
            if (!foe.IsBoss && Hero.IsAlive && distance < SightRange && (IsGateOpen || Hero.Position.Y > Land.RidgeY == foe.Position.Y > Land.RidgeY))
            {
                WakeAround(foe);
                Say(Land.Kind switch
                {
                    LandKind.Island => "First noon fight",
                    LandKind.Harbour => "First rain fight",
                    LandKind.Deep => "First deep fight",
                    LandKind.Road => "First snow fight",
                    _ => "First fight"
                });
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
            if (foe.IsBoss)
            {
                _nights = 0;
                Forget();
                _dark.Clear();
                _foes.RemoveAll(other => other.Kind == FighterKind.Reflection);
            }

            return;
        }

        switch (foe.State)
        {
            case FighterState.Prepare:
                StepPrepare(foe, pace);
                break;
            case FighterState.Dash when foe.IsWhirling:
                StepWhirl(foe, pace);
                break;
            case FighterState.Dash when foe.IsLeaping:
                StepLeap(foe, pace);
                break;
            case FighterState.Dash when foe.IsShining:
                StepRays(foe, pace);
                break;
            case FighterState.Dash:
                StepCharge(foe, pace);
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
        foe.Position = Land.Move(foe.Position, way * foe.Style.Speed * speed * pace, foe.Radius, IsGateOpen);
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

        var isMage = foe.IsMage;
        // lets two enemies attack at the same time, and the others wait around
        var isTurn = _foes.Count(other => other.IsAlive && other.State == FighterState.Prepare) < 2;
        if (distance < foe.Style.Reach + (isMage ? 0 : 0.2f) && isTurn)
        {
            var move = foe.Kind switch
            {
                FighterKind.Whisperer or FighterKind.Dazzler => FoeMove.Fan,
                FighterKind.Hummer => FoeMove.Ring,
                FighterKind.Digger => FoeMove.Sweep,
                FighterKind.Hauler => FoeMove.Smash,
                _ => isMage ? FoeMove.Bolt : FoeMove.Strike
            };
            Prepare(foe, move, foe.Style.PrepareTime);
        }
        else if (foe.Kind == FighterKind.Shade && isTurn && distance is > 3 and < 9 && _random.NextSingle() < 0.8f * pace)
        {
            Prepare(foe, FoeMove.Step, 0.6f);
        }
        else if (foe.Kind == FighterKind.Boarder && isTurn && distance is > 3.4f and < 7 && _random.NextSingle() < 1.1f * pace)
        {
            Prepare(foe, FoeMove.Charge, 0.75f);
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
        if (boss.Kind == FighterKind.Listener && _isRepeating)
        {
            Repeat(boss, haste);
        }
        else if (boss.Kind == FighterKind.Solenne)
        {
            ChaseAsSolenne(boss, distance, haste, pace);
        }
        else if (_calls < calls && boss.Kind != FighterKind.Listener)
        {
            _calls = calls;
            Prepare(boss, FoeMove.Call, 1.1f);
        }
        else if (boss.Kind == FighterKind.Captain)
        {
            ChaseAsCaptain(boss, distance, haste, pace);
        }
        else if (boss.Kind != FighterKind.Choirmaster && !IsDark && !IsSplit && _nights < GetNights(boss))
        {
            Prepare(boss, boss.Kind == FighterKind.Listener ? FoeMove.Split : FoeMove.Dark, 1.2f);
        }
        else if (boss.Kind == FighterKind.Listener)
        {
            Listen(boss, distance, pace);
        }
        else if (boss.Kind == FighterKind.Lampwarden)
        {
            ChaseAsWarden(boss, distance, haste, pace);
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

    /// <summary>
    /// Fights with a heavy lamp post: each move is slow to come, and leaves time to strike back.
    /// </summary>
    private void ChaseAsWarden(Fighter boss, float distance, float haste, float pace)
    {
        Say("Warden");
        if (distance < boss.Style.Reach)
        {
            Prepare(boss, _random.Next(3) == 0 ? FoeMove.Smash : FoeMove.Swing, boss.Style.PrepareTime * haste);
        }
        else if (distance > 6.5f && _random.NextSingle() < 1.3f * pace)
        {
            Prepare(boss, haste < 1 && _random.Next(3) == 0 ? FoeMove.Ring : FoeMove.Charge, 1);
        }
        else
        {
            Walk(boss, boss.Facing, 1, pace);
        }
    }

    /// <summary>
    /// Pulls the hero near with a harpoon, and turns with a great axe. The turn is long, and leaves the longest time to strike back.
    /// </summary>
    private void ChaseAsCaptain(Fighter boss, float distance, float haste, float pace)
    {
        Say("Captain");
        _whirlWait -= pace;
        if (_whirlWait <= 0 && distance < 7)
        {
            _whirlWait = 9;
            Prepare(boss, FoeMove.Whirl, 1.1f);
        }
        else if (distance < boss.Style.Reach)
        {
            Prepare(boss, _random.Next(2) == 0 ? FoeMove.Smash : FoeMove.Swing, boss.Style.PrepareTime * haste);
        }
        else if (distance > 5.5f && _random.NextSingle() < 1.2f * pace)
        {
            Prepare(boss, Has("Truth") && _random.Next(2) == 0 ? FoeMove.Wave : FoeMove.Harpoon, 1);
        }
        else
        {
            Walk(boss, boss.Facing, 1, pace);
        }
    }

    /// <summary>
    /// Dances: three blows on the beat and then a rest, a leap to come near, and rays of light that turn like the hand of a dial.
    /// </summary>
    private void ChaseAsSolenne(Fighter boss, float distance, float haste, float pace)
    {
        Say("Solenne");
        _whirlWait -= pace;
        // stays away from the first stone, which would stand in the way of the one who walks along
        if (_whirlWait <= 0 && distance < 9 && Vector2.Distance(boss.Position, Land.Arena) < 7)
        {
            _whirlWait = 11;
            // starts with the hero in the middle of a gap, so that there is time to see where the light goes
            var way = Hero.Position - boss.Position;
            boss.Ray = MathF.Atan2(way.Y, way.X) + (MathHelper.Pi / RayCount);
            boss.RaySide = _random.Next(2) == 0 ? 1 : -1;
            Prepare(boss, FoeMove.Rays, 1.3f);
        }
        else if (distance < boss.Style.Reach + 0.4f)
        {
            boss.Beat = 0;
            Prepare(boss, FoeMove.Waltz, boss.Style.PrepareTime * haste);
        }
        else if (distance > 5.5f && _random.NextSingle() < 1.3f * pace)
        {
            Prepare(boss, FoeMove.Leap, 0.8f);
        }
        else
        {
            Walk(boss, boss.Facing, 1, pace);
        }
    }

    /// <summary>
    /// Gets the number of rays, which grows when the evening comes near.
    /// </summary>
    private int RayCount => Has("Truth") ? 3 : 2;

    /// <summary>
    /// Gets the directions of the rays of light around somebody.
    /// </summary>
    public IEnumerable<Vector2> GetRays(Fighter foe)
    {
        return Enumerable.Range(0, RayCount).Select(i => Turn(Vector2.UnitX, foe.Ray + (i * MathHelper.TwoPi / RayCount)));
    }

    private void StepRays(Fighter foe, float pace)
    {
        // starts slowly, and never turns faster than somebody who walks around
        foe.Ray += foe.RaySide * 0.75f * MathF.Min(1, foe.StateTime) * pace;
        var way = Hero.Position - foe.Position;
        foreach (var ray in GetRays(foe))
        {
            var along = Vector2.Dot(way, ray);
            if (_wetTime <= 0 && along is > 0 and < RayLength && MathF.Abs((way.X * ray.Y) - (way.Y * ray.X)) < 0.6f && Hero.State != FighterState.Dash)
            {
                _wetTime = 1;
                HurtHero(null, foe.Position, foe.Style.Damage * 3 / 5);
            }
        }

        if (foe.StateTime >= foe.StateDuration)
        {
            foe.Enter(FighterState.Recover, 1.6f);
        }
    }

    /// <summary>
    /// Jumps to the place where the hero stood, so that a few steps are enough.
    /// </summary>
    private void StepLeap(Fighter foe, float pace)
    {
        var way = _leapPlace - foe.Position;
        var rest = MathF.Max(foe.StateDuration - foe.StateTime, pace);
        foe.Position = way.Length() > 1.2f ? Land.Move(foe.Position, way * MathF.Min(1, pace / rest), foe.Radius, IsGateOpen) : foe.Position;
        if (foe.StateTime < foe.StateDuration)
        {
            return;
        }

        Add(TaleEventKind.Landed, foe, foe.Position);
        foe.Enter(FighterState.Recover, 1.1f);
        if (Distance(foe, Hero) < 2.8f)
        {
            HurtHero(foe, foe.Position, foe.Style.Damage);
        }
    }

    /// <summary>
    /// Turns after the hero, a little slower than a run, until the axe is too heavy.
    /// </summary>
    private void StepWhirl(Fighter foe, float pace)
    {
        foe.Turn(Hero.Position);
        foe.Position = Distance(foe, Hero) > 1.6f ? Land.Move(foe.Position, foe.Facing * 5 * pace, foe.Radius, IsGateOpen) : foe.Position;
        foe.IsMoving = true;
        if (Distance(foe, Hero) < 3 && _wetTime <= 0)
        {
            _wetTime = 0.7f;
            HurtHero(null, foe.Position, foe.Style.Damage / 2);
        }

        if (foe.StateTime >= foe.StateDuration)
        {
            foe.Enter(FighterState.Recover, 2.4f);
        }
    }

    /// <summary>
    /// Sends a line of water over the whole breakwater, with a gap to stand in.
    /// </summary>
    private void SendWave(Fighter foe, int damage)
    {
        const int half = 8;
        const float space = 1.3f;
        var side = new Vector2(-foe.Facing.Y, foe.Facing.X);
        // keeps the gap near the hero, so that a few steps are enough
        var way = Hero.Position - foe.Position;
        var gap = Math.Clamp((int)MathF.Round(Vector2.Dot(way, side) / space) + _random.Next(-3, 4), 1 - half, half - 1);
        for (var i = -half; i <= half; i++)
        {
            if (Math.Abs(i - gap) > 1)
            {
                _bolts.Add(new Bolt(BoltKind.Wave, foe.Position + foe.Facing + (side * (i * space)), foe.Facing * 7, damage * 2 / 3, null) { Life = 3.6f });
            }
        }

        Add(TaleEventKind.Wave, foe, foe.Position);
    }

    /// <summary>
    /// Pulls the hero to the one who threw the harpoon, unless the shield was up.
    /// </summary>
    private void Hook(Fighter foe, Bolt bolt)
    {
        var isStopped = IsGuarding(bolt.Position - bolt.Velocity);
        HurtHero(null, bolt.Position - bolt.Velocity, bolt.Damage);
        if (isStopped || !Hero.IsAlive || Talk is not null)
        {
            return;
        }

        _hook = foe;
        Hero.Enter(FighterState.Stunned, 0.6f);
        Add(TaleEventKind.Hooked, Hero, Hero.Position);
        // leaves the time to get away after the pull
        Prepare(foe, FoeMove.Smash, 1.35f);
    }

    /// <summary>
    /// Waits for the moves of the hero. When nothing comes for a while, it hums a move of its own.
    /// </summary>
    private void Listen(Fighter boss, float distance, float pace)
    {
        const float memory = 1.1f;
        const float patience = 2.8f;
        _listenTime += pace;
        if (_heard.Count > 0 && _listenTime > memory)
        {
            Say("Listener");
            _isRepeating = true;
        }
        else if (_heard.Count == 0 && _listenTime > patience)
        {
            _listenTime = 0;
            Prepare(boss, distance > 5 ? FoeMove.Fan : FoeMove.Ring, 0.95f);
        }
        else if (distance > 2.6f)
        {
            Walk(boss, boss.Facing, 1, pace);
        }
    }

    /// <summary>
    /// Keeps a move of the hero for the Listener, which hears nothing while it moves itself.
    /// </summary>
    private void Hear(FoeMove move)
    {
        const int most = 3;
        if (_isRepeating || _heard.Count == most || Boss is not { Kind: FighterKind.Listener, IsAngry: true, State: FighterState.Free })
        {
            return;
        }

        _listenTime = _heard.Count == 0 ? 0 : _listenTime;
        _heard.Add(move);
    }

    private void Repeat(Fighter boss, float haste)
    {
        if (_heard.Count == 0)
        {
            Forget();
            boss.Enter(FighterState.Recover, 1.7f * haste);
            return;
        }

        var move = _heard[0];
        _heard.RemoveAt(0);
        var duration = (move is FoeMove.Strike ? 0.55f : 0.7f) * haste;
        Prepare(boss, move, duration);
        foreach (var reflection in _foes.Where(foe => foe is { Kind: FighterKind.Reflection, IsAlive: true, State: FighterState.Free } && move != FoeMove.Mend))
        {
            Prepare(reflection, move, duration);
        }
    }

    private void Forget()
    {
        _heard.Clear();
        _isRepeating = false;
        _listenTime = 0;
    }

    /// <summary>
    /// Runs straight ahead, so that a step to the side is always enough.
    /// </summary>
    private void StepCharge(Fighter foe, float pace)
    {
        var before = foe.Position;
        foe.Position = Land.Move(foe.Position, foe.Facing * (foe.Kind == FighterKind.Lampwarden ? 14 : 11) * pace, foe.Radius, IsGateOpen);
        foe.IsMoving = true;
        if (!foe.HasStruck && Distance(foe, Hero) < foe.Radius + 1)
        {
            foe.HasStruck = true;
            HurtHero(foe, before, foe.Style.Damage);
        }

        if (foe.HasStruck || foe.StateTime >= foe.StateDuration || Vector2.Distance(before, foe.Position) < 3 * pace)
        {
            foe.Enter(FighterState.Recover, _isRepeating ? 0.15f : foe.Style.RecoverTime);
        }
    }

    /// <summary>
    /// Gets how many times the lamps are put out, or the boss splits, at this point of the fight.
    /// </summary>
    private int GetNights(Fighter boss)
    {
        return !Has("Truth") ? 0 : boss.Health <= boss.MaxHealth / 4 ? 2 : boss.Health <= boss.MaxHealth / 2 ? 1 : 0;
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
                foe.Position = Land.Move(foe.Position, foe.Facing * 1.6f * pace, foe.Radius, IsGateOpen);
            }
            else if (foe.Attack == FoeMove.Waltz && Distance(foe, Hero) > 2.4f)
            {
                // goes forward with each blow, as in a dance
                foe.Position = Land.Move(foe.Position, foe.Facing * 3.4f * pace, foe.Radius, IsGateOpen);
            }

            return;
        }

        Deliver(foe);
        if (foe is { State: FighterState.Prepare, Attack: FoeMove.Waltz, Beat: < 2 })
        {
            foe.Beat++;
            Prepare(foe, FoeMove.Waltz, Has("Truth") ? 0.5f : 0.6f);
            return;
        }

        // leaves the blow that comes after a step, which has just begun
        if (foe.State == FighterState.Prepare && foe.StateTime >= foe.StateDuration)
        {
            // goes from one repeated move to the next, and rests after the last one
            foe.Enter(FighterState.Recover, foe.IsBoss && _isRepeating ? 0.12f : foe.Style.RecoverTime * (0.8f + (0.5f * _random.NextSingle())));
        }
    }

    private void Deliver(Fighter foe)
    {
        var way = Hero.Position - foe.Position;
        var distance = way.Length();
        var front = distance < 0.01f ? 1 : Vector2.Dot(way / distance, foe.Facing);
        // makes the far places more dangerous than the first ones
        var damage = (int)(foe.Style.Damage * (foe.IsBoss ? 1 : Land.GetDanger(foe.Home)));
        switch (foe.Attack)
        {
            case FoeMove.Strike when distance < foe.Style.Reach + 0.7f && front > 0.4f:
                // shares the strength between the blows, because the Listener often gives two of them
                HurtHero(foe, foe.Position, foe.Kind == FighterKind.Listener ? damage * 2 / 3 : damage);
                break;
            case FoeMove.Swing when distance < foe.Style.Reach + 0.8f && front > -0.1f:
                HurtHero(foe, foe.Position, damage);
                break;
            case FoeMove.Smash when distance < foe.Style.Reach + 1 && front > 0.6f:
                HurtHero(foe, foe.Position, damage * 4 / 3);
                break;
            case FoeMove.Charge:
                foe.HasStruck = false;
                foe.Enter(FighterState.Dash, foe.Kind == FighterKind.Lampwarden ? 0.85f : 0.45f);
                break;
            case FoeMove.Waltz when distance < foe.Style.Reach + 0.8f && front > 0.1f:
                // strikes harder with the third blow, the one that can be seen from far away
                HurtHero(foe, foe.Position, foe.Beat == 2 ? damage : damage * 3 / 5);
                break;
            case FoeMove.Leap:
                _leapPlace = Hero.Position;
                foe.Enter(FighterState.Dash, 0.65f);
                break;
            case FoeMove.Rays:
                foe.Enter(FighterState.Dash, 5.6f);
                break;
            case FoeMove.Whirl:
                foe.Enter(FighterState.Dash, 2.6f);
                break;
            case FoeMove.Harpoon:
                _bolts.Add(new Bolt(BoltKind.Harpoon, foe.Position + foe.Facing, foe.Facing * 21, damage / 3, null) { Life = 1.1f });
                Add(TaleEventKind.Cast, foe, foe.Position);
                break;
            case FoeMove.Wave:
                SendWave(foe, damage);
                break;
            case FoeMove.Mend:
                foe.Health = Math.Min(foe.MaxHealth, foe.Health + 60);
                Add(TaleEventKind.Heal, foe, foe.Position, 60);
                break;
            case FoeMove.Sweep when distance < foe.Style.Reach + 1.2f:
                HurtHero(foe, foe.Position, damage);
                break;
            case FoeMove.Bolt:
                Shoot(foe, foe.Facing, damage);
                break;
            case FoeMove.Fan:
                var half = foe.IsBoss ? 2 : 1;
                for (var i = -half; i <= half; i++)
                {
                    Shoot(foe, Turn(foe.Facing, i * 0.3f), damage * 2 / 3);
                }

                break;
            case FoeMove.Ring:
                var count = foe.IsBoss ? 12 : 8;
                for (var i = 0; i < count; i++)
                {
                    Shoot(foe, Turn(foe.Facing, i * MathHelper.TwoPi / count), foe.IsBoss ? damage / 2 : damage);
                }

                break;
            case FoeMove.Split:
                SplitBoss();
                break;
            case FoeMove.Dark:
                PutOutLamps();
                break;
            case FoeMove.Step:
                foe.Position = FindFree(Hero.Position - (Hero.Facing * 2.8f));
                foe.Turn(Hero.Position);
                Prepare(foe, FoeMove.Strike, 0.7f);
                break;
            case FoeMove.Call:
                var kind = foe.Kind switch { FighterKind.Captain => FighterKind.Boarder, FighterKind.Lampwarden => FighterKind.Drifter, _ => FighterKind.Minion };
                for (var i = 0; i < (foe.Kind == FighterKind.Captain ? 2 : 3); i++)
                {
                    var helper = new Fighter(kind, FindFree(foe.Position + (Turn(foe.Facing, (i - 1) * 1.6f) * 4))) { IsAngry = true };
                    helper.Enter(FighterState.Recover, 1.2f);
                    _foes.Add(helper);
                    Add(TaleEventKind.Awake, helper, helper.Position);
                }

                break;
        }
    }

    private void Shoot(Fighter foe, Vector2 way, int damage)
    {
        // aims longer and shoots faster with a crossbow
        _bolts.Add(new Bolt(BoltKind.Dark, foe.Position + (way * foe.Style.Size), way * (foe.Kind == FighterKind.Harpooner ? 15 : 9.5f), damage, null));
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
            if (bolt.Kind == BoltKind.Harpoon)
            {
                if (Vector2.Distance(bolt.Position, Hero.Position) < 0.9f && Hero.State != FighterState.Dash && Boss is { } boss)
                {
                    bolt.Life = 0;
                    Hook(boss, bolt);
                }

                continue;
            }

            if (bolt.Kind == BoltKind.Wave)
            {
                // wets the hero once, because two parts of the same wave often come together
                if (Vector2.Distance(bolt.Position, Hero.Position) < 0.8f && Hero.State != FighterState.Dash && _wetTime <= 0)
                {
                    _wetTime = 0.9f;
                    HurtHero(null, bolt.Position - bolt.Velocity, bolt.Damage);
                }

                continue;
            }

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
