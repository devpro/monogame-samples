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
    Fall
}

/// <summary>
/// Steps the player and the foes together, and lets their blades hit.
/// </summary>
public sealed class Battle(Obstacles obstacles, Random random)
{
    private const float LockReach = 22;
    private const float DangerReach = 16;

    private readonly HashSet<(Knight Striker, int Swing, Knight Body)> _hits = [];
    private readonly Dictionary<Knight, int> _acts = [];
    private readonly Dictionary<Knight, int> _swings = [];
    private float _freeze;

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

    public List<(Happening Kind, Vector2 Place, bool IsPlayer)> Happenings { get; } = [];

    public bool IsFighting => Foes.Any(foe => foe.IsAwake);

    /// <summary>
    /// Gets the guardian while he fights.
    /// </summary>
    public Foe? Guardian => Foes.Find(foe => foe is { IsGuardian: true, IsAwake: true });

    /// <summary>
    /// Gets the pace of the animations, which is zero for a very short time after a hit, so that the blade feels heavy.
    /// </summary>
    public float Pace => _freeze > 0 ? 0 : 1;

    public void Start(Knight player, IEnumerable<Foe> foes)
    {
        (Player, Target, Opening, Souls, _freeze) = (player, null, null, 0, 0);
        Foes.Clear();
        Foes.AddRange(foes);
        _hits.Clear();
        _acts.Clear();
        _swings.Clear();
    }

    /// <summary>
    /// Looks at the foe closest to the middle of the view, or lets him go.
    /// </summary>
    public void SwitchLock(Vector2 view)
    {
        Target = Target is null ? FindFoe(view, LockReach, 0.7f) : null;
    }

    public void Step(float elapsed, KnightOrder order)
    {
        Happenings.Clear();
        Souls = 0;
        if (_freeze > 0)
        {
            _freeze -= elapsed;
            // keeps the presses of a frozen moment
            Player.Step(0, order, obstacles);
            return;
        }

        if (Target is { } target && (target.Body.IsDead || Player.IsDead || Vector2.Distance(target.Body.Place, Player.Place) > LockReach + 4))
        {
            // goes on to the next foe who fights, so that the view does not get lost
            Target = target.Body.IsDead && !Player.IsDead ? Foes.Where(foe => foe.IsAwake).MinBy(foe => Vector2.Distance(foe.Body.Place, Player.Place)) : null;
        }

        // makes a fast crouch cost breath beside a foe who knows nothing yet, or it would be the best way to go everywhere
        Player.IsInDanger = IsFighting || (Player.IsCrouched && Foes.Exists(foe => !foe.Body.IsDead && Vector2.Distance(foe.Body.Place, Player.Place) < DangerReach));
        Opening = FindOpening();
        var acts = Player.Acts;
        Player.Step(elapsed, order with { Aim = GetAim(order), IsWatching = Target is not null, Opening = Opening?.Body.Place - Player.Place }, obstacles);
        if (Player.IsStabbing && Player.Acts != acts && Opening is { Body.IsOpen: false } victim)
        {
            // holds him in his place, so that the stab does not miss
            victim.Body.Break();
        }

        foreach (var foe in Foes)
        {
            var mayStrike = !Foes.Exists(other => other != foe && other.Body.IsStriking);
            foe.Body.Step(elapsed, foe.Think(elapsed, Player, mayStrike, random), obstacles);
        }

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

    private Vector2? GetAim(KnightOrder order)
    {
        if (Target is { } target)
        {
            return target.Body.Place - Player.Place;
        }

        // helps a strike that goes almost to a foe
        var way = order.Move.LengthSquared() > 0.01f ? Vector2.Normalize(order.Move) : Knight.ToDirection(Player.Heading);
        return FindFoe(way, 4, 0.55f) is { } foe ? foe.Body.Place - Player.Place : null;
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

            // lets nobody surprise the guardian, whose fight would be too short
            return foe.Body.IsOpen || (!foe.IsGuardian && distance < 1.7f && Vector2.Dot(Vector2.Normalize(way), Knight.ToDirection(foe.Body.Heading)) > 0.7f);
        }
    }

    private Foe? FindFoe(Vector2 view, float reach, float least)
    {
        return Foes.Where(foe => !foe.Body.IsDead && Vector2.Distance(foe.Body.Place, Player.Place) < reach)
            .Select(foe => (Foe: foe, Way: foe.Body.Place - Player.Place))
            .Where(entry => Vector2.Dot(Vector2.Normalize(entry.Way), view) > least)
            // prefers the middle of the view, then the closest one
            .OrderBy(entry => (1 - Vector2.Dot(Vector2.Normalize(entry.Way), view)) + (entry.Way.Length() * 0.03f))
            .Select(entry => entry.Foe).FirstOrDefault();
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

        if (!body.TakeBlow(blow))
        {
            return;
        }

        _hits.Add((striker, blow.Number, body));
        foe?.Wake();
        _freeze = blow.IsHeavy ? 0.09f : 0.045f;
        Happenings.Add((blow.IsHeavy ? Happening.HeavyHit : Happening.Hit, body.Place, body == Player));
        if (body.IsDead)
        {
            Souls += foe?.Souls ?? 0;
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
                foe.Body.Push(push * (foe.IsGuardian ? 0.2f : 0.7f), obstacles);
                if (other == Player)
                {
                    Player.Push(-push * (foe.IsGuardian ? 0.8f : 0.3f), obstacles);
                }
            }
        }
    }

    private void Report(Knight knight)
    {
        if (knight.Blow is { } blow && _swings.GetValueOrDefault(knight) != blow.Number)
        {
            _swings[knight] = blow.Number;
            Happenings.Add((Happening.Swing, knight.Place, knight == Player));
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
