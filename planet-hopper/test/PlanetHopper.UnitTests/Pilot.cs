using Microsoft.Xna.Framework;

namespace PlanetHopper.UnitTests;

/// <summary>
/// Follows the way to the ship: runs, jumps at the edges and at the walls, jumps again and glides when the next place is far.
/// </summary>
public sealed class Pilot(Adventure adventure, bool canGlide = true)
{
    private readonly List<Vector3> _way =
    [
        new(0, 0, 0), new(0, 0.6f, -5.5f), new(3, 1.4f, -10), new(0, 2, -14.5f), new(1, 2, -20), new(6, 4, -24), new(6, 6, -28),
        new(8, 6, -29.4f), new(8, 6, -33.5f), new(5, 6.6f, -38), new(1, 7.2f, -42.2f), new(0, 8, -48), new(0, 8, -53.6f),
        new(0, 0, -76), new(0, 1.25f, -89.4f)
    ];

    private readonly BossPilot _fighter = new(adventure);
    private int _next;
    private bool _hasFought;
    private bool _wasPressed;
    private bool _hasUsedSecondJump;

    public int Reached => _next;

    public Orders Play()
    {
        var hero = adventure.Hero;
        if (_next == _way.Count - 1 && !_hasFought)
        {
            if (adventure.Boss.State != BossState.Calm)
            {
                return _fighter.Play();
            }

            // goes around the boss, which stays where it is
            var place = adventure.Boss.Position;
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
