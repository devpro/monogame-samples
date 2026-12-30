using Microsoft.Xna.Framework;

namespace PlanetHopper;

/// <summary>
/// The moves of each kind of creature.
/// </summary>
public sealed partial class Wildlife
{
    private const float RollSpeed = 9.5f;
    private const float RollTime = 1.2f;
    private const float SwoopSpeed = 9;
    private const float SwoopTime = 0.9f;
    private const float HoverHeight = 2.8f;
    private const float SlideSpeed = 11;
    private const float SlideTime = 1.6f;
    private const float SpikeTime = 2.6f;

    private void Act(Creature creature, Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        switch (creature.Kind)
        {
            case CreatureKind.Puffcap:
                Swell(creature, hero, elapsed);
                break;
            case CreatureKind.Tumbler:
                Roll(creature, hero, solids, elapsed);
                break;
            case CreatureKind.Flutter:
                Swoop(creature, hero, elapsed);
                break;
            case CreatureKind.Shade:
                Haunt(creature, hero, elapsed);
                break;
            case CreatureKind.Curler:
                Crawl(creature, solids, elapsed);
                break;
            case CreatureKind.Clam:
                Snap(creature, hero, elapsed);
                break;
            case CreatureKind.Puffling:
                Puff(creature, hero, solids, elapsed);
                break;
            default:
                Walk(creature, hero, solids, elapsed);
                break;
        }
    }

    /// <summary>
    /// Tells if the touch of a creature is dangerous at this moment.
    /// </summary>
    private static bool CanHurt(Creature creature)
    {
        return creature.Kind switch
        {
            CreatureKind.Tumbler or CreatureKind.Flutter or CreatureKind.Puffling => creature.Rush > 0,
            // is dangerous only when it comes, and hides its eyes otherwise
            CreatureKind.Shade => creature.State == CreatureState.Angry,
            // tells of its snap by itself
            CreatureKind.Clam => false,
            _ => true
        };
    }

    /// <summary>
    /// Answers a hit on a closed shell or on spikes. Tells if the hero is hurt.
    /// </summary>
    private bool Block(Creature creature, Hero hero, bool isFromAbove)
    {
        if (creature.HitPause <= 0)
        {
            creature.HitPause = 0.7f;
            _report(AdventureEventKind.Blocked, creature.Center);
        }

        if (creature.Kind == CreatureKind.Puffling)
        {
            // pushes the fish away, whose spikes hurt only a hero that lands on it
            var away = creature.Center - (hero.Position + new Vector3(0, 0.7f, 0));
            creature.Velocity = away / MathF.Max(away.Length(), 0.1f) * 7;
            return isFromAbove && !hero.IsSpinning;
        }

        if (isFromAbove)
        {
            hero.Bounce();
        }

        return false;
    }

    /// <summary>
    /// Moves a creature on the ground, and tells if no wall and no edge has stopped it.
    /// </summary>
    private static bool Advance(Creature creature, Vector3 move, IReadOnlyList<BoundingBox> solids)
    {
        var place = creature.Position + move;
        var feet = place + (Vector3.Normalize(move) * 0.4f);
        if (IsWall(solids, place) || !(FindGround(solids, feet) >= creature.Position.Y - 0.1f))
        {
            return false;
        }

        creature.Position = place;
        return true;
    }

    private void Roll(Creature creature, Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        if (creature.Rush > 0)
        {
            creature.Rush -= elapsed;
            if (!Advance(creature, creature.Aim * RollSpeed * elapsed, solids) || creature.Rush <= 0)
            {
                // is dizzy for a moment, which is the time to hit it
                (creature.Rush, creature.Time) = (0, 0);
            }

            return;
        }

        var target = FindTarget(creature, hero, BlowRange);
        creature.Enter(target is null ? CreatureState.Calm : CreatureState.Angry);
        if (target is not { } aim)
        {
            creature.Breath = MathF.Max(0, creature.Breath - elapsed);
            return;
        }

        if (creature.Time < RestTime)
        {
            return;
        }

        // curls up first, which tells the player where it goes
        creature.Heading = GetHeading(Flat(aim - creature.Position));
        creature.Breath += elapsed / 0.9f;
        if (creature.Breath >= 1)
        {
            var way = Flat(aim - creature.Position);
            way = way.LengthSquared() > 0.01f ? Vector2.Normalize(way) : Vector2.UnitY;
            (creature.Breath, creature.Rush, creature.Aim) = (0, RollTime, new Vector3(way.X, 0, way.Y));
            _report(AdventureEventKind.Roll, creature.Center);
        }
    }

    private void Swoop(Creature creature, Hero hero, float elapsed)
    {
        if (creature.Rush > 0)
        {
            creature.Rush -= elapsed;
            creature.Position += creature.Aim * elapsed;
            creature.Time = creature.Rush > 0 ? creature.Time : 0;
            return;
        }

        var target = Vector3.Distance(creature.Home, hero.Position) < 16 ? FindFlyingTarget(creature, hero, 12) : null;
        creature.Enter(target is null ? CreatureState.Calm : CreatureState.Angry);

        // keeps its distance while it takes its breath, and is low enough to be hit from a jump
        var around = new Vector3(MathF.Cos(creature.Time * 1.3f), 0, MathF.Sin(creature.Time * 1.3f));
        var place = target is { } prey
            ? new Vector3(prey.X, prey.Y + 1.6f, prey.Z) + (Keep(creature.Position - prey) * 4.5f) + (around * 0.6f)
            : creature.Home + new Vector3(0, HoverHeight, 0) + (around * 1.6f);
        Hover(creature, place, target is null ? 2 : 4.5f, elapsed);
        if (target is not { } aim)
        {
            creature.Heading = GetHeading(Flat(place - creature.Position));
            creature.Breath = 0;
            return;
        }

        creature.Heading = GetHeading(Flat(aim - creature.Position));
        creature.Breath = MathF.Min(1, creature.Breath + (elapsed / 1.8f));
        if (creature.Breath >= 1 && Vector3.Distance(aim, creature.Position) < 7)
        {
            var way = Vector3.Normalize(aim - creature.Center);
            (creature.Breath, creature.Rush, creature.Aim) = (0, SwoopTime, way * SwoopSpeed);
            _report(AdventureEventKind.Dive, creature.Center);
        }

        static Vector3 Keep(Vector3 offset)
        {
            offset.Y = 0;
            return offset.LengthSquared() > 0.01f ? Vector3.Normalize(offset) : Vector3.UnitX;
        }
    }

    /// <summary>
    /// Finds what a creature in the air or in the water looks at.
    /// </summary>
    private Vector3? FindFlyingTarget(Creature creature, Hero hero, float range)
    {
        return FindLure(creature.Position, range)
            ?? (Vector3.Distance(creature.Position, hero.Position) < range ? hero.Position + new Vector3(0, 0.7f, 0) : null);
    }

    private static void Hover(Creature creature, Vector3 place, float speed, float elapsed)
    {
        var offset = place - creature.Position;
        var distance = offset.Length();
        if (distance > 0.05f)
        {
            creature.Position += offset / distance * MathF.Min(distance * 3, speed) * elapsed;
        }
    }

    private void Haunt(Creature creature, Hero hero, float elapsed)
    {
        const float speed = 3.4f;
        var lure = FindLure(creature.Position, SightRange);
        var target = lure ?? (Vector3.Distance(creature.Home, hero.Position) < 15 ? hero.Position : null);
        var offset = Flat(creature.Position - hero.Position);
        // is seen in front of the hero, whose eyes cover a little more than a half circle
        var isSeen = lure is null && MathF.Abs(MathHelper.WrapAngle(GetHeading(offset) - hero.Heading)) < 1.7f;
        creature.Enter(target is not null && !isSeen ? CreatureState.Angry : CreatureState.Calm);
        // fades when it is shy
        creature.Breath = MathHelper.Lerp(creature.Breath, creature.State == CreatureState.Angry ? 1 : 0, 1 - MathF.Exp(-6 * elapsed));
        if (target is not { } aim)
        {
            Hover(creature, creature.Home, 2, elapsed);
        }
        else if (!isSeen)
        {
            creature.Heading = GetHeading(Flat(aim - creature.Position));
            Hover(creature, aim, speed, elapsed);
        }
    }

    private void Crawl(Creature creature, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        if (creature.Rush > 0)
        {
            creature.Rush -= elapsed;
            creature.Position += creature.Aim * SlideSpeed * elapsed;
            foreach (var other in _creatures.Where(other => other != creature && Vector3.Distance(other.Center, creature.Center) < 1.3f).ToList())
            {
                Defeat(other);
            }

            // breaks at a wall, at the end of the slide or behind the edge
            if (creature.Rush <= 0 || IsWall(solids, creature.Position) || !(FindGround(solids, creature.Position) >= creature.Position.Y - 0.1f))
            {
                Defeat(creature);
            }

            return;
        }

        creature.Enter(CreatureState.Calm);
        var around = creature.Home + (new Vector3(MathF.Cos(creature.Time * 0.4f), 0, MathF.Sin(creature.Time * 0.4f)) * 1.6f);
        var offset = Flat(around - creature.Position);
        if (offset.Length() > 0.1f)
        {
            var way = Vector2.Normalize(offset) * elapsed;
            creature.Heading += MathHelper.WrapAngle(GetHeading(way) - creature.Heading) * (1 - MathF.Exp(-4 * elapsed));
            Advance(creature, new Vector3(way.X, 0, way.Y), solids);
        }
    }

    private void Slide(Creature creature, Vector2 direction)
    {
        // hits once more in the air, but a shell that slides cannot be stopped
        if (creature.Rush <= 0)
        {
            (creature.Rush, creature.Aim) = (SlideTime, new Vector3(direction.X, 0, direction.Y));
            creature.Enter(CreatureState.Angry);
        }
    }

    private void Snap(Creature creature, Hero hero, float elapsed)
    {
        const float openTime = 0.9f;
        const float waitTime = 1.5f;
        const float restTime = 1.3f;
        var isNear = Sees(creature, hero.Position, SightRange);
        creature.Enter(isNear ? CreatureState.Angry : CreatureState.Calm);
        if (!isNear)
        {
            creature.Breath = MathF.Max(0, creature.Breath - elapsed);
            return;
        }

        creature.Heading += MathHelper.WrapAngle(GetHeading(Flat(hero.Position - creature.Position)) - creature.Heading) * (1 - MathF.Exp(-3 * elapsed));
        var time = creature.Time - restTime;
        if (time < 0)
        {
            creature.Breath = 0;
        }
        else if (time < openTime + waitTime)
        {
            creature.Breath = MathF.Min(1, time / openTime);
        }
        else
        {
            (creature.Breath, creature.Time) = (0, 0);
            _report(AdventureEventKind.Blocked, creature.Center);
            _bite = Vector3.Distance(creature.Position, hero.Position) < 1.7f ? creature.Position : _bite;
        }
    }

    private void Puff(Creature creature, Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        creature.Rush = MathF.Max(0, creature.Rush - elapsed);
        creature.Velocity *= MathF.Exp(-3 * elapsed);
        var target = Vector3.Distance(creature.Home, hero.Position) < 14 ? FindFlyingTarget(creature, hero, 10) : null;
        creature.Enter(target is null ? CreatureState.Calm : CreatureState.Angry);
        if (creature.Rush > 0)
        {
            creature.Time = 0;
        }

        // is round and soft for a while between two times with spikes
        creature.Breath = MathHelper.Lerp(creature.Breath, creature.Rush > 0 ? 1 : 0, 1 - MathF.Exp(-5 * elapsed));
        if (target is not null && creature.Rush <= 0 && creature.Time > 2.2f)
        {
            creature.Rush = SpikeTime;
            _report(AdventureEventKind.Roll, creature.Center);
        }

        var around = new Vector3(MathF.Cos(creature.Time * 0.6f) * 2.4f, MathF.Sin(creature.Time * 0.9f) * 0.6f, MathF.Sin(creature.Time * 0.6f) * 2.4f);
        var place = creature.Home + around;
        if (target is { } aim)
        {
            // stops at the side of the hero, because a fish inside the hero would hide it
            place = aim - new Vector3(0, Creature.Height / 2, 0);
            var gap = Flat(creature.Position - place);
            var aside = gap.LengthSquared() > 0.01f ? Vector2.Normalize(gap) : Vector2.UnitX;
            place += new Vector3(aside.X, 0, aside.Y) * 0.75f;
        }

        var before = creature.Position;
        Hover(creature, place, target is null ? 1.4f : creature.Rush > 0 ? 2.8f : 1.2f, elapsed);
        creature.Position += creature.Velocity * elapsed;
        if (IsWall(solids, creature.Position) || FindGround(solids, creature.Position) is null)
        {
            creature.Position = before;
        }

        var way = Flat(place - creature.Position);
        if (way.Length() > 0.3f)
        {
            creature.Heading += MathHelper.WrapAngle(GetHeading(way) - creature.Heading) * (1 - MathF.Exp(-5 * elapsed));
        }
    }
}
