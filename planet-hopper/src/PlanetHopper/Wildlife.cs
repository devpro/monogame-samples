using Microsoft.Xna.Framework;

namespace PlanetHopper;

/// <summary>
/// The rules of the creatures, their spores and the bubbles of the hero.
/// </summary>
public sealed partial class Wildlife
{
    public const float SpinReach = 2.1f;

    private const float SightRange = 8;
    private const float BlowRange = 11;
    private const float WalkSpeed = 1.3f;
    private const float ChaseSpeed = 3.8f;
    private const float SwellTime = 1;
    private const float RestTime = 1.7f;
    private const float SporeSpeed = 5.5f;
    private const float BubbleSpeed = 14;
    private const float FloatHeight = 1.5f;
    private const float AimRange = 13;
    private const float AimAngle = 0.6f;
    private const float Gravity = 25;
    private const float DroneRest = 6;
    private const float DroneBurstReach = 3.5f;

    // give the values for each level of the gadget, where zero is no gadget
    private static readonly float[] s_bubblePause = [0, 0.45f, 0.35f, 0.35f];
    private static readonly float[] s_floatTime = [0, 4.5f, 7, 7];
    private static readonly float[] s_droneTime = [0, 5, 8, 8];

    private readonly Action<AdventureEventKind, Vector3> _report;
    private readonly List<Creature> _creatures;
    private readonly List<Shot> _bubbles = [];
    private readonly List<Shot> _spores = [];
    private readonly Backpack _backpack;
    private float _bubblePause;
    private Vector3? _bite;

    public Wildlife(IEnumerable<Creature> creatures, Action<AdventureEventKind, Vector3> report, Backpack? backpack = null)
    {
        _backpack = backpack ?? new Backpack();
        _creatures = [.. creatures];
        _report = report;
    }

    public IReadOnlyList<Creature> Creatures => _creatures;

    public IReadOnlyList<Shot> Bubbles => _bubbles;

    public IReadOnlyList<Shot> Spores => _spores;

    /// <summary>
    /// Gets or sets a place other than a creature that the bubbles look for, such as the mouth of a boss.
    /// </summary>
    public Vector3? BubbleTarget { get; set; }

    public Drone? Drone { get; private set; }

    /// <summary>
    /// Gets the time before the drone can leave again.
    /// </summary>
    public float DronePause { get; private set; }

    /// <summary>
    /// Moves everything, and gives the place that has hurt the hero, if any.
    /// </summary>
    public Vector3? Update(Hero hero, bool isBubblePressed, IReadOnlyList<BoundingBox> solids, float elapsed, bool isDronePressed = false)
    {
        MoveDrone(hero, isDronePressed, solids, elapsed);
        _bubblePause -= elapsed;
        if (isBubblePressed && _bubblePause <= 0)
        {
            Blow(hero);
        }

        Vector3? hurt = null;
        _bite = null;
        foreach (var creature in _creatures.ToList())
        {
            // may be swept away by a shell in this step
            if (!_creatures.Contains(creature))
            {
                continue;
            }

            creature.Time += elapsed;
            creature.HitPause = MathF.Max(0, creature.HitPause - elapsed);
            Move(creature, hero, solids, elapsed);
            hurt = _creatures.Contains(creature) && Touch(creature, hero) ? creature.Position : hurt;
        }

        MoveBubbles(solids, elapsed);
        return MoveSpores(hero, solids, elapsed) ?? _bite ?? hurt;
    }

    /// <summary>
    /// Takes the bubble that is at a place out of the world, and tells if there was one.
    /// </summary>
    public bool TakeBubble(Vector3 place, float reach)
    {
        return _bubbles.RemoveAll(bubble => Vector3.Distance(bubble.Position, place) < reach) > 0;
    }

    public void AddMinion(Vector3 position, Vector3 velocity)
    {
        var minion = new Creature(CreatureKind.Grumble, position) { IsMinion = true, Velocity = velocity };
        minion.Enter(CreatureState.Thrown);
        _creatures.Add(minion);
    }

    public void RemoveMinions()
    {
        foreach (var minion in _creatures.Where(creature => creature.IsMinion).ToList())
        {
            Defeat(minion);
        }
    }

    /// <summary>
    /// Gives the place of the drone when it is near enough to be looked at, and counts this as a use.
    /// </summary>
    public Vector3? FindLure(Vector3 position, float range)
    {
        if (Drone is not { } drone || Vector2.Distance(Flat(position), Flat(drone.Position)) > range || MathF.Abs(position.Y - drone.Position.Y) > 3)
        {
            return null;
        }

        if (!drone.IsNoticed)
        {
            drone.IsNoticed = true;
            Use(_backpack.Drone, drone.Position);
        }

        return drone.Position;
    }

    /// <summary>
    /// Finds the height of the ground under a point. There is none over the void or inside a wall.
    /// </summary>
    public static float? FindGround(IReadOnlyList<BoundingBox> solids, Vector3 position)
    {
        float? ground = null;
        foreach (var solid in solids)
        {
            if (position.X >= solid.Min.X && position.X <= solid.Max.X && position.Z >= solid.Min.Z && position.Z <= solid.Max.Z
                && solid.Max.Y <= position.Y + 0.1f && !(ground >= solid.Max.Y))
            {
                ground = solid.Max.Y;
            }
        }

        return ground;
    }

    private static bool IsWall(IReadOnlyList<BoundingBox> solids, Vector3 position)
    {
        const float radius = Creature.Radius;
        return solids.Any(solid => position.X + radius > solid.Min.X && position.X - radius < solid.Max.X
            && position.Z + radius > solid.Min.Z && position.Z - radius < solid.Max.Z
            && position.Y + 0.2f < solid.Max.Y && position.Y + Creature.Height > solid.Min.Y);
    }

    private static Vector2 Flat(Vector3 value)
    {
        return new Vector2(value.X, value.Z);
    }

    private static float GetHeading(Vector2 direction)
    {
        return MathF.Atan2(-direction.X, -direction.Y);
    }

    private static bool Sees(Creature creature, Vector3 position, float range)
    {
        return Vector2.Distance(Flat(creature.Position), Flat(position)) < range && MathF.Abs(creature.Position.Y - position.Y) < 3;
    }

    /// <summary>
    /// Finds what a creature looks at: the drone first, then the chest of the hero.
    /// </summary>
    private Vector3? FindTarget(Creature creature, Hero hero, float range)
    {
        if (FindLure(creature.Position, range) is { } lure)
        {
            return lure;
        }

        return Sees(creature, hero.Position, range) ? hero.Position + new Vector3(0, 0.7f, 0) : null;
    }

    private void Use(Gadget gadget, Vector3 position)
    {
        if (gadget.Use())
        {
            _report(AdventureEventKind.LevelUp, position);
        }
    }

    private void MoveDrone(Hero hero, bool isPressed, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        if (Drone is null)
        {
            DronePause = MathF.Max(0, DronePause - elapsed);
            if (isPressed && DronePause <= 0 && _backpack.Drone.Level > 0)
            {
                Drone = new Drone(FindDronePlace(hero, solids), s_droneTime[_backpack.Drone.Level]);
                _report(AdventureEventKind.Drone, Drone.Position);
            }

            return;
        }

        Drone.Life -= elapsed;
        if (Drone.Life > 0)
        {
            return;
        }

        if (_backpack.Drone.Level == Gadget.MaxLevel)
        {
            foreach (var creature in _creatures.Where(creature => creature.State != CreatureState.Bubbled
                && Vector3.Distance(creature.Center, Drone.Position) < DroneBurstReach))
            {
                Trap(creature);
            }
        }

        _report(AdventureEventKind.Pop, Drone.Position);
        (Drone, DronePause) = (null, DroneRest);
    }

    private static Vector3 FindDronePlace(Hero hero, IReadOnlyList<BoundingBox> solids)
    {
        const float reach = 5;
        var ahead = new Vector3(-MathF.Sin(hero.Heading), 0, -MathF.Cos(hero.Heading));
        var start = hero.Position + new Vector3(0, 1.3f, 0);
        var place = start;
        for (var distance = 0.5f; distance <= reach; distance += 0.5f)
        {
            // stops before a wall
            var next = start + (ahead * distance);
            if (solids.Any(solid => solid.Contains(next) != ContainmentType.Disjoint))
            {
                break;
            }

            place = next;
        }

        return place;
    }

    private void Trap(Creature creature)
    {
        creature.Breath = 0;
        creature.Enter(CreatureState.Bubbled);
        _report(AdventureEventKind.Trapped, creature.Center);
    }

    private void Blow(Hero hero)
    {
        _bubblePause = s_bubblePause[_backpack.Bubble.Level];
        var ahead = new Vector3(-MathF.Sin(hero.Heading), 0, -MathF.Cos(hero.Heading));
        var start = hero.Position + new Vector3(0, 0.8f, 0) + (ahead * 0.5f);

        // helps the aim, because the hero looks where it runs and not at a precise point
        var target = _creatures.Where(creature => creature.State != CreatureState.Bubbled)
            .Select(creature => creature.Center)
            .Concat(BubbleTarget is { } mouth ? [mouth] : [])
            .Select(place => place - start)
            .Where(offset => offset.Length() < AimRange
                && MathF.Abs(MathHelper.WrapAngle(GetHeading(Flat(offset)) - hero.Heading)) < AimAngle)
            .OrderBy(offset => offset.LengthSquared()).FirstOrDefault(ahead);
        var direction = Vector3.Normalize(target);
        // blows three bubbles side by side at the last level
        var side = _backpack.Bubble.Level == Gadget.MaxLevel ? 1 : 0;
        for (var i = -side; i <= side; i++)
        {
            var velocity = Vector3.Transform(direction, Matrix.CreateRotationY(i * 0.25f)) * BubbleSpeed;
            _bubbles.Add(new Shot(start, velocity, AimRange / BubbleSpeed));
        }

        _report(AdventureEventKind.Bubble, start);
    }

    private void Move(Creature creature, Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        switch (creature.State)
        {
            case CreatureState.Bubbled:
                var rise = FloatHeight * MathF.Exp(-2 * creature.Time) * 2 * elapsed;
                creature.Position += new Vector3(0, rise, 0);
                if (creature.Time > s_floatTime[_backpack.Bubble.Level])
                {
                    creature.Velocity = Vector3.Zero;
                    creature.Enter(creature.CanFly ? CreatureState.Calm : CreatureState.Thrown);
                    _report(AdventureEventKind.Pop, creature.Center);
                }

                break;
            case CreatureState.Thrown:
                Throw(creature, solids, elapsed);
                break;
            default:
                Act(creature, hero, solids, elapsed);
                break;
        }
    }

    private void Throw(Creature creature, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        creature.Velocity -= new Vector3(0, Gravity * elapsed, 0);
        var aside = creature.Position + (new Vector3(creature.Velocity.X, 0, creature.Velocity.Z) * elapsed);
        if (!IsWall(solids, aside))
        {
            creature.Position = aside;
        }

        var ground = FindGround(solids, creature.Position);
        var height = creature.Position.Y + (creature.Velocity.Y * elapsed);
        var hasLanded = creature.Velocity.Y <= 0 && height <= ground;
        creature.Position = new Vector3(creature.Position.X, hasLanded ? ground!.Value : height, creature.Position.Z);
        if (hasLanded)
        {
            creature.Enter(CreatureState.Calm);
        }
        else if (creature.Position.Y < Course.Bottom)
        {
            Defeat(creature);
        }
    }

    private void Swell(Creature creature, Hero hero, float elapsed)
    {
        var target = FindTarget(creature, hero, BlowRange);
        creature.Enter(target is null ? CreatureState.Calm : CreatureState.Angry);
        if (target is not { } aim)
        {
            creature.Breath = MathF.Max(0, creature.Breath - elapsed);
            return;
        }

        creature.Heading = GetHeading(Flat(aim - creature.Position));
        if (creature.Time < RestTime)
        {
            return;
        }

        creature.Breath += elapsed / SwellTime;
        if (creature.Breath >= 1)
        {
            var start = creature.Position + new Vector3(0, 0.6f, 0);
            var direction = Vector3.Normalize(aim - start);
            _spores.Add(new Shot(start + (direction * 0.6f), direction * SporeSpeed, 3));
            _report(AdventureEventKind.Spore, start);
            (creature.Breath, creature.Time) = (0, 0);
        }
    }

    private void Walk(Creature creature, Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        var target = FindTarget(creature, hero, SightRange);
        var isAngry = target is not null;
        creature.Enter(isAngry ? CreatureState.Angry : CreatureState.Calm);

        // turns around its home when it is calm
        var around = new Vector3(MathF.Cos(creature.Time * 0.7f), 0, MathF.Sin(creature.Time * 0.7f)) * 1.4f;
        var offset = Flat((target ?? (creature.Home + around)) - creature.Position);
        // stays at arm's length, because it would hide the hero
        if (offset.Length() < (isAngry ? 0.85f : 0.1f))
        {
            return;
        }

        var direction = Vector2.Normalize(offset);
        creature.Heading += MathHelper.WrapAngle(GetHeading(direction) - creature.Heading) * (1 - MathF.Exp(-8 * elapsed));
        var step = direction * MathF.Min(offset.Length(), (isAngry ? ChaseSpeed : WalkSpeed) * elapsed);
        Step(new Vector3(step.X, 0, 0));
        Step(new Vector3(0, 0, step.Y));

        void Step(Vector3 move)
        {
            // stops at an edge, which it sees in front of its feet
            var place = creature.Position + move;
            var feet = place + (new Vector3(MathF.Sign(move.X), 0, MathF.Sign(move.Z)) * 0.4f);
            if (!IsWall(solids, place) && FindGround(solids, feet) >= creature.Position.Y - 0.1f)
            {
                creature.Position = place;
            }
        }
    }

    /// <summary>
    /// Makes the hero and a creature meet. Tells if the hero is hurt.
    /// </summary>
    private bool Touch(Creature creature, Hero hero)
    {
        var offset = Flat(creature.Position - hero.Position);
        var distance = offset.Length();
        var isLevel = hero.Position.Y < creature.Position.Y + Creature.Height && hero.Position.Y + Hero.Height > creature.Position.Y;
        var isTouching = distance < Creature.Radius + Hero.HalfWidth && isLevel;
        var isFromAbove = isTouching && hero.Velocity.Y < -2 && hero.Position.Y > creature.Position.Y + 0.4f;
        var isSpun = hero.IsSpinning && distance < SpinReach && MathF.Abs(creature.Position.Y - hero.Position.Y) < 2;

        if (creature.State == CreatureState.Bubbled)
        {
            // waits a little, so that the bubble is seen even when the creature is near
            if ((isTouching || isSpun) && creature.Time > 0.25f)
            {
                _report(AdventureEventKind.Pop, creature.Center);
                Defeat(creature);
                // helps a hero that touches the side of the bubble in the air, because its top is hard to aim at
                if (isTouching && !hero.IsGrounded)
                {
                    hero.Bounce();
                }
            }

            return false;
        }

        if ((isFromAbove || isSpun) && creature.IsArmored)
        {
            return Block(creature, hero, isFromAbove);
        }

        if (isFromAbove)
        {
            hero.Bounce();
        }

        if (isFromAbove || isSpun)
        {
            Hit(creature, distance > 0.01f ? offset / distance : Vector2.UnitX);
            return false;
        }

        return isTouching && creature.HitPause <= 0 && CanHurt(creature);
    }

    private void Hit(Creature creature, Vector2 direction)
    {
        if (creature.HitPause > 0)
        {
            return;
        }

        creature.HitPause = 0.7f;
        _report(AdventureEventKind.Hit, creature.Center);
        if (creature.Kind == CreatureKind.Curler)
        {
            Slide(creature, direction);
            return;
        }

        creature.Health--;
        if (creature.Health <= 0)
        {
            Defeat(creature);
            return;
        }

        creature.Velocity = new Vector3(direction.X * 6, 5, direction.Y * 6);
        creature.Enter(CreatureState.Thrown);
    }

    private void Defeat(Creature creature)
    {
        _creatures.Remove(creature);
        _report(creature.IsMinion ? AdventureEventKind.MinionDefeated : AdventureEventKind.CreatureDefeated, creature.Center);
    }

    private void MoveBubbles(IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        foreach (var bubble in _bubbles)
        {
            bubble.Update(elapsed);
            var creature = _creatures.FirstOrDefault(creature => creature.State != CreatureState.Bubbled
                && Vector3.Distance(creature.Center, bubble.Position) < 1);
            if (creature is not null)
            {
                bubble.Life = 0;
                Trap(creature);
                Use(_backpack.Bubble, creature.Center);
            }
            else if (bubble.Life <= 0 || solids.Any(solid => solid.Contains(bubble.Position) != ContainmentType.Disjoint))
            {
                bubble.Life = 0;
                _report(AdventureEventKind.Pop, bubble.Position);
            }
        }

        _bubbles.RemoveAll(bubble => bubble.Life <= 0);
    }

    private Vector3? MoveSpores(Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        Vector3? hurt = null;
        var chest = hero.Position + new Vector3(0, 0.7f, 0);
        foreach (var spore in _spores)
        {
            spore.Update(elapsed);
            var distance = Vector3.Distance(chest, spore.Position);
            if (hero.IsSpinning && distance < SpinReach)
            {
                spore.Life = 0;
            }
            else if (distance < 0.75f)
            {
                hurt = spore.Position;
                spore.Life = 0;
            }
            else if (solids.Any(solid => solid.Contains(spore.Position) != ContainmentType.Disjoint)
                || (Drone is { } drone && Vector3.Distance(drone.Position, spore.Position) < 0.5f))
            {
                spore.Life = 0;
            }

            if (spore.Life <= 0)
            {
                _report(AdventureEventKind.SporeGone, spore.Position);
            }
        }

        _spores.RemoveAll(spore => spore.Life <= 0);
        return hurt;
    }
}
