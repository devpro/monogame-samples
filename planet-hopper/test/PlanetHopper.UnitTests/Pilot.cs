using Microsoft.Xna.Framework;

namespace PlanetHopper.UnitTests;

/// <summary>
/// Follows the way to the ship: runs, jumps at the edges and at the walls, jumps again and glides when the next place is far.
/// It waits for the ferries and the tide, swims, and spins when something comes near.
/// </summary>
public sealed class Pilot(Adventure adventure, bool canGlide = true)
{
    // is as high as two jumps go with some margin
    private const float Rise = 3.5f;

    private readonly List<Stop> _way = [.. Ways.Get(adventure.Level.Kind)];
    private readonly IBossPilot? _fighter = BossPilots.Create(adventure);
    private int _next;
    private bool _hasFought;
    private bool _wasPressed;
    private bool _hasBounced;
    private bool _hasUsedSecondJump;
    private Vector3 _last = adventure.Hero.Position;

    public int Reached => _next;

    public Orders Play()
    {
        var hero = adventure.Hero;
        if (Vector3.Distance(hero.Position, _last) > 3)
        {
            FindWay(hero.Position);
        }

        _last = hero.Position;
        if (adventure.Boss is { IsAwake: true })
        {
            _hasFought = true;
            return _fighter!.Play();
        }

        if (_hasFought && adventure.Boss is { IsCalm: true } boss)
        {
            _hasFought = false;
            GoAround(boss);
        }

        var orders = Follow(hero);
        return orders with { IsSpinPressed = orders.IsSpinPressed || IsInDanger(hero) };
    }

    private Orders Follow(Hero hero)
    {
        var stop = _way[_next];
        var target = GetPlace(stop);
        var offset = Flat(target - hero.Position);
        var isLast = _next == _way.Count - 1;
        var isThere = stop.Kind switch
        {
            StopKind.Bell => adventure.Course.Bells[stop.Index].IsRung,
            StopKind.Pass when hero.IsSwimming => Vector3.Distance(hero.Position, target) < 1.5f,
            StopKind.Pass => offset.Length() < 2 && hero.Position.Y > target.Y - 1,
            StopKind.Geyser => false,
            _ => hero.IsGrounded && offset.Length() < 0.7f && MathF.Abs(hero.Position.Y - target.Y) < 0.3f
        };
        if (isThere && !isLast)
        {
            _next++;
            return new Orders(default, false, !hero.IsGrounded);
        }

        // goes on from a jellyfish or a geyser at once, with a new second jump
        if (hero.Velocity.Y > 12 && !_hasBounced)
        {
            _hasBounced = true;
            _hasUsedSecondJump = false;
            _next += offset.Length() < 2.5f && !isLast ? 1 : 0;
            return new Orders(default, false, true);
        }

        _hasBounced &= hero.Velocity.Y > 0;
        if (hero.IsSwimming)
        {
            return Swim(hero, stop, target);
        }

        if (hero.IsGrounded && stop.Kind == StopKind.Geyser && offset.Length() < 0.6f)
        {
            return new Orders(offset, false, false);
        }

        // stays in the wind until it is high enough
        var wind = adventure.Course.Winds.FirstOrDefault(wind => wind.Area.Contains(hero.Position) != ContainmentType.Disjoint);
        var top = MathF.Min(target.Y + 1.5f, wind?.Area.Max.Y - 0.6f ?? 0);
        if (canGlide && hero.IsGliding && wind is not null && hero.Position.Y < top)
        {
            var center = (wind.Area.Min + wind.Area.Max) / 2;
            return new Orders(Flat(center - hero.Position) * 0.5f, false, true);
        }

        if (hero.IsGrounded && Wait(hero, stop, target) is { } waiting)
        {
            return waiting;
        }

        var direction = offset / MathF.Max(offset.Length(), 0.01f);
        var ahead = hero.Position + (new Vector3(direction.X, 0, direction.Y) * 0.5f);
        var isAtEdge = adventure.FindGround(ahead) is not { } ground || ground < hero.Position.Y - 0.5f;
        var isUnderStep = target.Y > hero.Position.Y + 0.4f && Flat(hero.Velocity).Length() < 2;
        // glides through a place in the air too, although it is just above or below
        var isFar = offset.Length() > 2 || stop.Kind == StopKind.Pass;
        var wantsJump = hero.IsGrounded ? isAtEdge || isUnderStep : hero.Velocity.Y < 0 && !_hasUsedSecondJump && isFar;

        // releases the key for one step, because a second jump needs a new press
        var isPressed = wantsJump && !_wasPressed;
        _wasPressed = isPressed;
        _hasUsedSecondJump = !hero.IsGrounded && (_hasUsedSecondJump || isPressed);
        var isHeld = isPressed || (!hero.IsGrounded && (hero.Velocity.Y > 0 || (canGlide && (isFar || offset.Length() > 0.8f))));
        return new Orders(direction * MathF.Min(1, offset.Length() * 1.5f), isPressed, isHeld);
    }

    private static Vector2 Flat(Vector3 value)
    {
        return new Vector2(value.X, value.Z);
    }

    private Vector3 GetPlace(Stop stop)
    {
        return stop.Kind switch
        {
            StopKind.Ferry => adventure.Course.Ferries[stop.Index].Top,
            StopKind.Raft => adventure.Course.Rafts[stop.Index].Top,
            _ => stop.Place
        };
    }

    private static Orders Swim(Hero hero, Stop stop, Vector3 target)
    {
        var offset = Flat(target - hero.Position);
        var isNear = stop.Kind == StopKind.Bell && Vector3.Distance(hero.Position + new Vector3(0, 0.7f, 0), target) < Bell.Reach - 0.3f;
        return new Orders(offset.Length() > 1 ? Vector2.Normalize(offset) : offset, false, target.Y > hero.Position.Y + 0.1f, isNear);
    }

    /// <summary>
    /// Stays at the last place until the ferry, the tide or the moon is right.
    /// </summary>
    private Orders? Wait(Hero hero, Stop stop, Vector3 target)
    {
        if (_next == 0)
        {
            return null;
        }

        var course = adventure.Course;
        var here = _way[_next - 1];
        var place = GetPlace(here);
        if (Vector3.Distance(place, hero.Position) > 2)
        {
            return null;
        }

        var gap = Flat(target - hero.Position).Length();
        var isRiding = here.Kind is StopKind.Ferry or StopKind.Raft;
        var isReady = stop.Kind != StopKind.Ferry || (gap < (isRiding ? 6.5f : 5.4f) && target.Y - hero.Position.Y < 1.5f);
        isReady &= !isRiding || (gap < 8.2f && target.Y - hero.Position.Y < Rise);
        if (course.Tide > 0 && target.Y < -1 && stop.Kind == StopKind.Ground && hero.Position.Y > -1)
        {
            // needs all the stones of a row out of the water
            isReady &= Enumerable.Range(0, 14).All(i => course.GetSea(adventure.Time + (i * 0.5f)) < target.Y - 0.1f);
        }

        if (!isReady)
        {
            return new Orders(Flat(place - hero.Position) * 1.5f, false, false);
        }

        // jumps on the spot when the wrong moon shines, because the next jump changes it again
        var stone = course.MoonStones.FirstOrDefault(stone => Vector3.Distance(stone.Top, target) < 0.1f);
        if (stone is not null && stone.IsAmber == course.IsAmberMoon && course.MoonStones.All(other => Vector3.Distance(other.Top, hero.Position) > 2))
        {
            return new Orders(Flat(place - hero.Position), true, false);
        }

        return null;
    }

    private bool IsInDanger(Hero hero)
    {
        var chest = hero.Position + new Vector3(0, 0.7f, 0);
        return adventure.Wildlife.Creatures.Any(creature => creature.State != CreatureState.Calm && Vector3.Distance(creature.Center, chest) < 2.4f)
            || adventure.Course.Snowballs.Any(ball => Vector3.Distance(ball.Position, chest) < 3);
    }

    /// <summary>
    /// Goes on from the place where the hero came back after a fall.
    /// </summary>
    private void FindWay(Vector3 position)
    {
        var known = Enumerable.Range(0, _next + 1).Where(i => _way[i].Kind is StopKind.Ground or StopKind.Geyser or StopKind.Pass);
        _next = known.DefaultIfEmpty(0).MinBy(i => Vector3.Distance(_way[i].Place, position));
        (_wasPressed, _hasBounced, _hasUsedSecondJump) = (false, false, false);
    }

    /// <summary>
    /// Goes to the ship after the fight, beside a boss that is in the way.
    /// </summary>
    private void GoAround(Boss boss)
    {
        _next = _way.Count - 1;
        if (boss is Grandmoss)
        {
            var place = boss.Position;
            var x = place.X + (place.X > 0 ? -5 : 5);
            _way.Insert(_next, new Stop(new Vector3(x, 0, place.Z)));
            _way.Insert(_next, new Stop(new Vector3(x, 0, -78.5f)));
            return;
        }

        _next--;
    }
}
