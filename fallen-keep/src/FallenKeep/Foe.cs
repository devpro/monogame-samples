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

    public string Name { get; } = name;

    public Knight Body { get; } = new(home, heading, getTravel, build);

    public Vector2 Home { get; } = home;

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
    /// Tells if this is the knight of the graveyard, who falls once and leaves a drink.
    /// </summary>
    public bool IsBlackKnight => build == Build.BlackKnight;

    public void Wake()
    {
        IsAwake = !Body.IsDead;
    }

    /// <param name="mayStrike">Tells if no other foe strikes now, because two blades at once leave no way out.</param>
    public KnightOrder Think(float elapsed, Knight player, bool mayStrike, Random random)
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
            IsAwake = !player.IsDead && Vector2.Distance(player.Place, Home) < leash && Sees(player, way, distance);
            return IsAwake ? default : GoHome();
        }

        way = distance > 0.01f ? way / distance : Vector2.UnitY;
        if (Body.IsBusy)
        {
            return GoOn(way);
        }

        _pause -= elapsed;
        var order = new KnightOrder(Vector2.Zero, false, false, false) { Aim = way, IsWatching = true };
        var reach = 2 * Body.Size;
        if (_pause <= 0 && mayStrike && (distance < reach || (IsGuardian && distance is > 3.8f and < 6)))
        {
            _pause = 0.7f + (random.NextSingle() * (IsGuardian ? 0.8f : 1.3f));
            if (distance >= reach)
            {
                return order with { IsHeavy = true, IsLunging = true };
            }

            if (random.NextSingle() < 0.35f)
            {
                return order with { IsHeavy = true };
            }

            _chain = random.Next(IsGuardian ? 1 : 0, 3);
            return order with { IsAttacking = true };
        }

        // comes at a jog, then walks the last steps
        return distance > reach * 0.85f ? order with { Move = way * (distance > 4 ? 1 : 0.4f), IsRunning = distance > 13 } : order;
    }

    private bool Sees(Knight player, Vector2 way, float distance)
    {
        // hears what is close behind him: a run from far, a slow walk only when it is too late, and never a crouched knight
        var hearing = player.IsCrouched ? 0 : player.Speed switch { > 6 => 0.6f, > 2.6f => 0.13f, _ => 0.08f };
        return distance < sight * hearing || (distance < sight * (player.IsCrouched ? 0.6f : 1) && Vector2.Dot(way / distance, Knight.ToDirection(Body.Heading)) > 0.1f);
    }

    private KnightOrder GoHome()
    {
        var way = Home - Body.Place;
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
