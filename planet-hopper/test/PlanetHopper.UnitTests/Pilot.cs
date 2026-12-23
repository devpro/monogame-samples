using Microsoft.Xna.Framework;

namespace PlanetHopper.UnitTests;

/// <summary>
/// Follows the way to the ship: runs, jumps at the edges and at the walls, jumps again and glides when the next place is far.
/// </summary>
public sealed class Pilot(Adventure adventure, bool canGlide = true)
{
    private static readonly Vector3[] s_rust =
    [
        new(0, 0, 0), new(0, 0.6f, -5.5f), new(3, 1.4f, -10), new(0, 2, -14.5f), new(1, 2, -20), new(6, 4, -24), new(6, 6, -28),
        new(8, 6, -29.4f), new(8, 6, -33.5f), new(5, 6.6f, -38), new(1, 7.2f, -42.2f), new(0, 8, -48), new(0, 8, -53.6f),
        new(0, 0, -76), new(0, 1.25f, -89.4f)
    ];

    private static readonly Vector3[] s_gale =
    [
        new(0, 0, 0), new(0, 8, -13), new(0, 8, -18.8f), new(0, 8, -51.5f), new(3, 8, -53), new(3, 8, -57.2f), new(0, 18, -71.5f),
        new(0, 18, -77), new(0, 6, -103), new(0, 7.25f, -107.4f)
    ];

    private static readonly Vector3[] s_snow =
    [
        new(0, 0, 0), new(0, 1.8f, -7), new(-5, 3.6f, -13), new(0, 5.4f, -19), new(0, 7, -28), new(0, 9, -32), new(0, 7, -38), new(0, 7, -46),
        new(4, 8.5f, -53), new(0, 10, -58.5f), new(0, 11.5f, -68), new(0, 13.5f, -72.5f), new(0, 13.3f, -80), new(0, 15, -87), new(0, 16.5f, -97.4f),
        new(0, 17.75f, -100.4f)
    ];

    private static readonly Vector3[] s_sea =
    [
        new(0, 0, 0), new(0, -1.4f, -9), new(0, -1.4f, -17), new(0, 1, -28), new(-2, 1, -32), new(0, -1.4f, -41), new(4, -1.4f, -48), new(0, -1.4f, -55),
        new(0, 3, -64), new(0, 3, -68.5f), new(0, 8, -86), new(-3.5f, 8, -87), new(-3.5f, 8, -89.6f), new(0, 0, -117.4f), new(0, 1.25f, -119.4f)
    ];

    private static readonly Vector3[] s_moon =
    [
        new(0, 0, 0), new(0, 2.4f, -13), new(6, 5.6f, -27), new(-2, 9, -41), new(0, 12, -56), new(-2, 14, -60.8f), new(0, 13, -76),
        new(-6, 16, -90), new(2, 19, -104), new(0, 20, -120), new(0, 20, -125), new(0, 14, -143), new(0, 15.25f, -146.4f)
    ];

    private readonly List<Vector3> _way = [.. GetWay(adventure.Planet.Kind)];

    private readonly BossPilot _fighter = new(adventure);
    private int _next;
    private bool _hasFought;
    private bool _wasPressed;
    private bool _hasBounced;
    private bool _hasUsedSecondJump;

    public int Reached => _next;

    private static Vector3[] GetWay(PlanetKind planet)
    {
        return planet switch
        {
            PlanetKind.Gale => s_gale,
            PlanetKind.Moon => s_moon,
            PlanetKind.Snow => s_snow,
            PlanetKind.Sea => s_sea,
            _ => s_rust
        };
    }

    public Orders Play()
    {
        var hero = adventure.Hero;
        if (_next == _way.Count - 1 && !_hasFought && adventure.Boss is { } boss)
        {
            if (boss.State != BossState.Calm)
            {
                return _fighter.Play();
            }

            // goes around the boss, which stays where it is
            var place = boss.Position;
            _way.Insert(_next, new Vector3(place.X + (place.X > 0 ? -5 : 5), 0, place.Z));
            _way.Insert(_next, new Vector3(place.X + (place.X > 0 ? -5 : 5), 0, -78.5f));
            _hasFought = true;
        }

        var target = _way[Math.Min(_next, _way.Count - 1)];
        var offset = new Vector2(target.X - hero.Position.X, target.Z - hero.Position.Z);
        if (hero.IsGrounded && offset.Length() < 0.7f && MathF.Abs(hero.Position.Y - target.Y) < 0.3f && _next < _way.Count - 1)
        {
            _next++;
            return default;
        }

        // stays in the wind until it is high enough
        var wind = adventure.Course.Winds.FirstOrDefault(wind => wind.Area.Contains(hero.Position) != ContainmentType.Disjoint);
        var top = MathF.Min(target.Y + 1.5f, wind?.Area.Max.Y - 0.6f ?? 0);
        if (canGlide && hero.IsGliding && wind is not null && hero.Position.Y < top)
        {
            var center = (wind.Area.Min + wind.Area.Max) / 2;
            return new Orders(new Vector2(center.X - hero.Position.X, center.Z - hero.Position.Z) * 0.5f, false, true);
        }

        // goes on from a jellyfish at once, with a new second jump
        if (hero.Velocity.Y > 12 && !_hasBounced)
        {
            _hasBounced = true;
            _hasUsedSecondJump = false;
            _next += offset.Length() < 2.5f && _next < _way.Count - 1 ? 1 : 0;
            return new Orders(default, false, true);
        }

        _hasBounced &= hero.Velocity.Y > 0;
        var direction = offset / MathF.Max(offset.Length(), 0.01f);
        var ahead = hero.Position + (new Vector3(direction.X, 0, direction.Y) * 0.5f);
        var isAtEdge = adventure.FindGround(ahead) is not { } ground || ground < hero.Position.Y - 0.5f;
        var isUnderStep = target.Y > hero.Position.Y + 0.4f && new Vector2(hero.Velocity.X, hero.Velocity.Z).Length() < 2;
        var wantsJump = hero.IsGrounded ? isAtEdge || isUnderStep : hero.Velocity.Y < 0 && !_hasUsedSecondJump && offset.Length() > 2;

        // releases the key for one step, because a second jump needs a new press
        var isPressed = wantsJump && !_wasPressed;
        _wasPressed = isPressed;
        _hasUsedSecondJump = !hero.IsGrounded && (_hasUsedSecondJump || isPressed);
        var isHeld = isPressed || (!hero.IsGrounded && (hero.Velocity.Y > 0 || (canGlide && offset.Length() > 0.8f)));
        return new Orders(direction * MathF.Min(1, offset.Length() * 1.5f), isPressed, isHeld);
    }
}
