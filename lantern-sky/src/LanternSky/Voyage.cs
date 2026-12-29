using Microsoft.Xna.Framework;

namespace LanternSky;

public enum VoyageEvent
{
    Fired,
    FoeFired,
    FoeHit,
    FoeGone,
    Hurt,
    Fainted,
    Mote,
    Lit,
    KnotGone,
    BossGone,
    Rolled,
    Dodged,
    ErrandStep,
    ErrandLost,
    ErrandDone,
    RegionDone
}

/// <summary>
/// A tower with a light on its top.
/// </summary>
public sealed class Lantern(LanternPlan plan, float ground)
{
    public const float Height = 74;

    public LanternPlan Plan => plan;

    public Vector3 Foot { get; } = new(plan.Place.X, ground, plan.Place.Y);

    public Vector3 Flame => Foot + new Vector3(0, Height, 0);

    public bool IsLit { get; internal set; }

    /// <summary>
    /// Gets how strong the light is, from 0 to 1. It grows slowly, because a flash is hard on the eyes.
    /// </summary>
    public float Warmth { get; internal set; }
}

public sealed record Shot(Vector3 Position, Vector3 Velocity, float Life);

/// <summary>
/// The rules of a flight through one region.
/// </summary>
public sealed class Voyage
{
    public const int MaxShield = 6;

    /// <summary>How near the ship must pass to give its light to a lantern.</summary>
    public const float LightReach = 70;

    private const float FireInterval = 0.13f;
    private const float ShotSpeed = 430;
    private const float FoeShotSpeed = 105;
    private const float SightRange = 430;
    private const float LeashRange = 900;
    private const float AimRange = 460;
    private const float MoteReach = 15;
    private const float FaintTime = 2.4f;
    private const float TowerRadius = 13;
    private const float ThiefRound = 520;

    // finds a target in this cone, so that a pilot on a keyboard hits too
    private static readonly float s_aimCone = MathF.Cos(0.24f);

    private readonly Random _random;
    private readonly List<VoyageEvent> _events = [];
    private readonly List<Lantern> _lanterns;
    private readonly List<Errand> _errands = [];
    private readonly List<Foe> _foes = [];
    private readonly List<Vector3> _gone = [];
    private readonly List<Vector3> _motes = [];
    private List<Shot> _shots = [];
    private List<Shot> _foeShots = [];
    private float _fireWait;
    private float _calmTime;
    private float _safeTime;
    private float _faintTime;
    private float _spawnWait = 6;
    private float _raidWait = 3;
    private float _time;
    private readonly Vector3 _start;
    private Vector3 _haven;
    private float _havenYaw;

    public Voyage(Region region, Random random)
    {
        (Region, _random) = (region, random);
        Land = new Land(region);
        _lanterns = [.. region.Lanterns.Select(plan => new Lantern(plan, Land.GetFloor(plan.Place)))];
        _start = FindLow(new Vector3(0, 0, 420), Vector3.Right, 420);
        PlaceFoes();
        PlaceMotes();
        PlaceErrands();
        // looks along the motes, which lead to the first lantern
        _haven = Raise(_start, 45);
        var way = _motes[2] - _haven;
        _havenYaw = MathF.Atan2(-way.X, -way.Z);
        Flight = new Flight(_haven, _havenYaw);
        Next = FindNext();
    }

    public Region Region { get; }

    public Land Land { get; }

    public Flight Flight { get; private set; }

    public IReadOnlyList<Lantern> Lanterns => _lanterns;

    public IReadOnlyList<Foe> Foes => _foes;

    /// <summary>Gets the great one of the region, until it is defeated.</summary>
    public Boss? Boss { get; private set; }

    /// <summary>Gets what the next shot flies to, if something is ahead.</summary>
    public Vector3? Target { get; private set; }

    /// <summary>Gets if a foe has seen the ship.</summary>
    public bool IsInFight => _faintTime <= 0 && (_foes.Exists(foe => foe.IsAwake) || IsBossNear);

    public bool IsBossNear => Boss is { } boss && Vector3.Distance(Flight.Position, _lanterns[boss.Lantern].Flame) < 750;

    public IReadOnlyList<Shot> Shots => _shots;

    public IReadOnlyList<Shot> FoeShots => _foeShots;

    public IReadOnlyList<Vector3> Motes => _motes;

    public int MoteCount { get; private set; }

    public int MotesFound => MoteCount - _motes.Count;

    public int Shield { get; private set; } = MaxShield;

    /// <summary>Gets what the ship tells after the last lantern, if there is one.</summary>
    public string? LastLine { get; private set; }

    public bool IsDone => _lanterns.TrueForAll(lantern => lantern.IsLit);

    /// <summary>
    /// Gets how dark the picture is while the ship faints and comes back, from 0 to 1.
    /// </summary>
    public float Dark => _faintTime <= 0 ? 0 : MathF.Min(1, MathF.Min(_faintTime, FaintTime - _faintTime) / (FaintTime * 0.4f));

    /// <summary>
    /// Gets how strong the shield shows after a hit, from 0 to 1.
    /// </summary>
    public float ShieldLight => MathHelper.Clamp(_safeTime, 0, 1);

    /// <summary>
    /// Gets the lantern that comes next. It stays the same until another one is much nearer, or an errand would lose its way.
    /// </summary>
    public Lantern? Next { get; private set; }

    /// <summary>
    /// Gets what the next lantern still needs, if it needs something.
    /// </summary>
    public Errand? Errand => Next is { } next ? FindErrand(next) : null;

    public IReadOnlyList<Errand> Errands => _errands;

    /// <summary>
    /// Counts what still keeps a lantern dark.
    /// </summary>
    public int CountGuards(Lantern lantern)
    {
        var index = _lanterns.IndexOf(lantern);
        return _foes.Count(foe => foe.Lantern == index && !foe.IsHelper) + (Boss?.Lantern == index ? Boss.Knots.Count : 0);
    }

    /// <summary>
    /// Gets the places where something of the Hush ended since the last call.
    /// </summary>
    public IReadOnlyList<Vector3> TakeGone()
    {
        var gone = _gone.ToList();
        _gone.Clear();
        return gone;
    }

    public IReadOnlyList<VoyageEvent> TakeEvents()
    {
        var events = _events.ToList();
        _events.Clear();
        return events;
    }

    public void Step(Controls controls, float elapsed)
    {
        _time += elapsed;
        foreach (var lantern in _lanterns.Where(lantern => lantern.IsLit))
        {
            lantern.Warmth = MathF.Min(1, lantern.Warmth + (elapsed / 3));
        }

        if (_faintTime > 0)
        {
            Faint(elapsed);
            return;
        }

        Next = FindNext();
        _safeTime = MathF.Max(0, _safeTime - elapsed);
        if (Flight.Step(controls, Land, elapsed))
        {
            Hurt();
        }

        if (controls.IsRolling && Flight.StartRoll(controls.Turn))
        {
            _events.Add(VoyageEvent.Rolled);
        }

        KeepOffTowers();
        Mend(elapsed);
        Fire(controls, elapsed);
        MoveFoes(elapsed);
        MoveBoss(elapsed);
        MoveShots(elapsed);
        CollectMotes(elapsed);
        StepErrand(elapsed);
        LightLanterns();
        Next = FindNext();
    }

    private Lantern? FindNext()
    {
        var nearest = _lanterns.Where(lantern => !lantern.IsLit).MinBy(lantern => Vector3.Distance(lantern.Flame, Flight.Position));
        if (nearest is null || Next is not { IsLit: false } next || FindErrand(next)?.IsRunning != true && IsMuchNearer(nearest, next))
        {
            return nearest;
        }

        return next;
    }

    private bool IsMuchNearer(Lantern one, Lantern other)
    {
        return Vector3.Distance(one.Flame, Flight.Position) < Vector3.Distance(other.Flame, Flight.Position) * 0.6f;
    }

    private Errand? FindErrand(Lantern lantern)
    {
        var index = _lanterns.IndexOf(lantern);
        return _errands.Find(errand => errand.Lantern == index && !errand.IsDone);
    }

    private void StepErrand(float elapsed)
    {
        if (Errand is not { } errand)
        {
            return;
        }

        var count = _events.Count;
        errand.Step(Flight.Position, Land, elapsed, _events);
        if (errand.Kind == ErrandKind.Race && _events.Skip(count).Contains(VoyageEvent.ErrandStep))
        {
            Flight.Refill(0.25f);
        }

        if (errand.Kind != ErrandKind.Hold)
        {
            return;
        }

        if (errand.IsDone)
        {
            // breaks what is left of the raid, because the light is too strong for it now
            _gone.AddRange(_foes.Where(foe => foe.IsHelper).Select(foe => foe.Position));
            _foes.RemoveAll(foe => foe.IsHelper);
            _foeShots.Clear();
            return;
        }

        _raidWait -= errand.Share > 0 ? elapsed : 0;
        if (_raidWait <= 0 && _foes.Count(foe => foe.IsHelper) < 4)
        {
            _raidWait = 4;
            AddFoe(FoeKind.Copy, errand.Lantern, _random.NextSingle() * MathHelper.TwoPi, true);
        }
    }

    private void PlaceErrands()
    {
        for (var i = 0; i < _lanterns.Count; i++)
        {
            var kind = _lanterns[i].Plan.Errand;
            if (kind != ErrandKind.None)
            {
                _errands.Add(new Errand(kind, i, _lanterns[i].Flame, [.. FindSpots(kind, _lanterns[i])]));
            }
        }
    }

    private IEnumerable<Vector3> FindSpots(ErrandKind kind, Lantern lantern)
    {
        // begins on the side of the middle, where there is always room
        var start = MathF.Atan2(-lantern.Foot.Z, -lantern.Foot.X);
        var side = _random.Next(2) == 0 ? 1 : -1;
        return kind switch
        {
            // winds around the lantern, and comes nearer to it
            ErrandKind.Race => Enumerable.Range(0, 10).Select(i => Get(start + (side * i * 0.45f), 620 - (30 * i), 110, 34)),
            ErrandKind.Carry => [Enumerable.Range(0, 16).Select(i => Get(start + (side * i * MathHelper.Pi / 8), 760, 60, 22)).MinBy(GetTop)],
            ErrandKind.Escort => Enumerable.Range(0, 5).Select(i => Get(start + (side * i * 0.4f), 720 - (120 * i), 110, 40)),
            ErrandKind.Gather => Enumerable.Range(0, 8).Select(i => Get(start + (i * 2.4f), 180 + (55 * i), 60, 32)),
            ErrandKind.Wake => Enumerable.Range(0, 6).Select(i => Get(start + (i * 2.4f), 210 + (65 * i), 60, 9)),
            _ => []
        };

        // finds an open way, because a pillar right in front of the lantern would cost the flame
        float GetTop(Vector3 spot)
        {
            return Enumerable.Range(0, 48).Max(i => Land.GetFloor(Vector2.Lerp(new Vector2(spot.X, spot.Z), new Vector2(lantern.Foot.X, lantern.Foot.Z), i / 47f)));
        }

        Vector3 Get(float angle, float radius, float reach, float height)
        {
            var way = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
            var place = FindLow(lantern.Foot + (way * radius), way, reach);
            var flat = new Vector2(place.X, place.Z);
            // stands over the ground around it too, except for what grows on it
            var around = kind == ErrandKind.Wake ? 0 : 34;
            var floor = Enumerable.Range(0, 8).Max(i => Land.GetFloor(flat + (new Vector2(MathF.Cos(i * MathHelper.PiOver4), MathF.Sin(i * MathHelper.PiOver4)) * around)));
            return new Vector3(place.X, floor + height, place.Z);
        }
    }

    private void PlaceFoes()
    {
        for (var i = 0; i < _lanterns.Count; i++)
        {
            var plan = _lanterns[i].Plan;
            var kinds = Enumerable.Repeat(FoeKind.Copy, plan.Copies).Concat(Enumerable.Repeat(FoeKind.Warden, plan.Wardens))
                .Concat(Enumerable.Repeat(FoeKind.Thief, plan.Thieves)).ToList();
            for (var j = 0; j < kinds.Count; j++)
            {
                AddFoe(kinds[j], i, MathHelper.TwoPi * j / kinds.Count, false);
            }

            if (plan.Boss != BossKind.None)
            {
                Boss = new Boss(plan.Boss, i, _lanterns[i].Flame, Land);
            }
        }
    }

    private void AddFoe(FoeKind kind, int lantern, float phase, bool isHelper)
    {
        var foe = new Foe(kind) { Position = Vector3.Zero, Lantern = lantern, Phase = phase, IsHelper = isHelper, Wait = 1.5f + (_random.NextSingle() * 2) };
        foe.Position = GetRoundPlace(foe);
        _foes.Add(foe);
    }

    private void PlaceMotes()
    {
        var from = _start;
        foreach (var lantern in _lanterns)
        {
            var to = lantern.Foot;
            var side = Vector3.Normalize(Vector3.Cross(to - from, Vector3.Up)) * (_random.Next(2) == 0 ? 170 : -170);
            for (var i = 0; i < 18; i++)
            {
                // bends the way, and leaves room at both ends
                var part = 0.12f + (0.76f * i / 17);
                var place = Vector3.Lerp(from, to, part) + (side * MathF.Sin(part * MathHelper.Pi));
                _motes.Add(Raise(FindLow(place, side / 170, 200), 20 + (7 * MathF.Sin(i * 0.9f))));
            }

            from = to;
        }

        MoteCount = _motes.Count;
    }

    /// <summary>
    /// Finds the lowest ground beside a place, so that the way goes through the valleys and not over the tops.
    /// </summary>
    private Vector3 FindLow(Vector3 place, Vector3 side, float reach)
    {
        return Enumerable.Range(-10, 21).Select(i => place + (side * (i * reach / 10)))
            .MinBy(spot => Land.GetFloor(new Vector2(spot.X, spot.Z)) + (Vector3.Distance(spot, place) * 0.12f));
    }

    private Vector3 Raise(Vector3 place, float height)
    {
        return new Vector3(place.X, Land.GetFloor(new Vector2(place.X, place.Z)) + height, place.Z);
    }

    private void Faint(float elapsed)
    {
        var before = _faintTime;
        _faintTime -= elapsed;
        // brings the ship back in the middle, when the picture is dark
        if (before > FaintTime / 2 && _faintTime <= FaintTime / 2)
        {
            Flight = new Flight(_haven, _havenYaw);
            (Shield, _safeTime) = (MaxShield, 3);
            _foeShots.Clear();
            _shots.Clear();
            Errand?.Restart();
            foreach (var foe in _foes)
            {
                (foe.IsAwake, foe.Position) = (false, GetRoundPlace(foe));
            }
        }
    }

    private void Hurt()
    {
        // lets a roll through everything, because it is the way out of a fight
        if (_safeTime > 0 || Flight.IsRolling)
        {
            return;
        }

        (_calmTime, _safeTime) = (0, 1.1f);
        Shield--;
        Errand?.Shake();
        _events.Add(Shield > 0 ? VoyageEvent.Hurt : VoyageEvent.Fainted);
        if (Shield <= 0)
        {
            _faintTime = FaintTime;
        }
    }

    private void Mend(float elapsed)
    {
        _calmTime += elapsed;
        if (_calmTime > 7 && Shield < MaxShield)
        {
            (Shield, _calmTime) = (Shield + 1, 5);
        }
    }

    private void KeepOffTowers()
    {
        foreach (var lantern in _lanterns)
        {
            var away = Flight.Position - lantern.Foot;
            var flat = new Vector2(away.X, away.Z);
            if (away.Y < Lantern.Height + 14 && flat.Length() is < TowerRadius and > 0.01f)
            {
                flat = Vector2.Normalize(flat) * TowerRadius;
                Flight.Push(lantern.Foot + new Vector3(flat.X, away.Y, flat.Y));
            }
        }
    }

    private void Fire(Controls controls, float elapsed)
    {
        Target = controls.Sight is null ? FindTarget(Flight.Position, Flight.Forward)?.Place : null;
        var goal = controls.Sight is { } sight ? FindGoal(sight) : (Vector3?)null;
        _fireWait -= elapsed;
        if (!controls.IsFiring || _fireWait > 0)
        {
            _fireWait = MathF.Max(_fireWait, -elapsed);
            return;
        }

        _fireWait += FireInterval;
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var place = Vector3.Transform(new Vector3(side * 2.2f, -0.2f, -3), Flight.World);
            var spot = goal ?? FindTarget(place, Flight.Forward)?.Spot;
            var way = spot is { } end ? Vector3.Normalize(end - place) : Flight.Forward;
            _shots.Add(new Shot(place, way * ShotSpeed, AimRange / ShotSpeed));
        }

        _events.Add(VoyageEvent.Fired);
    }

    /// <summary>
    /// Finds the point under the sight. It is as far as the foe near it, because the light leaves the wings and not the eye.
    /// </summary>
    private Vector3 FindGoal(Sight sight)
    {
        var depth = FindTarget(sight.Eye, sight.Way) is { Spot: var spot } ? Vector3.Dot(spot - sight.Eye, sight.Way) : AimRange;
        // stays ahead of the ship, or the light of both wings would cross at once
        return sight.Eye + (sight.Way * MathF.Max(depth, 60));
    }

    /// <summary>
    /// Finds what is ahead, and where it will be when the light arrives.
    /// </summary>
    private (Vector3 Place, Vector3 Spot)? FindTarget(Vector3 from, Vector3 way)
    {
        var (best, found) = (s_aimCone, ((Vector3 Place, Vector3 Spot)?)null);
        foreach (var foe in _foes)
        {
            Look(foe.Position, foe.Velocity);
        }

        if (Errand is { Kind: ErrandKind.Wake, IsSeen: true } errand)
        {
            for (var i = 0; i < errand.Total; i++)
            {
                if (!errand.IsFound(i))
                {
                    Look(errand.Spots[i], Vector3.Zero);
                }
            }
        }

        foreach (var knot in Boss?.Knots ?? [])
        {
            Look(knot.Position, Boss!.Kind == BossKind.Nest ? Vector3.Zero : Boss.Velocity);
        }

        return found;

        void Look(Vector3 place, Vector3 velocity)
        {
            var distance = Vector3.Distance(place, from);
            var spot = place + (velocity * (distance / ShotSpeed));
            var share = Vector3.Dot(Vector3.Normalize(spot - from), way);
            if (distance < AimRange && share > best)
            {
                (best, found) = (share, (place, spot));
            }
        }
    }

    private Vector3 GetRoundPlace(Foe foe)
    {
        var lantern = _lanterns[foe.Lantern];
        var angle = foe.Phase + (_time * 0.32f);
        var place = lantern.Flame + (new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * 125) + new Vector3(0, 12 * MathF.Sin((angle * 2) + foe.Phase), 0);
        return new Vector3(place.X, MathF.Max(place.Y, Land.GetFloor(new Vector2(place.X, place.Z)) + 25), place.Z);
    }

    private void MoveFoes(float elapsed)
    {
        foreach (var foe in _foes)
        {
            foe.Mark = MathF.Max(0, foe.Mark - (elapsed * 1.6f));
            var distance = Vector3.Distance(foe.Position, Flight.Position);
            // lets go when the ship is far, so that a fast flight is a way out
            // or when its lantern is, which it never leaves alone
            foe.IsAwake = distance < (foe.IsAwake ? SightRange * 1.7f : SightRange) && Vector3.Distance(foe.Position, _lanterns[foe.Lantern].Flame) < LeashRange;
            var (goal, speed) = foe.Kind == FoeKind.Thief ? Flee(foe, distance, elapsed) : Chase(foe);
            var wished = goal - foe.Position;
            wished = wished.LengthSquared() > 1 ? Vector3.Normalize(wished) * speed : foe.Velocity;
            foe.Velocity = Vector3.Lerp(foe.Velocity, wished, 1 - MathF.Exp(-1.6f * elapsed));
            foe.Position += foe.Velocity * elapsed;
            var floor = Land.GetFloor(new Vector2(foe.Position.X, foe.Position.Z)) + 12;
            foe.Position = foe.Position with { Y = MathF.Max(foe.Position.Y, floor) };
            foe.Wait -= elapsed;
            if (foe.IsAwake && foe.Wait <= 0 && distance < 280 && foe.Kind != FoeKind.Thief)
            {
                foe.Wait = 2.6f + (_random.NextSingle() * 1.6f);
                Aim(foe.Position, 1, foe.Kind == FoeKind.Warden ? 3 : 1);
            }
        }
    }

    private (Vector3 Goal, float Speed) Chase(Foe foe)
    {
        var speed = foe.Kind == FoeKind.Warden ? 50f : 66;
        if (!foe.IsAwake)
        {
            return (GetRoundPlace(foe), speed);
        }

        // comes from its own side, or all of them would fly at one point
        var angle = foe.Phase + (_time * 0.5f);
        var side = new Vector3(MathF.Cos(angle), 0.25f, MathF.Sin(angle)) * (75 * foe.Size);
        // races ahead of the ship between two rounds, because a foe that stays beside it can never be hit
        var isAhead = MathF.Sin((_time * 0.62f) + (foe.Phase * 1.7f)) > -0.1f;
        var goal = Flight.Position + (isAhead ? (Flight.Forward * 185) + (side * 0.45f) : (Flight.Forward * 60) + side);
        var flame = _lanterns[foe.Lantern].Flame.Y;
        goal.Y = MathHelper.Clamp(goal.Y, flame - 160, flame + 190);
        return (goal, isAhead ? MathF.Max(speed, Flight.Speed) * 1.3f : speed * 1.15f);
    }

    /// <summary>
    /// Flies low and far around the lantern. It waits a little for a ship that is slow, because a chase without a sight of it is no fun.
    /// </summary>
    private (Vector3 Goal, float Speed) Flee(Foe foe, float distance, float elapsed)
    {
        if (!foe.IsAwake)
        {
            return (GetRoundPlace(foe), 60);
        }

        var speed = distance > 380 ? 58f : distance < 90 ? 122 : 98;
        foe.Phase += speed / ThiefRound * elapsed;
        var angle = foe.Phase + 0.35f;
        var radius = ThiefRound + (130 * MathF.Sin(foe.Phase * 3.1f));
        var place = _lanterns[foe.Lantern].Foot + new Vector3(MathF.Cos(angle) * radius, 0, MathF.Sin(angle) * radius);
        return (Raise(place, 30 + (12 * MathF.Sin(_time * 1.1f))), speed);
    }

    private void MoveBoss(float elapsed)
    {
        if (Boss is not { } boss)
        {
            return;
        }

        boss.Step(Land, elapsed);
        var isNear = IsBossNear;
        foreach (var knot in boss.Knots)
        {
            knot.Wait -= isNear ? elapsed : 0;
            if (knot.Wait <= 0)
            {
                knot.Wait = 3.6f + (_random.NextSingle() * 2);
                // opens a fan from the head of the giant, which is wide enough to fly through
                Aim(knot.Position, 0.9f, boss.Kind == BossKind.Giant && knot.Index == 2 ? 5 : 1);
            }
        }

        if (boss.Kind != BossKind.Nest && boss.Body.Append(boss.Position).Any(place => Vector3.Distance(place, Flight.Position) < (boss.Kind == BossKind.Giant ? 16 : 11)))
        {
            Hurt();
        }

        _spawnWait -= isNear ? elapsed : 0;
        if (_spawnWait <= 0 && _foes.Count(foe => foe.IsHelper) < 3)
        {
            _spawnWait = 11;
            AddFoe(FoeKind.Copy, boss.Lantern, _random.NextSingle() * MathHelper.TwoPi, true);
        }
    }

    private void Aim(Vector3 from, float speed, int count)
    {
        // aims at a part of the way only, so that a turn is enough to get out of it
        var time = Vector3.Distance(from, Flight.Position) / (FoeShotSpeed * speed);
        var spot = Flight.Position + (Flight.Forward * Flight.Speed * MathF.Min(time, 2) * 0.7f);
        var way = Vector3.Normalize(spot - from);
        for (var i = 0; i < count; i++)
        {
            var turn = Matrix.CreateRotationY((i - ((count - 1) / 2f)) * 0.17f);
            _foeShots.Add(new Shot(from, Vector3.TransformNormal(way, turn) * FoeShotSpeed * speed, 5));
        }

        _events.Add(VoyageEvent.FoeFired);
    }

    private void MoveShots(float elapsed)
    {
        _shots = [.. Move(_shots, elapsed).Where(shot => !HitsFoe(shot, elapsed))];
        var kept = new List<Shot>();
        foreach (var shot in Move(_foeShots, elapsed))
        {
            var distance = Vector3.Distance(shot.Position, Flight.Position);
            if (Flight.IsRolling && distance < 18)
            {
                // turns a shot that is thrown aside into some energy
                Flight.Refill(0.06f);
                _events.Add(VoyageEvent.Dodged);
            }
            else if (distance < 5.5f)
            {
                Hurt();
            }
            else
            {
                kept.Add(shot);
            }
        }

        _foeShots = kept;
        _foes.RemoveAll(foe => IsGone(foe.Health, foe.Position, VoyageEvent.FoeGone));
        if (Boss is not { } boss)
        {
            return;
        }

        boss.Knots.RemoveAll(knot => IsGone(knot.Health, knot.Position, VoyageEvent.KnotGone));
        if (boss.Knots.Count == 0)
        {
            _gone.AddRange(boss.Body.Append(boss.Position));
            _gone.AddRange(_foes.Where(foe => foe.IsHelper).Select(foe => foe.Position));
            _foes.RemoveAll(foe => foe.IsHelper);
            _foeShots.Clear();
            Boss = null;
            _events.Add(VoyageEvent.BossGone);
        }
    }

    private bool IsGone(float health, Vector3 place, VoyageEvent happened)
    {
        if (health > 0)
        {
            return false;
        }

        _gone.Add(place);
        _events.Add(happened);
        return true;
    }

    private IEnumerable<Shot> Move(List<Shot> shots, float elapsed)
    {
        return shots.Select(shot => shot with { Position = shot.Position + (shot.Velocity * elapsed), Life = shot.Life - elapsed })
            .Where(shot => shot.Life > 0 && shot.Position.Y > Land.GetFloor(new Vector2(shot.Position.X, shot.Position.Z)));
    }

    private bool HitsFoe(Shot shot, float elapsed)
    {
        // looks at the whole way of this step, because the light is faster than the size of a foe
        var start = shot.Position - (shot.Velocity * elapsed);
        foreach (var foe in _foes)
        {
            if (GetDistance(foe.Position, start, shot.Position) < foe.Reach)
            {
                (foe.Health, foe.Mark) = (foe.Health - 0.5f, 1);
                _events.Add(VoyageEvent.FoeHit);
                return true;
            }
        }

        foreach (var knot in Boss?.Knots ?? [])
        {
            if (GetDistance(knot.Position, start, shot.Position) < knot.Reach)
            {
                (knot.Health, knot.Mark) = (knot.Health - 0.5f, 1);
                _events.Add(VoyageEvent.FoeHit);
                return true;
            }
        }

        return Errand?.Hit(bud => GetDistance(bud, start, shot.Position) < 15, _events) == true;
    }

    private static float GetDistance(Vector3 place, Vector3 start, Vector3 end)
    {
        var way = end - start;
        var part = way.LengthSquared() < 0.0001f ? 0 : MathHelper.Clamp(Vector3.Dot(place - start, way) / way.LengthSquared(), 0, 1);
        return Vector3.Distance(place, start + (way * part));
    }

    private void CollectMotes(float elapsed)
    {
        for (var i = _motes.Count - 1; i >= 0; i--)
        {
            var away = Flight.Position - _motes[i];
            var distance = away.Length();
            if (distance < MoteReach)
            {
                _motes.RemoveAt(i);
                Flight.Refill(0.14f);
                _events.Add(VoyageEvent.Mote);
            }
            else if (distance < MoteReach * 3)
            {
                // comes to the ship, because a mote that is missed by a little is no fun
                _motes[i] += away / distance * MathF.Min(distance, 130 * elapsed);
            }
        }
    }

    private void LightLanterns()
    {
        foreach (var lantern in _lanterns)
        {
            if (lantern.IsLit || CountGuards(lantern) > 0 || FindErrand(lantern) is not null || Vector3.Distance(lantern.Flame, Flight.Position) > LightReach)
            {
                continue;
            }

            lantern.IsLit = true;
            LastLine = lantern.Plan.Line;
            // comes back here after a defeat, a little away from the tower
            (_haven, _havenYaw) = (Raise(lantern.Foot + new Vector3(0, 0, 90), 60), 0);
            Shield = MaxShield;
            _events.Add(VoyageEvent.Lit);
            if (IsDone)
            {
                _events.Add(VoyageEvent.RegionDone);
            }
        }
    }
}
