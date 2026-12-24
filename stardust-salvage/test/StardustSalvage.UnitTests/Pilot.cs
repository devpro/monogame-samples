using Microsoft.Xna.Framework;

namespace StardustSalvage.UnitTests;

/// <summary>
/// One place on the way of the pilot. A mover is the platform to wait for, and to ride up to its other end.
/// </summary>
public sealed record Stop(float X, float Y, float Z, int Mover = -1)
{
    /// <summary>
    /// Stands for the wind, which lifts the pilot up to the height of the stop.
    /// </summary>
    public const int Wind = -2;
}

/// <summary>
/// Plays a chapter to its end, with the same orders as a player.
/// </summary>
public sealed class Pilot(Mission mission, float elapsed)
{
    private const float LampReach = 2.2f;

    private readonly Queue<Stop> _way = [];
    private Goal? _goal;
    private bool _isRiding;
    private float _strafe = 1;
    private float _sinceTurn;
    private float _sinceJump;

    /// <summary>
    /// Gets what to do with each event of the mission.
    /// </summary>
    public Action<MissionEvent>? OnEvent { get; init; }

    public int Falls { get; private set; }

    public int Defeats { get; private set; }

    /// <summary>
    /// Plays until the end of the chapter, and tells if it is reached in time.
    /// </summary>
    public bool Play(float limit)
    {
        while (!mission.IsOver && mission.Time < limit)
        {
            if (_goal != mission.Goal)
            {
                _goal = mission.Goal;
                Plan();
            }

            mission.Update(Decide(), elapsed);
            foreach (var happening in mission.Events)
            {
                OnEvent?.Invoke(happening);
            }

            foreach (var kind in mission.Events.Select(happening => happening.Kind).Where(kind => kind is EventKind.HeroFell or EventKind.HeroDown))
            {
                (Falls, Defeats) = kind == EventKind.HeroFell ? (Falls + 1, Defeats) : (Falls, Defeats + 1);
                Plan();
            }

            mission.ClearEvents();
        }

        return mission.IsOver;
    }

    /// <summary>
    /// Follows a way to the treasure of the world, and tells if it is taken in time.
    /// </summary>
    public bool TakeTreasure(float limit, params Stop[] way)
    {
        foreach (var stop in way)
        {
            _way.Enqueue(stop);
        }

        var treasure = mission.Zone.Treasure;
        _way.Enqueue(new Stop(treasure.X, treasure.Y, treasure.Z));
        while (!mission.HasTreasure && mission.Time < limit && _way.Count > 0)
        {
            var isNearLamp = mission.Lamps.Exists(lamp => lamp.IsAlive && Vector3.Distance(lamp.Position, mission.Hero.Position) < LampReach);
            _sinceJump += elapsed;
            mission.Update(Travel() with { IsStrikePressed = isNearLamp }, elapsed);
            Falls += mission.Events.Count(happening => happening.Kind == EventKind.HeroFell);
            mission.ClearEvents();
        }

        return mission.HasTreasure;
    }

    /// <summary>
    /// Talks to the friend of the world and does the quest, and tells if it is done in time.
    /// </summary>
    public bool DoQuest(float limit, params Stop[] way)
    {
        mission.Hero.Place(mission.Errand.Quest.Place, 0);
        mission.Errand.Talk();
        mission.Talk = null;
        foreach (var stop in way)
        {
            _way.Enqueue(stop);
        }

        var before = mission.Time;
        while (mission.Errand.IsActive && mission.Time < before + limit)
        {
            mission.Update(Decide(), elapsed);
            Falls += mission.Events.Count(happening => happening.Kind == EventKind.HeroFell);
            mission.ClearEvents();
        }

        return mission.Errand.IsDone;
    }

    /// <summary>
    /// Fights the boss with only a few tricks: runs around it, jumps over the waves and dashes.
    /// </summary>
    private Orders Fight(Boss boss)
    {
        var hero = mission.Hero;
        _sinceTurn += elapsed;
        var arena = mission.Zone.Arena;
        var goal = boss is SandShark shark ? FindShelter(shark) : hero.Position;
        var target = boss is Saucer { HasShield: true } saucer
            ? saucer.Parts.Where(part => part.IsAlive).MinBy(part => Vector3.DistanceSquared(part.Position, hero.Position))!
            : boss;
        var way = Flat(target.Position - hero.Position);
        var distance = way.Length();
        var side = new Vector2(-way.Y, way.X) / MathF.Max(distance, 0.1f) * _strafe;
        var isHiding = boss is SandShark { IsOpen: false };
        var lamp = (boss as NightOwl)?.Parts.Where(part => part.IsAlive).MinBy(part => Vector3.DistanceSquared(part.Position, hero.Position));
        if (lamp is not null && !boss.IsOpen)
        {
            // runs from lamp to lamp, and strikes each one
            var toLamp = Flat(lamp.Position - hero.Position);
            return new Orders(Limit(toLamp), false, true, IsShotNear(), toLamp.Length() < LampReach, false, false, lamp.Center - hero.Center);
        }

        var isBallNear = mission.Shots.Any(shot => shot is { Kind: ShotKind.Snowball, IsFoe: true } && Vector3.Distance(shot.Place, hero.Center) < 5);
        var move = isHiding ? Flat(goal - hero.Position) : side + (Vector2.Normalize(way) * (distance > 15 ? 1 : distance < 10 ? -1 : 0));
        if (isHiding && move.Length() < 0.7f)
        {
            move = Vector2.Zero;
        }

        if (boss is Saucer { State: Saucer.Mode.Beam })
        {
            var away = Flat(hero.Position - boss.Position);
            move = away.Length() < 8 ? away : move;
        }

        // turns back before the edge of the arena
        var next = hero.Position + (new Vector3(move.X, 0, move.Y) * 2.5f);
        if (boss is not SandShark && Flat(next - arena).Length() > mission.Zone.ArenaRadius - 5)
        {
            move = Flat(arena - hero.Position) + (side * 8);
            if (_sinceTurn > 2)
            {
                (_strafe, _sinceTurn) = (-_strafe, 0);
            }
        }

        var isWaveNear = mission.Waves.Any(wave => MathF.Abs(Flat(hero.Position - wave.Center).Length() - wave.Radius - 1.8f) < 1.6f);
        return new Orders(Limit(move), isWaveNear && hero.IsGrounded, true, IsShotNear() && !isBallNear, isBallNear, mission.Aimed is not null, false, target.Center - hero.Center);
    }

    private bool IsShotNear()
    {
        return mission.Shots.Any(shot => shot.IsFoe && Vector3.Distance(shot.Place, mission.Hero.Center) < 3.5f);
    }

    private Vector3 FindShelter(SandShark shark)
    {
        var pillar = shark.Pillars.Where(pillar => pillar.IsUp).MinBy(pillar => Vector3.DistanceSquared(pillar.Place, mission.Hero.Position));
        if (pillar is null)
        {
            return mission.Zone.Arena;
        }

        return pillar.Place + (Vector3.Normalize((pillar.Place - shark.Position) with { Y = 0 }) * 3.6f);
    }

    private static Vector2 Flat(Vector3 way)
    {
        return new Vector2(way.X, way.Z);
    }

    private static Vector2 Limit(Vector2 move)
    {
        return move.LengthSquared() > 1 ? Vector2.Normalize(move) : move;
    }

    private void Plan()
    {
        _way.Clear();
        _isRiding = false;
        foreach (var stop in Ways.Get(mission.Chapter, mission.Profile.Step, mission.TakenCells))
        {
            _way.Enqueue(stop);
        }
    }

    private Orders Decide()
    {
        var hero = mission.Hero;
        LeaveSpring();
        // presses again soon, because a player who sees the edge again jumps again
        _sinceJump += elapsed;
        if (hero.Rail is { } rail)
        {
            while (_way.Count > 1 && _way.Peek().Mover == -1 && Vector3.Distance(new Vector3(_way.Peek().X, _way.Peek().Y, _way.Peek().Z), rail.GetPoint(rail.Length)) > 14)
            {
                _way.Dequeue();
            }

            return new Orders(Vector2.Zero, IsFiring: mission.Aimed is not null, Look: mission.Aimed is { } seen ? seen.Center - hero.Center : hero.Facing);
        }

        if (mission.Boss is { IsAlive: true } boss)
        {
            return Fight(boss);
        }

        var foe = mission.Foes.Where(foe => foe.IsAlive && (foe.IsAwake || foe.Kind == FoeKind.Target) && Vector3.Distance(foe.Position, hero.Position) < 24
            && mission.Zone.IsClear(hero.Center, foe.Center)).MinBy(foe => Vector3.DistanceSquared(foe.Position, hero.Position));
        if (foe is not null && !_isRiding && hero.IsGrounded && mission.Profile.Current is not null)
        {
            var way = Flat(foe.Position - hero.Position);
            // shoots at an enemy on a rock, because the hammer cannot reach it
            var isNear = Vector3.Distance(foe.Center, hero.Center) < 3;
            var isShotNear = mission.Shots.Any(shot => shot.IsFoe && Vector3.Distance(shot.Place, hero.Center) < 3);
            _sinceTurn += elapsed;
            if (_sinceTurn > 1.2f)
            {
                (_strafe, _sinceTurn) = (-_strafe, 0);
            }

            var side = Vector2.Normalize(new Vector2(-way.Y, way.X)) * _strafe * 0.7f;
            var place = hero.Position + (new Vector3(side.X, 0, side.Y) * 3);
            var isSafe = mission.Zone.GetFloor(place) > hero.Position.Y - 1;
            return new Orders(isSafe ? side : Vector2.Zero, IsDashPressed: isShotNear && isSafe && mission.Zone.GetFloor(place + new Vector3(side.X, 0, side.Y) * 3) > hero.Position.Y - 1,
                IsStrikePressed: isNear, IsFiring: true, Look: foe.Center - hero.Center);
        }

        return Travel();
    }

    private void LeaveSpring()
    {
        // counts a flower as reached when it throws the hero, who never stands on it
        if (mission.Hero.HasSprung && _way.Count > 1 && Flat(new Vector3(_way.Peek().X, 0, _way.Peek().Z) - mission.Hero.Position).Length() < 2.5f)
        {
            _way.Dequeue();
        }
    }

    private Orders Travel()
    {
        var hero = mission.Hero;
        LeaveSpring();
        while (_way.Count > 0 && _way.Peek().Mover == -1 && IsAt(_way.Peek()))
        {
            _way.Dequeue();
        }

        if (_way.Count > 0 && _way.Peek() is { Mover: -1 } next && hero.IsGrounded && next.Y > hero.Position.Y + 5 && Flat(new Vector3(next.X, 0, next.Z) - hero.Position).Length() < 7)
        {
            // walks the way again after a fall from a climb, because no jump reaches its end from the ground
            Plan();
        }

        if (_way.Count == 0)
        {
            // goes straight to the marker, which is an enemy that sleeps or a crate
            var crate = mission.Goal.Kind == GoalKind.Smash ? mission.Crates.Where(crate => crate.IsAlive).MinBy(crate => Vector3.DistanceSquared(crate.Position, hero.Position)) : null;
            var place = crate?.Position ?? mission.Marker;
            var isTarget = crate is not null || mission.Goal.Kind == GoalKind.Light;
            return Go(place, isTarget && Vector3.Distance(place, hero.Position) < 2.4f, isTarget ? 1.2f : 0.2f);
        }

        var stop = _way.Peek();
        if (stop.Mover == Stop.Wind)
        {
            if (hero.Position.Y > stop.Y)
            {
                _way.Dequeue();
            }

            // jumps again as soon as the first jump ends, because only a glide is lifted
            var toWind = Flat(new Vector3(stop.X, 0, stop.Z) - hero.Position);
            var isEdge = hero.IsGrounded && mission.Zone.GetFloor(hero.Position + (new Vector3(toWind.X, 0, toWind.Y) / MathF.Max(0.1f, toWind.Length()))) < hero.Position.Y - 1.5f;
            var isSecond = !hero.IsGrounded && !hero.IsGliding && hero.Velocity.Y < 1 && _sinceJump > 0.25f;
            _sinceJump = isEdge || isSecond ? 0 : _sinceJump;
            return new Orders(Limit(toWind), isEdge || isSecond, true);
        }

        if (stop.Mover == -1)
        {
            return Go(new Vector3(stop.X, stop.Y, stop.Z), false);
        }

        var mover = mission.Zone.Movers[stop.Mover];
        var now = mover.GetPlace(mission.Time);
        if (_isRiding)
        {
            if (Vector3.Distance(now, mover.To) < 0.3f)
            {
                _isRiding = false;
                _way.Dequeue();
            }

            return Go(now, false, 0.6f);
        }

        var isReady = Vector3.Distance(now, mover.From) < 1.2f;
        _isRiding = Vector2.Distance(Flat(now), Flat(hero.Position)) < 2 && hero.IsGrounded && MathF.Abs(now.Y - hero.Position.Y) < 0.3f;
        return isReady || !hero.IsGrounded ? Go(now, false) : new Orders(Vector2.Zero);
    }

    private bool IsAt(Stop stop)
    {
        var way = new Vector3(stop.X, stop.Y, stop.Z) - mission.Hero.Position;
        return Flat(way).Length() < 1.5f && MathF.Abs(way.Y) < (mission.Zone.Ground is null ? 1.6f : 3) && mission.Hero.IsGrounded;
    }

    private Orders Go(Vector3 place, bool isStriking, float near = 0.2f)
    {
        var hero = mission.Hero;
        var way = place - hero.Position;
        var flat = Flat(way);
        if (flat.Length() < near)
        {
            return new Orders(Vector2.Zero, IsStrikePressed: isStriking);
        }

        var direction = Vector2.Normalize(flat);
        var ahead = hero.Position + (new Vector3(direction.X, 0, direction.Y) * 0.9f);
        var floor = mission.Zone.GetFloor(ahead + new Vector3(0, 0.1f, 0));
        var isGap = (floor < hero.Position.Y - 1.5f || floor < mission.Zone.WaterLevel - 0.7f) && way.Y > floor - hero.Position.Y + 0.5f;
        var isWall = mission.Zone.IsInside(ahead + new Vector3(0, 0.6f, 0)) || mission.Zone.IsInside(ahead + new Vector3(0, 1.3f, 0));
        var isRailStart = mission.Zone.Rails.Any(rail => Vector3.Distance(rail.GetPoint(0), hero.Position) < 1.5f) && mission.Profile.HasBoots;
        var isJumping = hero.IsGrounded ? (isGap || isWall || isRailStart) && _sinceJump > 0.1f : hero.Velocity.Y < 0.5f && _sinceJump > 0.3f && (way.Y > -0.6f) && (flat.Length() > 1.5f || way.Y > 0.3f);
        if (isJumping)
        {
            _sinceJump = 0;
        }

        // slows down over the goal, because a jump that is too long misses a small platform
        var move = !hero.IsGrounded && flat.Length() < 1 ? direction * flat.Length() : direction;
        return new Orders(move, isJumping, true, IsStrikePressed: isStriking);
    }
}

/// <summary>
/// The ways that the pilot knows, for each goal. The cells are taken one after the other.
/// </summary>
public static class Ways
{
    public static IEnumerable<Stop> Get(int chapter, int step, IReadOnlySet<int> cells)
    {
        return (chapter, step) switch
        {
            (0, 1) => [new(10, 0, 6)],
            (0, 3) => [new(0, 0, -14)],
            (1, 1) => [
                .. cells.Contains(0) ? Array.Empty<Stop>() : [new(-34, 0, 6), new(-47, 1.5f, 6), new(-54, 3, 6)],
                .. cells.Contains(1) ? Array.Empty<Stop>() : [new(-30, 0, 5), new(14, 0, 20), new(38, 0, 34), new(54, 0, 32), new(54, 1.2f, 14), new(54, 0, 32), new(38, 0, 30), new(14, 0, 16)],
                new(4, 0, -20), new(8, 2, -30), new(15, 4, -36), new(9, 6.2f, -43), new(0, 8.3f, -47), new(6, 10.2f, -56)],
            (1, 2) => [new(-8, 0, -62), new(0, 0, -80), new(0, 0, -104)],
            (1, 3) => [new(0, 0, -112)],
            (2, 0) => [new(0, 0, -8), new(0, 1, -31)],
            (2, 1) => [new(0, 1, -44.5f), new(0, 5, -61, 0), new(0, 5, -74)],
            (2, 2) => [new(6.6f, 5, -72), new(7, 5, -77), new(8, 6, -88), new(0, 12, -214)],
            (2, 4) => [new(3.8f, 12, -231), new(0, 12, -237), new(0, 12, -252), new(0, 13.6f, -258), new(7, 16, -266), new(0, 18.4f, -273), new(-7, 20.8f, -280), new(-3, 23, -288), new(0, 23, -290)],
            (2, 5) => [new(0, 23, -290)],
            (2, 6) => [new(0, 23, -303), new(0, 23, -308), new(0, 12, -406)],
            (3, 0) => [new(0, 0, -10), new(5, 0, -15, 0), new(-5, 0.5f, -22, 1), new(0, 1, -30), new(0, 1, -36)],
            (3, 1) => [new(0, 1, -52), new(0, 1, -73), new(0, 9, -78, 2), new(0, 9, -88)],
            (3, 3) => [new(4.5f, 9, -102), new(0, 9, -108), new(0, 9, -113.6f), new(0, 21, -238)],
            (3, 5) => [new(0, 21, -254), new(0, 21, -276)],
            (4, 0) => [new(0, 1.7f, -19), new(0, 0.9f, -23.5f), new(2, 1.1f, -30), new(0, 1.8f, -40)],
            (4, 1) => [
                .. cells.Contains(0) ? Array.Empty<Stop>() : [
                    new(-12, 1.8f, -50), new(-22, 1, -50), new(-28, 1, -47), new(-34, 1, -44), new(-42, 1.8f, -40), new(-50, 1.8f, -38),
                    new(-42, 1.8f, -40), new(-34, 1, -44), new(-28, 1, -47), new(-22, 1, -50), new(-12, 1.8f, -50)],
                .. cells.Contains(1) ? Array.Empty<Stop>() : [
                    new(12, 1.8f, -52), new(22, 1, -54), new(28, 1, -56), new(34, 1, -58), new(41, 1.8f, -60), new(49, 1.8f, -61),
                    new(41, 1.8f, -60), new(34, 1, -58), new(28, 1, -56), new(22, 1, -54), new(12, 1.8f, -52)],
                new(-4, 1.8f, -54), new(-3, 1.8f, -60), new(6, 9, -62)],
            (4, 2) => [new(0, 1.8f, -64), new(0, 2, -76), new(0, 2, -100), new(0, 1.8f, -110)],
            (5, 0) => [
                .. cells.Contains(0) ? Array.Empty<Stop>() : [
                    new(-14, 5, -11), new(-19.8f, 4, -15.3f), new(-25.3f, 5, -19.5f), new(-30.8f, 4.2f, -23.8f), new(-38, 5, -30), new(-46, 5, -36),
                    new(-38, 5, -30), new(-30.8f, 4.2f, -23.8f), new(-25.3f, 5, -19.5f), new(-19.8f, 4, -15.3f), new(-13, 5, -10), new(0, 5, -4)],
                .. cells.Contains(1) ? Array.Empty<Stop>() : [
                    new(6, 5, -9), new(14, 5, -11), new(19.8f, 4, -15.3f), new(25.3f, 5, -19.5f), new(30.8f, 4.2f, -23.8f), new(38, 5, -30), new(46, 5, -38),
                    new(38, 5, -30), new(30.8f, 4.2f, -23.8f), new(25.3f, 5, -19.5f), new(19.8f, 4, -15.3f), new(14, 5, -11), new(6, 5, -10)],
                new(0, 5, -16), new(0, 4, -25), new(0, 5.2f, -32), new(0, 6.2f, -39), new(0, 5.2f, -46), new(0, 4, -52.5f), new(0, 5, -62), new(0, 5, -73)],
            (5, 2) => [new(0, -2, -104), new(0, -2, -124)],
            (6, 1) => [new(3, 0, -45), new(3, 0, -76), new(0, 0, -90)],
            (6, 2) => [new(0, 0, -92), new(0, 0, -96), new(0, 10, -164)],
            (6, 4) => [new(0, 10, -206), new(0, 10, -228)],
            (7, 0) => [new(0, 0, -9), new(0, 1, -30)],
            (7, 1) => [new(0, 1, -44), new(0, 15.5f, -53, Stop.Wind), new(0, 14, -66)],
            (7, 2) => [new(0, 14, -77), new(0, 19.5f, -89, Stop.Wind), new(0, 21.5f, -107, Stop.Wind), new(0, 16, -122)],
            (7, 4) => [new(0, 16, -139), new(0, 16, -151), new(0, 16, -156), new(0, 20, -243)],
            (9, 0) => [new(0, 0, -24), new(0, 0, -41)],
            (9, 1) => [
                .. cells.Contains(0) ? Array.Empty<Stop>() : [new(-5, 0, -56), new(-12, 4.8f, -62), new(-3, 0, -56)],
                .. cells.Contains(1) ? Array.Empty<Stop>() : [new(5, 0, -56), new(13, 4.8f, -58), new(5, 0, -62)],
                new(21, 0, -62), new(36, 4, -62)],
            (9, 2) => [new(0, 0, -78), new(0, 0.1f, -84), new(0, 0.1f, -108)],
            (10, 1) => [new(0, 0.3f, -26.5f), new(0, 13, -32, 0), new(0, 13, -40)],
            (10, 3) => [new(0, 13, -74), new(0, 13, -79), new(0, 4, -218)],
            (11, 0) => [new(0, 2, -18), new(0, 0.7f, -43, 0), new(0, 2, -54)],
            (11, 2) => [new(0, 2.2f, -86), new(0, 15.5f, -96, Stop.Wind), new(0, 14, -106)],
            (11, 4) => [new(0, 14, -119), new(0, 14, -125.5f), new(0, 2, -160)],
            (8, 1) => [new(0, 0, -20), new(0, 0.1f, -31), new(0, 0, -44)],
            (8, 2) => [new(0, 0, -50)],
            (8, 3) => [new(0, 0, -90), new(0, 0.1f, -107), new(0, 0, -126)],
            _ => []
        };
    }
}
