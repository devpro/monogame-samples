using Microsoft.Xna.Framework;

namespace FallenKeep;

/// <summary>
/// What has just happened in a fight, for the sounds and the shake of the pad.
/// </summary>
public enum Happening
{
    Swing,
    Roll,
    Drink,
    Hit,
    HeavyHit,
    Parry,
    Fall,
    Block,
    Growl,
    Bark,
    Yelp,
    Hiss,
    Call
}

/// <summary>
/// Steps the player and the foes together, and lets their blades hit.
/// </summary>
public sealed class Battle(Obstacles obstacles, Random random)
{
    private const float LockReach = 60;
    private const float AimReach = 8;
    private const float DangerReach = 16;
    private const float PackReach = 14;

    private readonly HashSet<(Knight Striker, int Swing, Knight Body)> _hits = [];
    private readonly Dictionary<Knight, int> _acts = [];
    private readonly Dictionary<Knight, int> _swings = [];
    private readonly HashSet<Foe> _calls = [];
    private float _freeze;
    private Foe? _victim;
    private float _thud;
    private bool _hasCalled;

    public Knight Player { get; private set; } = null!;

    public List<Foe> Foes { get; } = [];

    /// <summary>
    /// Gets the foe that the camera and the blade follow.
    /// </summary>
    public Foe? Target { get; private set; }

    /// <summary>
    /// Gets the foe that a quick strike would stab now, because he is open or does not look.
    /// </summary>
    public Foe? Opening { get; private set; }

    /// <summary>
    /// Gets the souls of the foes who have fallen in this step.
    /// </summary>
    public int Souls { get; private set; }

    /// <summary>
    /// Gets the foes who have fallen in this step.
    /// </summary>
    public List<Foe> Fallen { get; } = [];

    public List<(Happening Kind, Vector2 Place, bool IsPlayer)> Happenings { get; } = [];

    public bool IsFighting => Foes.Any(foe => foe.IsAwake);

    /// <summary>
    /// Gets the guardian or the keeper while he fights.
    /// </summary>
    public Foe? Boss => Foes.Find(foe => foe is { IsBoss: true, IsAwake: true });

    /// <summary>
    /// Gets the one whose fight has its own music, who is a boss or the knight of the graveyard.
    /// </summary>
    public Foe? Champion => Boss ?? Foes.Find(foe => foe is { IsBlackKnight: true, IsAwake: true });

    /// <summary>
    /// Gets the pace of the animations, which is zero for a very short time after a hit, so that the blade feels heavy.
    /// </summary>
    public float Pace => _freeze > 0 ? 0 : 1;

    public void Start(Knight player, IEnumerable<Foe> foes)
    {
        (Player, Target, Opening, Souls, _freeze, _victim, _thud, _hasCalled) = (player, null, null, 0, 0, null, 0, false);
        Foes.Clear();
        Foes.AddRange(foes);
        _hits.Clear();
        _acts.Clear();
        _swings.Clear();
        _calls.Clear();
    }

    /// <summary>
    /// Looks at the foe closest to the middle of the view, even far away and before he knows it, or lets him go.
    /// </summary>
    public void SwitchLock(Vector2 view)
    {
        Target = Target is null ? FindFoe(view, LockReach, 0.7f, true) : null;
    }

    /// <summary>
    /// Goes from the foe in view to the next one beside him.
    /// </summary>
    /// <param name="side">A positive number for the right, and a negative one for the left.</param>
    public void MoveLock(float side)
    {
        if (Target is not { } target || target.Body.Place == Player.Place)
        {
            return;
        }

        var view = target.Body.Place - Player.Place;
        // leaves out the far ones during a fight, or the view would jump over the hills
        var reach = view.Length() < 20 ? 26 : LockReach;
        view.Normalize();
        var right = new Vector2(-view.Y, view.X) * MathF.Sign(side);
        Target = Foes.Where(foe => foe != target && !foe.Body.IsDead && Vector2.Distance(foe.Body.Place, Player.Place) < reach)
            .Select(foe => (Foe: foe, Way: foe.Body.Place - Player.Place))
            .Select(entry => (entry.Foe, Angle: MathF.Atan2(Vector2.Dot(entry.Way, right), Vector2.Dot(entry.Way, view)), Length: entry.Way.Length()))
            .Where(entry => entry.Angle is > 0.01f and < 2.4f)
            .OrderBy(entry => entry.Angle + (entry.Length * 0.02f))
            .Select(entry => entry.Foe).FirstOrDefault(foe => !obstacles.IsHidden(Player.Place, foe.Body.Place)) ?? target;
    }

    public void Step(float elapsed, KnightOrder order)
    {
        Happenings.Clear();
        Souls = 0;
        Fallen.Clear();
        if (_freeze > 0)
        {
            _freeze -= elapsed;
            // keeps the presses of a frozen moment
            Player.Step(0, order, obstacles);
            return;
        }

        if (Target is { } target && ((target.Body.IsDead && !Player.IsStabbing) || Player.IsDead || Vector2.Distance(target.Body.Place, Player.Place) > LockReach + 4))
        {
            // goes on to the next foe who fights, so that the view does not get lost
            Target = target.Body.IsDead && !Player.IsDead ? Foes.Where(foe => foe.IsAwake).MinBy(foe => Vector2.Distance(foe.Body.Place, Player.Place)) : null;
        }

        // makes a fast crouch cost breath beside a foe who knows nothing yet, or it would be the best way to go everywhere
        Player.IsInDanger = IsFighting || (Player.IsCrouched && Foes.Exists(foe => !foe.Body.IsDead && Vector2.Distance(foe.Body.Place, Player.Place) < DangerReach));
        Opening = FindOpening();
        var acts = Player.Acts;
        Player.Step(elapsed, order with { Aim = GetAim(order), IsWatching = Target is not null, Opening = Opening?.Body.Place - Player.Place }, obstacles);
        if (Player.IsStabbing && Player.Acts != acts && Opening is { } victim)
        {
            Stab(victim);
        }

        foreach (var foe in Foes)
        {
            // lets nobody strike during a stab, which the player cannot stop
            var mayStrike = !Player.IsStabbing && !Foes.Exists(other => other != foe && other.Body.IsStriking);
            foe.Body.Step(elapsed, foe.Think(elapsed, Player, mayStrike, obstacles, random), obstacles);
        }

        WakePacks();
        FollowQueen();
        FinishStab(elapsed);
        KeepApart();
        foreach (var foe in Foes)
        {
            Strike(Player, foe.Body, foe);
            Strike(foe.Body, Player, null);
        }

        foreach (var knight in Foes.Select(foe => foe.Body).Prepend(Player))
        {
            Report(knight);
        }
    }

    /// <summary>
    /// Lets an animal that wakes call those around it.
    /// </summary>
    private void WakePacks()
    {
        foreach (var foe in Foes.Where(foe => foe is { IsBeast: true, IsQueen: false }))
        {
            if (!foe.IsAwake)
            {
                _calls.Remove(foe);
            }
            else if (_calls.Add(foe))
            {
                Happenings.Add((foe.Body.Beast == Beast.Spider ? Happening.Hiss : Happening.Growl, foe.Body.Place, false));
                if (foe.IsWerewolf)
                {
                    foe.Body.Roar();
                }

                if (foe.Body.Beast == Beast.Wolf)
                {
                    Foes.FindAll(other => other.Body.Beast == Beast.Wolf && Vector2.Distance(other.Body.Place, foe.Body.Place) < PackReach).ForEach(other => other.Wake());
                }
            }
        }
    }

    /// <summary>
    /// Lets the Queen call the knights of the throne at half of her life, and frees them when she falls.
    /// </summary>
    private void FollowQueen()
    {
        if (Foes.Find(foe => foe.IsQueen) is not { } queen)
        {
            return;
        }

        var sentinels = Foes.Where(foe => foe.IsSentinel && !foe.Body.IsDead).ToList();
        if (queen.Body.IsDead)
        {
            foreach (var sentinel in sentinels)
            {
                sentinel.Body.TakeBlow(new Blow(0, float.MaxValue, 0, false));
                Happenings.Add((Happening.Fall, sentinel.Body.Place, false));
            }
        }
        else if (!queen.IsAwake)
        {
            _hasCalled = false;
            queen.Body.Equip(Build.Queen);
        }
        else if (!_hasCalled && !queen.Body.IsBusy && queen.Body.HealthShare < 0.5f)
        {
            _hasCalled = true;
            queen.Body.Equip(Build.Unveiled);
            queen.Body.Roar();
            Happenings.Add((Happening.Call, queen.Body.Place, false));
            sentinels.ForEach(sentinel => sentinel.Wake());
        }
    }

    /// <summary>
    /// Brings the two bodies together, so that the blade goes through the foe in the picture too.
    /// </summary>
    private void Stab(Foe victim)
    {
        const float distance = 1.19f;
        var face = Knight.ToDirection(victim.Body.Heading);
        var isBehind = Vector2.Dot(victim.Body.Place - Player.Place, face) > 0;
        var way = isBehind ? face : -face;
        Player.HoldStab(victim.Body.Place - (way * distance * (1 + victim.Body.Size) / 2), way);
        victim.Body.TakeStab(Player.StabDamage, isBehind);
        _victim = victim;
        Happenings.Add((Happening.Swing, Player.Place, true));
    }

    /// <summary>
    /// Counts the stab at the moment when the blade goes in, and lets the body fall later.
    /// </summary>
    private void FinishStab(float elapsed)
    {
        // is the time from the blade to the ground in the animation
        const float fall = 1.9f;
        if (_thud > 0)
        {
            _thud -= elapsed;
            if (_thud <= 0 && _victim is { } fallen)
            {
                Happenings.Add((Happening.Fall, fallen.Body.Place, false));
            }
        }

        if (_victim is not { Body.IsPierced: true } victim)
        {
            return;
        }

        _freeze = 0.09f;
        Happenings.Add((Happening.HeavyHit, victim.Body.Place, false));
        if (victim.Body.IsDead)
        {
            Souls += victim.Souls;
            Fallen.Add(victim);
            _thud = fall;
        }
        else
        {
            victim.Wake();
        }
    }

    private Vector2? GetAim(KnightOrder order)
    {
        if (Target is { } target && Vector2.Distance(target.Body.Place, Player.Place) < AimReach)
        {
            return target.Body.Place - Player.Place;
        }

        // helps a strike that goes almost to a foe
        var way = order.Move.LengthSquared() > 0.01f ? Vector2.Normalize(order.Move) : Knight.ToDirection(Player.Heading);
        return (FindFoe(way, 4, 0.55f) ?? Target) is { } foe ? foe.Body.Place - Player.Place : null;
    }

    private Foe? FindOpening()
    {
        return Foes.Where(foe => !foe.Body.IsDead && IsOpening(foe))
            .OrderBy(foe => Vector2.Distance(foe.Body.Place, Player.Place)).FirstOrDefault();

        bool IsOpening(Foe foe)
        {
            var way = foe.Body.Place - Player.Place;
            var distance = way.Length() - (Knight.Radius * (foe.Body.Size - 1));
            if (distance is < 0.1f or > 2.3f || Vector2.Dot(Vector2.Normalize(way), Knight.ToDirection(Player.Heading)) < 0.4f)
            {
                return false;
            }

            // lets nobody surprise a guardian, whose fight would be too short
            // leaves the animals out, because the stab of the two bodies is made for one who stands
            return !foe.IsBeast && (foe.Body.IsOpen || (!foe.IsBoss && !foe.Body.IsStabbed && distance < 1.7f
                && Vector2.Dot(Vector2.Normalize(way), Knight.ToDirection(foe.Body.Heading)) > 0.7f));
        }
    }

    /// <param name="mustBeSeen">Leaves out the foes behind a wall or a hill.</param>
    private Foe? FindFoe(Vector2 view, float reach, float least, bool mustBeSeen = false)
    {
        return Foes.Where(foe => !foe.Body.IsDead && Vector2.Distance(foe.Body.Place, Player.Place) < reach)
            .Select(foe => (Foe: foe, Way: foe.Body.Place - Player.Place))
            .Where(entry => Vector2.Dot(Vector2.Normalize(entry.Way), view) > least)
            // prefers the middle of the view, but a close foe before a far one behind him
            .OrderBy(entry => MathF.Acos(MathF.Min(1, Vector2.Dot(Vector2.Normalize(entry.Way), view))) + (entry.Way.Length() * 0.03f))
            .Select(entry => entry.Foe).FirstOrDefault(foe => !mustBeSeen || !obstacles.IsHidden(Player.Place, foe.Body.Place));
    }

    private void Strike(Knight striker, Knight body, Foe? foe)
    {
        if (striker.Blow is not { } blow || body.IsDead || _hits.Contains((striker, blow.Number, body)))
        {
            return;
        }

        var way = body.Place - striker.Place;
        var distance = way.Length();
        var isAhead = distance < 0.9f || Vector2.Dot(way / distance, Knight.ToDirection(striker.Heading)) > 0.25f;
        if (distance > blow.Reach + (Knight.Radius * (body.Size - 1)) || !isAhead)
        {
            return;
        }

        if (body.IsParrying && Vector2.Dot(-way, Knight.ToDirection(body.Heading)) > 0)
        {
            striker.Break();
            body.EndParry();
            _freeze = 0.09f;
            Happenings.Add((Happening.Parry, body.Place, body == Player));
            return;
        }

        var isGuarded = body.IsGuarding && Vector2.Dot(-way / MathF.Max(distance, 0.01f), Knight.ToDirection(body.Heading)) > 0.3f;
        if (isGuarded && !blow.IsHeavy)
        {
            _hits.Add((striker, blow.Number, body));
            foe?.Wake();
            _freeze = 0.045f;
            Happenings.Add((Happening.Block, body.Place, false));
            return;
        }

        if (!body.TakeBlow(blow))
        {
            return;
        }

        if (isGuarded)
        {
            // tears the shield aside, so that a heavy strike is the answer to it
            body.Break();
        }

        _hits.Add((striker, blow.Number, body));
        foe?.Wake();
        _freeze = blow.IsHeavy ? 0.09f : 0.045f;
        Happenings.Add((blow.IsHeavy ? Happening.HeavyHit : Happening.Hit, body.Place, body == Player));
        if (body.Beast == Beast.Wolf)
        {
            Happenings.Add((Happening.Yelp, body.Place, false));
        }

        if (body.IsDead)
        {
            Souls += foe?.Souls ?? 0;
            Fallen.AddRange(Foes.Where(other => other == foe));
            Happenings.Add((Happening.Fall, body.Place, body == Player));
        }
    }

    /// <summary>
    /// Keeps the bodies out of each other. The foes give way, or a crowd could push the player off his place.
    /// </summary>
    private void KeepApart()
    {
        foreach (var foe in Foes.Where(foe => !foe.Body.IsDead))
        {
            foreach (var other in Foes.Where(other => other != foe && !other.Body.IsDead).Select(other => other.Body).Append(Player))
            {
                var way = foe.Body.Place - other.Place;
                var least = Knight.Radius * (foe.Body.Size + other.Size);
                if (way.Length() >= least || other.IsDead)
                {
                    continue;
                }

                var push = (way.Length() > 0.01f ? Vector2.Normalize(way) : Vector2.UnitX) * (least - way.Length());
                // moves a heavy guardian less, and the player instead
                foe.Body.Push(push * (foe.IsBoss ? 0.2f : 0.7f), obstacles);
                if (other == Player)
                {
                    Player.Push(-push * (foe.IsBoss ? 0.8f : 0.3f), obstacles);
                }
            }
        }
    }

    private void Report(Knight knight)
    {
        if (knight.Blow is { } blow && _swings.GetValueOrDefault(knight) != blow.Number)
        {
            _swings[knight] = blow.Number;
            var kind = knight.Beast switch { Beast.Wolf => Happening.Bark, Beast.Spider => Happening.Hiss, _ => Happening.Swing };
            Happenings.Add((kind, knight.Place, knight == Player));
        }

        if (_acts.GetValueOrDefault(knight) == knight.Acts)
        {
            return;
        }

        _acts[knight] = knight.Acts;
        if (knight.IsRolling || knight.Clip == "Drink")
        {
            Happenings.Add((knight.IsRolling ? Happening.Roll : Happening.Drink, knight.Place, knight == Player));
        }
    }
}
