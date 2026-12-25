using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// A kind of car in the traffic.
/// </summary>
/// <param name="HalfLength">The half of the length, in meters.</param>
/// <param name="Share">How often it comes, next to the other kinds.</param>
/// <param name="Pace">How fast it drives, next to a usual car.</param>
/// <param name="File">The start of the name of its model, or null for a car that the game builds.</param>
/// <param name="HasPaint">Tells if it comes in several colors.</param>
/// <param name="IsBig">Tells if it is high and wide, with a deep sound.</param>
public sealed record VehicleKind(string Name, float HalfLength, float Mass, float Share, float Pace, string? File = null, bool HasPaint = false, bool IsBig = false)
{
    public static readonly VehicleKind Taxi = new("Taxi", 2.5f, 1800, 0.26f, 1.08f, "canyon_75_taxi");
    public static readonly VehicleKind Coupe = new("Coupe", 2.4f, 1420, 0.07f, 1, "exterminator_00", true);
    public static readonly VehicleKind Sedan = new("Sedan", 2.3f, 1230, 0.07f, 1, "kiri_94_racemod", true);
    public static readonly VehicleKind Muscle = new("Muscle car", 2.45f, 1640, 0.07f, 1.02f, "phoenix_455_71", true);
    public static readonly VehicleKind Hatchback = new("Hatchback", 2.1f, 1080, 0.08f, 1, "tiara_gt_83_tuned", true);
    public static readonly VehicleKind Mini = new("Mini", 1.6f, 700, 0.05f, 0.96f, "lasley_67", true);
    public static readonly VehicleKind Police = new("Police", 2.4f, 1500, 0.02f, 0.95f, "exterminator_00_interceptor");
    public static readonly VehicleKind Truck = new("Truck", 3, 3200, 0.08f, 0.9f, "lct_3000_95", true, true);
    public static readonly VehicleKind FamilyVan = new("Family van", 2.45f, 2000, 0.1f, 0.96f, "shvan_92", true, true);
    public static readonly VehicleKind Ambulance = new("Ambulance", 2.55f, 2400, 0.03f, 1, "shvan_92_ambulance", false, true);
    public static readonly VehicleKind Cruiser = new("Police cruiser", 2.5f, 1720, 0.06f, 0.95f, "fairheaven_lt_80_cop_cruiser");
    public static readonly VehicleKind Saloon = new("Saloon", 2.5f, 1700, 0.13f, 0.98f, "fairheaven_lt_80", true);
    public static readonly VehicleKind Estate = new("Estate", 2.5f, 1750, 0.09f, 0.96f, "fairheaven_sw_84", true);
    public static readonly VehicleKind Limousine = new("Limousine", 2.45f, 1650, 0.1f, 1, "negotiator_80", true);
    public static readonly VehicleKind BigCoupe = new("Big coupe", 2.45f, 1560, 0.08f, 1, "riverside_88", true);
    public static readonly VehicleKind Pickup = new("Pickup", 2.45f, 1900, 0.07f, 0.97f, "lightbody_lifted_85", true, true);
    public static readonly VehicleKind Armored = new("Armored truck", 3.15f, 5200, 0.03f, 0.88f, "md_84_armored", false, true);
    public static readonly VehicleKind Van = new("Van", 3.1f, 2600, 0.05f, 0.92f, IsBig: true);
    public static readonly VehicleKind Bus = new("Bus", 6, 12_000, 0.09f, 0.8f, IsBig: true);

    public static readonly VehicleKind[] All = [Taxi, Coupe, Sedan, Muscle, Hatchback, Mini, Police, Cruiser, Saloon, Estate, Limousine, BigCoupe, Pickup, Truck, FamilyVan, Armored, Ambulance, Van, Bus];

    /// <summary>
    /// Gets how far the last circle that stops other cars is from the middle.
    /// </summary>
    public float Reach { get; } = HalfLength - Contact.Radius;
}

/// <summary>
/// One car of the traffic. It follows its lane as a train follows its rails, until a hit throws it out of it.
/// </summary>
public sealed class Vehicle
{
    private const float Spacing = 2;

    // is how long a driver waits behind the player before the horn, in seconds
    private const float FirstPatience = 3.5f;

    private readonly StreetGraph _graph;
    private readonly Random _random;
    private readonly List<Vector2> _path = [];
    private readonly List<float> _limits = [];
    private readonly Queue<(float Place, Junction Junction, Vector2 Direction)> _stops = [];
    private Way _way;
    private int _lane;
    private float _startTrim;

    // is the place on the path, counted from the first point that is still known
    private float _along;
    private float _passed;
    private float _wait;
    private float _nerve;
    private float _rest;
    private float _patience = FirstPatience;

    public Vehicle(StreetGraph graph, Way way, int lane, float along, VehicleKind kind, int paint, int number, Random random)
    {
        (_graph, _way, _lane, _startTrim, _random, Kind, Paint, Number) = (graph, way, lane, along, random, kind, paint, number);
        Body = new Car(CarSpec.All[0] with { Mass = kind.Mass }, Vector2.Zero, 0);
        Extend();
        Speed = GetCruise(way) * 0.8f;
        Settle(0);
    }

    public VehicleKind Kind { get; }

    public int Paint { get; }

    /// <summary>
    /// Gets a number of its own, which tells who gives way.
    /// </summary>
    public int Number { get; }

    /// <summary>
    /// Gets the car that a hit pushes away.
    /// </summary>
    public Car Body { get; }

    public CarPose Pose { get; } = new();

    public Vector2 Position => Body.Position;

    public float Speed { get; private set; }

    /// <summary>
    /// Gets if the driver uses the horn in this step, because the player stands in the way.
    /// </summary>
    public bool IsHonking { get; private set; }

    /// <summary>
    /// Gets if a hit threw the car out of its lane.
    /// </summary>
    public bool IsStruck { get; private set; }

    /// <summary>
    /// Gets if the car stays where it is, because its lane is too far away.
    /// </summary>
    public bool IsBroken { get; private set; }

    public void Update(IReadOnlyList<Vehicle> others, Car? player, float time, float elapsed, Obstacles? obstacles, Pavement? pavement)
    {
        IsHonking = false;
        if (IsStruck)
        {
            Recover(elapsed, obstacles, pavement);
            return;
        }

        var free = FindFreeWay(others, player, time, elapsed);
        // keeps the distance of two seconds, and brakes harder when less is left
        var target = GetAllowedSpeed(free);
        var change = target > Speed ? MathF.Min(target - Speed, 2.2f * elapsed) : MathF.Max(target - Speed, -9 * elapsed);
        var braking = elapsed > 0 ? -change / elapsed : 0;
        Speed = MathF.Max(0, Speed + change);
        _along += Speed * elapsed;
        Settle(elapsed, braking > 0.7f || Speed < 0.2f);
        if (((_path.Count - 1) * Spacing) - _along < 70)
        {
            Extend();
        }
    }

    /// <summary>
    /// Lets the car slide after a hit.
    /// </summary>
    public void Strike()
    {
        (IsStruck, _rest) = (true, 0);
    }

    private static float GetCruise(Way way)
    {
        return way.Street.Name?.Contains("Lake Shore", StringComparison.Ordinal) == true ? 18 : way.Street.Width > 13 ? 12.5f : 10.5f;
    }

    /// <summary>
    /// Finds how far the car may drive, until a red light or the next car.
    /// </summary>
    private float FindFreeWay(IReadOnlyList<Vehicle> others, Car? player, float time, float elapsed)
    {
        var here = _passed + _along;
        while (_stops.TryPeek(out var old) && old.Place < here - 0.5f)
        {
            _stops.Dequeue();
        }

        var free = 200f;
        if (_stops.TryPeek(out var stop))
        {
            var distance = stop.Place - here;
            var color = TrafficLights.Get(stop.Junction, stop.Direction, time);
            // goes on when the light changes too late to stop without a scare
            if (color == LightColor.Red ? distance > (Speed * Speed / 14) - 1 : color == LightColor.Yellow && distance > Speed * Speed / 6)
            {
                free = MathF.Max(0, distance);
            }
        }

        var look = MathF.Min(free, 12 + (Speed * 2.6f)) + Kind.HalfLength;
        var blocked = float.MaxValue;
        var isCrossing = false;
        foreach (var other in others)
        {
            if (other == this || Vector2.DistanceSquared(other.Position, Position) > (look + 8) * (look + 8))
            {
                continue;
            }

            var isAside = MathF.Abs(Vector2.Dot(other.Body.Forward, Body.Forward)) < 0.7f || Vector2.Dot(other.Body.Forward, Body.Forward) < 0;
            // lets one of two cars leave first, when they came into the same lane side by side
            var isMerged = !isAside && Number < other.Number && Vector2.DistanceSquared(other.Position, Position) < MathF.Pow(Kind.Reach + other.Kind.Reach + 1, 2);
            // passes a car that waits for this one, or both would wait for ever
            if ((isAside || isMerged) && _nerve > 0 && !other.IsStruck)
            {
                continue;
            }

            var gap = FindGap(other.Body, other.Kind.Reach, look, 2.0f);
            if (!isAside && gap == float.MaxValue && Number > other.Number)
            {
                // sees a car that comes into the same lane from the side, and one of the two gives way
                gap = FindGap(other.Body, other.Kind.Reach, look, 2.0f, other.Body.Forward * MathF.Max(3, other.Speed));
            }

            if (gap < blocked)
            {
                (blocked, isCrossing) = (gap, (isAside || isMerged) && !other.IsStruck);
            }
        }

        _wait = isCrossing && Speed < 0.3f ? _wait + elapsed : 0;
        _nerve -= elapsed;
        if (_wait > 2.5f)
        {
            (_wait, _nerve) = (0, 4);
        }

        if (player is not null)
        {
            var gap = FindGap(player, Contact.CircleOffset, look, 2.1f);
            // stays calm at a red light, where the player waits too
            Wait(gap < 7 && gap <= blocked && gap <= free + Kind.HalfLength && free > 12 && player.Velocity.Length() < 1, elapsed);
            blocked = MathF.Min(blocked, gap);
        }

        return MathF.Min(free, MathF.Max(0, blocked - 2.5f));
    }

    private void Wait(bool isBlocked, float elapsed)
    {
        if (!isBlocked || Speed > 0.5f)
        {
            _patience = FirstPatience;
            return;
        }

        _patience -= elapsed;
        if (_patience <= 0)
        {
            // waits longer the next time, because a horn that never ends tires the ears
            (IsHonking, _patience) = (true, 7 + (_random.NextSingle() * 6));
        }
    }

    /// <summary>
    /// Measures the way from the nose of the car to another one on its path.
    /// </summary>
    private float FindGap(Car other, float reach, float look, float width, Vector2 later = default)
    {
        var middle = other.Position + later;
        if (Vector2.DistanceSquared(middle, Position) > (look + 8) * (look + 8))
        {
            return float.MaxValue;
        }

        var ahead = other.Forward * reach;
        for (var place = 0f; place < look; place += Spacing)
        {
            var point = GetPlace(_along + place);
            var side = point - middle;
            var share = MathHelper.Clamp(Vector2.Dot(side, ahead) / MathF.Max(ahead.LengthSquared(), 0.01f), -1, 1);
            var away = side - (ahead * share);
            // leaves out what stands beside the car or behind it
            if (away.LengthSquared() < width * width && Vector2.Dot(middle - Position, Body.Forward) > 0)
            {
                return MathF.Max(0, place - Kind.HalfLength - 0.9f);
            }
        }

        return float.MaxValue;
    }

    private float GetAllowedSpeed(float free)
    {
        var allowed = MathF.Sqrt(2 * 2.8f * free);
        var first = (int)(_along / Spacing);
        for (var i = first; i < Math.Min(_limits.Count, first + 24); i++)
        {
            allowed = MathF.Min(allowed, MathF.Sqrt((_limits[i] * _limits[i]) + (2 * 2.2f * MathF.Max(0, (i * Spacing) - _along))));
        }

        return allowed < 0.15f ? 0 : allowed;
    }

    /// <summary>
    /// Puts the car on its path. Each axle follows it, so that a long bus swings its back through a corner.
    /// </summary>
    private void Settle(float elapsed, bool isBraking = false)
    {
        var axle = Kind.HalfLength * 0.55f;
        var (front, back) = (GetPlace(_along + axle), GetPlace(_along - axle));
        var heading = Car.GetHeading(front - back);
        Body.Place((front + back) / 2, heading);
        Body.Velocity = Body.Forward * Speed;
        var ahead = Car.GetHeading(GetPlace(_along + axle + 1.5f) - front);
        Pose.Update(Body.Position, heading, Speed, MathHelper.Clamp(MathHelper.WrapAngle(heading - ahead), -0.6f, 0.6f), isBraking, elapsed);
    }

    /// <summary>
    /// Brakes after a hit, waits a moment, and drives back into the lane if it is near.
    /// </summary>
    private void Recover(float elapsed, Obstacles? obstacles, Pavement? pavement)
    {
        if (obstacles is not null)
        {
            Contact.Move(Body, new Pedals(0, Body.Velocity.Length() > 0.5f ? 0.7f : 0, 0, true), obstacles, elapsed, pavement);
        }

        Pose.Update(Body, elapsed);
        Speed = Body.Velocity.Length();
        _rest = Speed < 0.6f ? _rest + elapsed : 0;
        if (_rest < 2.5f || IsBroken)
        {
            return;
        }

        Body.Velocity = Vector2.Zero;
        var first = Math.Max(0, (int)(_along / Spacing) - 8);
        var near = Enumerable.Range(first, Math.Max(0, Math.Min(30, _path.Count - first - 14))).MinBy(i => Vector2.DistanceSquared(_path[i], Position));
        var target = near + 8;
        if (target + 1 >= _path.Count || Vector2.Distance(_path[near], Position) > 5 || Vector2.Dot(Vector2.Normalize(_path[target] - Position), Body.Forward) < 0.6f)
        {
            IsBroken = true;
            return;
        }

        // starts the path behind the car, because the back axle follows it too
        var kept = _path[target..];
        var (from, to) = (Position, kept[0]);
        var reach = Vector2.Distance(from, to) * 0.4f;
        var (a, b) = (from + (Body.Forward * reach), to - (Vector2.Normalize(kept[1] - kept[0]) * reach));
        var curve = Enumerable.Range(0, 25).Select(i => Bend(from, a, b, to, i / 24f)).Prepend(from - (Body.Forward * 8));
        var joined = Lines.Resample([.. curve, .. kept.Skip(1)], Spacing, false);
        _passed += (target * Spacing) - ((joined.Count - kept.Count) * Spacing);
        _path.Clear();
        _limits.Clear();
        AddPoints(joined, _way);
        (_along, IsStruck, Speed) = (8, false, 0);
    }

    private Vector2 GetPlace(float along)
    {
        var place = MathHelper.Clamp(along / Spacing, 0, _path.Count - 1.001f);
        var index = (int)place;
        return Vector2.Lerp(_path[index], _path[index + 1], place - index);
    }

    /// <summary>
    /// Chooses the next streets, and draws the path through them.
    /// </summary>
    private void Extend()
    {
        while (((_path.Count - 1) * Spacing) - _along < 140)
        {
            var choices = _graph.FindNext(_way).ToArray();
            var next = Choose(choices);
            var turn = StreetGraph.GetTurn(_way, next);
            // changes the lane before a corner, when there is room for it
            var room = _way.Length - _startTrim;
            var lane = MathF.Abs(turn) < 0.6f || room < 45 ? _lane : turn > 0 ? _way.OpenLanes[^1] : _way.OpenLanes[0];
            var nextLane = MathF.Abs(turn) > 0.6f ? turn > 0 ? next.OpenLanes[^1] : next.OpenLanes[0]
                // stays beside the same kerb, because a lane more or less is mostly on the left
                : next.FindLane(_way.Street.IsOneWay && !next.Street.IsOneWay ? lane : lane + next.Lanes - _way.Lanes);
            var cut = MathF.Min(MathF.Abs(turn) < 0.25f ? 3 : 9, MathF.Min(_way.Length, next.Length) * 0.45f);
            var end = MathF.Max(_startTrim + 0.1f, _way.Length - cut);
            var points = new List<Vector2>();
            for (var along = _startTrim; along < end; along += Spacing)
            {
                var share = MathHelper.SmoothStep(0, 1, MathHelper.Clamp((along - _startTrim - 8) / 30, 0, 1));
                points.Add(_way.GetPlace(along, MathHelper.Lerp(_way.GetOffset(_lane), _way.GetOffset(lane), share)));
            }

            var (from, to) = (_way.GetPlace(end, _way.GetOffset(lane)), next.GetPlace(cut, next.GetOffset(nextLane)));
            var reach = Vector2.Distance(from, to) * 0.4f;
            points.AddRange(Enumerable.Range(0, 9).Select(i => Bend(from, from + (_way.EndDirection * reach), to - (next.StartDirection * reach), to, i / 9f)));
            if (_graph.FindJunction(_way) is { } junction)
            {
                // finds where the crossing starts on this way, because its middle can be far from the end
                var before = Vector2.Dot(junction.Center - _way.Points[^1], _way.EndDirection);
                var line = _way.Length + MathF.Min(0, before - junction.Radius) - 4 - _startTrim;
                if (line > 0)
                {
                    var walked = _passed + (Math.Max(0, _path.Count - 1) * Spacing);
                    _stops.Enqueue((walked + line - Kind.HalfLength, junction, _way.EndDirection));
                }
            }

            points.Add(to);
            var way = _way;
            (_way, _lane, _startTrim) = (next, nextLane, cut);
            if (_path.Count > 0)
            {
                points.Insert(0, _path[^1]);
                _path.RemoveAt(_path.Count - 1);
                _limits.RemoveAt(_limits.Count - 1);
            }

            AddPoints(Lines.Resample(points, Spacing, false), way);
        }

        // forgets the way behind the car
        var old = Math.Min(_path.Count - 2, (int)(_along / Spacing) - 20);
        if (old > 0)
        {
            _path.RemoveRange(0, old);
            _limits.RemoveRange(0, old);
            _along -= old * Spacing;
            _passed += old * Spacing;
        }
    }

    /// <summary>
    /// Adds points to the path, with the speed at which a calm driver takes them.
    /// </summary>
    private void AddPoints(List<Vector2> points, Way way)
    {
        var start = _path.Count;
        _path.AddRange(points);
        var cruise = GetCruise(way) * Kind.Pace;
        for (var i = start; i < _path.Count; i++)
        {
            var limit = cruise;
            if (i > 1 && i < _path.Count - 1)
            {
                var (a, b) = (_path[i] - _path[i - 1], _path[i + 1] - _path[i]);
                var angle = MathF.Abs(MathF.Atan2((a.X * b.Y) - (a.Y * b.X), Vector2.Dot(a, b)));
                limit = MathF.Min(limit, MathF.Sqrt(2.4f * Spacing / MathF.Max(angle, 0.001f)));
            }

            _limits.Add(MathF.Max(limit, 2.5f));
        }
    }

    private Way Choose(Way[] ways)
    {
        // goes straight on most of the time, and a bus nearly always
        var chances = ways.Select(way => MathF.Abs(StreetGraph.GetTurn(_way, way)) < 0.6f ? 1 : Kind == VehicleKind.Bus ? 0.05f : 0.22f).ToArray();
        var left = _random.NextSingle() * chances.Sum();
        for (var i = 0; i < ways.Length; i++)
        {
            left -= chances[i];
            if (left <= 0)
            {
                return ways[i];
            }
        }

        return ways[^1];
    }

    private static Vector2 Bend(Vector2 from, Vector2 a, Vector2 b, Vector2 to, float share)
    {
        var rest = 1 - share;
        return (from * rest * rest * rest) + (a * 3 * rest * rest * share) + (b * 3 * rest * share * share) + (to * share * share * share);
    }
}
