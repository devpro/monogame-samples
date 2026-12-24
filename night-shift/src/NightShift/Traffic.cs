using Microsoft.Xna.Framework;

namespace NightShift;

/// <summary>
/// One car of the traffic, with the lane that it follows.
/// </summary>
public sealed class TrafficCar(Car car, Color paint)
{
    public Car Car { get; } = car;

    public Color Paint { get; } = paint;

    /// <summary>
    /// Gets how long the car has not moved.
    /// </summary>
    public float StillTime { get; internal set; }

    internal List<LanePoint> Lane { get; } = [];

    internal int Place { get; set; }

    internal float LooseTime { get; set; }

    internal Road Road { get; set; } = Streets.Ring;

    internal int Direction { get; set; }

    internal Crossing? Next { get; set; }
}

/// <summary>
/// A point of a lane, with its highest speed, and the light that a car obeys there.
/// </summary>
internal readonly record struct LanePoint(Vector2 Position, float Speed, Crossing? Stop = null, Road? Road = null);

/// <summary>
/// Drives cars around the player, on the right side of the streets. A car that is left far behind comes back somewhere else.
/// </summary>
public sealed class Traffic
{
    public const int Count = 32;

    private const float StreetSpeed = 12;
    private const float RingSpeed = 18;
    private const float TurnSpeed = 5.5f;
    private const float Braking = 3.2f;
    private const float LostDistance = 290;
    private const float NearDistance = 90;
    private const float FarDistance = 270;
    private const float Room = 6.5f;

    // leaves out the points of a road inside a crossing, where a curve joins the two lanes
    private const int CornerPoints = 2;

    // stops before the white bars
    private const int StopPoints = 4;

    private static readonly Color[] s_paints =
        [new(168, 172, 180), new(96, 116, 140), new(148, 92, 84), new(204, 196, 178), new(84, 108, 100), new(120, 104, 128), new(70, 76, 90)];

    private static readonly CarSpec[] s_specs = [CarSpec.Pip, CarSpec.Marlow, CarSpec.Tundra, CarSpec.Cab];

    private readonly Random _random;
    private readonly List<TrafficCar> _cars = [];
    private readonly List<Car> _near = [];
    private float _time;

    public Traffic(Random random, Vector2 player)
    {
        _random = random;
        for (var i = 0; i < Count; i++)
        {
            var car = new TrafficCar(new Car(new CarSetup(s_specs[i % s_specs.Length], new Tuning()), Vector2.Zero, 0), s_paints[i % s_paints.Length]);
            _cars.Add(car);
            Put(car, player, true);
        }
    }

    public IReadOnlyList<TrafficCar> Cars => _cars;

    public Signal GetSignal(Crossing crossing, Road road)
    {
        return crossing.GetSignal(road, _time);
    }

    public void Update(Car player, float elapsed)
    {
        _time += elapsed;
        foreach (var car in _cars)
        {
            Drive(car, player, elapsed);
        }

        Contact.Separate([player, .. _cars.Select(car => car.Car)]);
        foreach (var car in _cars)
        {
            var distance = Vector2.Distance(car.Car.Position, player.Position);
            car.StillTime = MathF.Abs(car.Car.Speed) < 0.3f ? car.StillTime + elapsed : 0;
            if (distance > LostDistance || (distance > NearDistance && car.StillTime > 30))
            {
                Put(car, player.Position, false);
            }
        }
    }

    private void Drive(TrafficCar car, Car player, float elapsed)
    {
        var body = car.Car;
        while (car.Place < car.Lane.Count - 1 && Vector2.Dot(car.Lane[car.Place + 1].Position - body.Position, body.Forward) < 0
            && Vector2.DistanceSquared(car.Lane[car.Place + 1].Position, body.Position) < 200)
        {
            car.Place++;
        }

        if (car.Place > 40)
        {
            car.Lane.RemoveRange(0, car.Place);
            car.Place = 0;
        }

        while (car.Lane.Count - car.Place < 30)
        {
            Extend(car);
        }

        var wished = FindSpeed(car, player);
        var target = FindTarget(car, 3.2f + (MathF.Abs(body.Speed) * 0.38f));
        var offset = target - body.Position;
        var curve = 2 * Vector2.Dot(offset, body.Right) / MathF.Max(offset.LengthSquared(), 1);
        var steering = MathHelper.Clamp(MathF.Atan(CarSetup.Wheelbase * curve) / body.GetSteeringLimit() * 1.15f, -1, 1);
        var error = wished - body.Speed;
        var pedals = wished < 0.4f && body.Speed < 1.5f ? new Pedals(0, body.Speed > 0.05f ? 0.5f : 0, steering)
            : error < -0.4f ? new Pedals(0, MathHelper.Clamp(-error / 4, 0.05f, 0.9f), steering)
            : new Pedals(MathHelper.Clamp(error / 4, 0, 0.5f), 0, steering);
        // looks for the walls only after a hit, because a car in its lane never meets one
        car.LooseTime = body.LastHit > 0.5f ? 6 : car.LooseTime - elapsed;
        body.LastHit = 0;
        if (car.LooseTime > 0)
        {
            Contact.Move(body, pedals, elapsed);
        }
        else
        {
            body.Update(pedals, elapsed);
        }
    }

    /// <summary>
    /// Finds the highest speed that still lets the car stop or slow down for what comes.
    /// </summary>
    private float FindSpeed(TrafficCar car, Car player)
    {
        var body = car.Car;
        var speed = car.Lane[car.Place].Speed;
        var stopping = body.Speed * body.Speed / (2 * Braking);
        var (walked, last) = (0f, body.Position);
        FindNear(car, player, stopping + 30);
        for (var i = car.Place + 1; i < car.Lane.Count && walked < stopping + 16; i++)
        {
            var point = car.Lane[i];
            // walks in half steps, so that no car hides between two points
            for (var half = 1; half <= 2; half++)
            {
                var place = Vector2.Lerp(last, point.Position, half / 2f);
                if (_near.Exists(other => IsOn(other, place)))
                {
                    var gap = walked + (Vector2.Distance(last, place)) - Room;
                    return MathF.Min(speed, MathF.Sqrt(2 * Braking * MathF.Max(0, gap)));
                }
            }

            walked += Vector2.Distance(last, point.Position);
            last = point.Position;
            speed = MathF.Min(speed, MathF.Sqrt((point.Speed * point.Speed) + (2 * Braking * walked)));
            if (point.Stop is { } crossing)
            {
                var signal = crossing.GetSignal(point.Road!, _time);
                // goes on when the light changes too late to stop softly
                var isLate = signal == Signal.Slow && walked < stopping * 0.8f;
                if (signal != Signal.Go && !isLate)
                {
                    return MathF.Min(speed, MathF.Sqrt(2 * Braking * MathF.Max(0, walked - 1.5f)));
                }
            }
        }

        return speed;
    }

    /// <summary>
    /// Keeps only the cars that can matter, before the lane is checked point by point.
    /// </summary>
    private void FindNear(TrafficCar self, Car player, float distance)
    {
        _near.Clear();
        _near.AddRange(_cars.Where(other => other != self).Select(other => other.Car).Append(player)
            .Where(other => Vector2.DistanceSquared(other.Position, self.Car.Position) < distance * distance));
    }

    private static bool IsOn(Car other, Vector2 place)
    {
        const float near = 1.9f * 1.9f;
        return Vector2.DistanceSquared(other.Position, place) < 36
            && (Vector2.DistanceSquared(other.Position + (other.Forward * 1.4f), place) < near
                || Vector2.DistanceSquared(other.Position - (other.Forward * 1.4f), place) < near);
    }

    private static Vector2 FindTarget(TrafficCar car, float distance)
    {
        var last = car.Car.Position;
        for (var i = car.Place + 1; i < car.Lane.Count; i++)
        {
            var step = Vector2.Distance(last, car.Lane[i].Position);
            if (step >= distance)
            {
                return Vector2.Lerp(last, car.Lane[i].Position, distance / step);
            }

            distance -= step;
            last = car.Lane[i].Position;
        }

        return last;
    }

    /// <summary>
    /// Puts a car on a lane where the player does not see it appear.
    /// </summary>
    private void Put(TrafficCar car, Vector2 player, bool isFirst)
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            var road = Streets.All[_random.Next(Streets.All.Count)];
            var (index, direction) = (_random.Next(road.Points.Count), _random.Next(2) == 0 ? 1 : -1);
            var place = GetLane(road, index, direction);
            var distance = Vector2.Distance(place, player);
            if (distance < (isFirst ? 35 : NearDistance) || distance > FarDistance
                || Streets.FindAround(place).Any(other => other.Road != road && other.Distance < 26)
                || _cars.Any(other => other != car && Vector2.DistanceSquared(other.Car.Position, place) < 400)
                || Crossing.FindNext(road, index, direction) is not { } next
                || !(isFirst || distance > FarDistance - 40 || IsHidden(place, player)))
            {
                continue;
            }

            car.Lane.Clear();
            (car.Place, car.StillTime, car.LooseTime, car.Road, car.Direction, car.Next) = (0, 0, 0, road, direction, next);
            AddLeg(car, index);
            var forward = road.GetForward(index) * direction;
            car.Car.Place(place, Car.GetHeading(forward));
            car.Car.Velocity = forward * GetSpeed(road) * 0.8f;
            return;
        }
    }

    /// <summary>
    /// Tells if houses stand between two places.
    /// </summary>
    private static bool IsHidden(Vector2 from, Vector2 to)
    {
        return Enumerable.Range(1, 11).Select(i => Vector2.Lerp(from, to, i / 12f))
            .Any(point => point.Y > Streets.ParkLine && point.Y < Scenery.CoastLine && Streets.GetExcess(point) > Streets.Pavement + 5);
    }

    private static float GetSpeed(Road road)
    {
        return road.IsClosed ? RingSpeed : StreetSpeed;
    }

    /// <summary>
    /// Gets a point in the middle of the right lane.
    /// </summary>
    private static Vector2 GetLane(Road road, int index, int direction)
    {
        return road.Points[index] + (road.GetRight(index) * direction * road.HalfWidth * 0.5f);
    }

    /// <summary>
    /// Adds the lane from a point of the road to its next crossing.
    /// </summary>
    private static void AddLeg(TrafficCar car, int index)
    {
        var (road, count) = (car.Road, car.Road.Points.Count);
        var end = car.Next!.GetArm(road).Index;
        var steps = (end - index) * car.Direction;
        steps = road.IsClosed ? ((steps % count) + count) % count : steps;
        for (var i = 0; i <= steps - CornerPoints; i++)
        {
            var isStop = i == steps - StopPoints;
            car.Lane.Add(new LanePoint(
                GetLane(road, (((index + (i * car.Direction)) % count) + count) % count, car.Direction), GetSpeed(road), isStop ? car.Next : null, road));
        }
    }

    /// <summary>
    /// Chooses the way after the crossing. Nobody turns left in front of the cars that come, because both would wait for ever.
    /// </summary>
    private void Extend(TrafficCar car)
    {
        var crossing = car.Next!;
        var arm = crossing.GetArm(car.Road);
        var other = crossing.First == arm ? crossing.Second : crossing.First;
        var forward = arm.GetForward(car.Direction);
        var ways = new List<(Arm Arm, int Direction)>();
        var isEnd = !arm.CanLeave(car.Direction);
        if (!isEnd)
        {
            ways.Add((arm, car.Direction));
        }

        foreach (var direction in new[] { 1, -1 })
        {
            var next = other.GetForward(direction);
            var isRight = Vector2.Dot(next, new Vector2(-forward.Y, forward.X)) > 0;
            if (other.CanLeave(direction) && (isRight || isEnd))
            {
                ways.Add((other, direction));
            }
        }

        var (way, turn) = ways[_random.Next(ways.Count)];
        var isTurn = way != arm;
        var from = car.Lane[^1].Position;
        var to = GetLane(way.Road, ((way.Index + (CornerPoints * turn)) + way.Road.Points.Count) % way.Road.Points.Count, turn);
        var corner = isTurn ? Cross(from, forward, to, way.GetForward(turn)) : (from + to) / 2;
        for (var i = 1; i < 7; i++)
        {
            var share = i / 7f;
            car.Lane.Add(new LanePoint(
                Vector2.Lerp(Vector2.Lerp(from, corner, share), Vector2.Lerp(corner, to, share), share), isTurn ? TurnSpeed : GetSpeed(way.Road)));
        }

        var start = ((way.Index + (CornerPoints * turn)) + way.Road.Points.Count) % way.Road.Points.Count;
        (car.Road, car.Direction, car.Next) = (way.Road, turn, Crossing.FindNext(way.Road, start, turn));
        AddLeg(car, start);
    }

    private static Vector2 Cross(Vector2 from, Vector2 forward, Vector2 to, Vector2 next)
    {
        var across = (forward.X * next.Y) - (forward.Y * next.X);
        var offset = to - from;
        return MathF.Abs(across) < 0.2f ? (from + to) / 2 : from + (forward * (((offset.X * next.Y) - (offset.Y * next.X)) / across));
    }
}
