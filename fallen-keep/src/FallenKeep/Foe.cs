using Microsoft.Xna.Framework;

namespace FallenKeep;

/// <summary>
/// A knight that the game leads: he guards a place, comes when he sees the player, and waits between his strikes.
/// </summary>
public sealed class Foe(string name, Build build, Vector2 home, float heading, float sight, float leash, Func<string, float, float> getTravel)
{
    private float _pause = 0.5f;
    private int _chain;
    private int _answered;
    private float _retreat;
    private float _watch = 3;
    private bool _isOnBeat;

    public string Name { get; } = name;

    public Knight Body { get; } = new(home, heading, getTravel, build);

    public Vector2 Home { get; } = home;

    /// <summary>
    /// Gets the way that he walks from his post and back while nothing happens.
    /// </summary>
    public Vector2 Beat { get; init; }

    /// <summary>
    /// Tells if he has seen the player, and follows him.
    /// </summary>
    public bool IsAwake { get; private set; }

    /// <summary>
    /// Gets what the player wins when he falls.
    /// </summary>
    public int Souls => build.Souls;

    public bool IsGuardian => build == Build.Guardian;

    /// <summary>
    /// Tells if this is the keeper of the crypt, who falls once.
    /// </summary>
    public bool IsKeeper => build == Build.Keeper;

    public bool IsSquire => build == Build.Squire;

    public bool IsBeast => build.Beast != Beast.None;

    /// <summary>
    /// Tells if this is the mother of the spiders, who falls once.
    /// </summary>
    public bool IsBroodmother => build == Build.Broodmother;

    // strikes and leaves again, so that the others of his group have their turn
    private bool IsSwift => IsSquire || IsAnimal;

    // leaves out the werewolf and the Queen, who fight as a boss does
    private bool IsAnimal => IsBeast && !IsWerewolf && !IsQueen;

    public bool IsHollow => build == Build.Hollow;

    /// <summary>
    /// Tells if this is a man from the north, whose shield stops the quick strikes.
    /// </summary>
    public bool IsNorthman => build == Build.Northman;

    /// <summary>
    /// Tells if this is the beast of the watchtower, who falls once.
    /// </summary>
    public bool IsWerewolf => build == Build.Werewolf;

    /// <summary>
    /// Tells if he has a fight of his own, in which nobody surprises him.
    /// </summary>
    public bool IsBoss => IsGuardian || IsKeeper || IsWerewolf || IsQueen;

    /// <summary>
    /// Tells if this is the Veiled Queen, who falls once.
    /// </summary>
    public bool IsQueen => build == Build.Queen;

    /// <summary>
    /// Tells if he guards the throne, and waits for the call of the Queen.
    /// </summary>
    public bool IsSentinel => build == Build.Sentinel;

    /// <summary>
    /// Tells if this is the knight of the graveyard, who falls once and leaves a drink.
    /// </summary>
    public bool IsBlackKnight => build == Build.BlackKnight;

    public void Wake()
    {
        IsAwake = !Body.IsDead;
    }

    /// <param name="mayStrike">Tells if no other foe strikes now, because two blades at once leave no way out.</param>
    public KnightOrder Think(float elapsed, Knight player, bool mayStrike, Obstacles obstacles, Random random)
    {
        var way = player.Place - Body.Place;
        var distance = way.Length();
        if (Body.IsDead)
        {
            IsAwake = false;
            return default;
        }

        if (IsAwake && (player.IsDead || Vector2.Distance(Body.Place, Home) > leash))
        {
            IsAwake = false;
            Body.Restore();
        }

        if (!IsAwake)
        {
            IsAwake = !player.IsDead && Vector2.Distance(player.Place, Home) < leash && Sees(player, way, distance, obstacles);
            return IsAwake ? default : KeepWatch(elapsed);
        }

        way = distance > 0.01f ? way / distance : Vector2.UnitY;
        if (Body.IsBusy)
        {
            return GoOn(way);
        }

        _pause -= elapsed;
        _retreat -= elapsed;
        // goes around the player on his own side, so that a group comes from several places
        var aside = new Vector2(-way.Y, way.X) * (Home.X + Home.Y - MathF.Floor(Home.X + Home.Y) < 0.5f ? 1 : -1);
        var room = IsAnimal ? 4.4f : 3.4f;
        if (IsSwift && (_retreat > 0 || (!mayStrike && distance < room)))
        {
            return new KnightOrder(Vector2.Normalize(aside - (way * (distance < room ? 0.9f : 0))) * (_retreat > 0 ? 1 : 0.45f), false, false, false);
        }

        var order = new KnightOrder(Vector2.Zero, false, false, false) { Aim = way, IsWatching = true };
        // bites from close, because an animal has no blade
        var reach = (IsAnimal ? 1.75f : 2) * Body.Size;
        var leap = IsQueen ? 8 : 6;
        if (_pause <= 0 && mayStrike && (distance < reach || (IsBoss && distance > 3.8f && distance < leap) || (IsAnimal && distance > 2.9f && distance < 4.4f * Body.Size)))
        {
            _pause = 0.7f + (random.NextSingle() * (IsBoss ? 0.8f : 1.3f));
            _retreat = 1.1f;
            if (distance >= reach)
            {
                return order with { IsHeavy = true, IsLunging = true };
            }

            if (!IsSwift && random.NextSingle() < 0.35f)
            {
                return order with { IsHeavy = true };
            }

            _chain = random.Next(IsBoss ? 1 : 0, IsAnimal ? 1 : IsSquire ? 2 : 3);
            return order with { IsAttacking = true };
        }

        // comes at a jog, then walks the last steps
        return distance > reach * 0.85f ? order with { Move = way * (distance > 4 ? 1 : 0.4f), IsRunning = distance > 13 } : order;
    }

    private bool Sees(Knight player, Vector2 way, float distance, Obstacles obstacles)
    {
        // hears what is close behind him: a run from far, a slow walk only when it is too late, and never a crouched knight
        var hearing = player.IsCrouched ? 0 : player.Speed switch { > 6 => 0.6f, > 2.6f => 0.13f, _ => 0.08f };
        var isAhead = distance < sight * (player.IsCrouched ? 0.6f : 1) && Vector2.Dot(way / distance, Knight.ToDirection(Body.Heading)) > 0.1f;
        // asks for the walls last, because it costs the most
        return (distance < sight * hearing || isAhead) && !obstacles.IsHidden(Body.Place, player.Place);
    }

    private KnightOrder KeepWatch(float elapsed)
    {
        var way = Home + (_isOnBeat ? Beat : Vector2.Zero) - Body.Place;
        if (Beat != Vector2.Zero && way.Length() <= 0.8f)
        {
            _watch -= elapsed;
            if (_watch <= 0)
            {
                (_watch, _isOnBeat) = (4, !_isOnBeat);
            }
        }

        return way.Length() > 0.8f
            ? new KnightOrder(Vector2.Normalize(way) * (way.Length() > 6 ? 1 : 0.4f), false, false, false)
            : new KnightOrder(Vector2.Zero, false, false, false) { Aim = Knight.ToDirection(heading), IsWatching = true };
    }

    private KnightOrder GoOn(Vector2 way)
    {
        var order = new KnightOrder(Vector2.Zero, false, false, false) { Aim = way };
        if (!Body.IsStriking || _chain <= 0 || Body.ActShare < 0.6f || _answered == Body.Acts)
        {
            return order;
        }

        (_chain, _answered) = (_chain - 1, Body.Acts);
        return order with { IsAttacking = true };
    }
}
