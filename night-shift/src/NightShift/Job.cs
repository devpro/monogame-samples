using Microsoft.Xna.Framework;

namespace NightShift;

public enum JobKind
{
    Taxi,
    Delivery
}

/// <summary>
/// Somebody who takes the taxi, with a sentence for the way.
/// </summary>
public sealed record Passenger(string Name, string Words, Color Coat);

/// <summary>
/// A place where the car must stop. The side is where people wait, on the pavement.
/// </summary>
public sealed record JobStop(Vector2 Position, Vector2 Side, float Distance, Passenger? Passenger, bool IsPickup);

/// <summary>
/// An evening of work. A passenger of the taxi wants a soft ride, and the parcels want a fast one.
/// </summary>
public sealed class Job
{
    public const float Reach = 10;
    public const int Passengers = 3;
    public const int Parcels = 5;

    private const float StopTime = 1.2f;
    private const float FirstTime = 18;

    // is the speed of a good driver through the city, in meters per second
    private const float ParcelPace = 11.5f;

    // is what a person feels as a hard brake or a fast corner, in meters per second each second
    private const float SoftLimit = 6;

    private static readonly Passenger[] s_passengers =
    [
        new("Mina", "I play the cello tonight. No bumps, please", new Color(186, 92, 96)), new("Mr. Alder", "My soup is still hot. Go softly", new Color(92, 122, 170)),
        new("Joss", "I baked a cake with four floors", new Color(206, 160, 82)), new("Nour", "The baby just fell asleep", new Color(112, 156, 124)),
        new("Petra", "Take the road by the sea, if it is there", new Color(148, 108, 164)), new("Old Sam", "I drove this taxi for thirty years", new Color(132, 126, 120)),
        new("Lin", "I have a goldfish in this bag", new Color(88, 156, 164)), new("Theo", "First date. How does my hair look?", new Color(196, 116, 82))
    ];

    private readonly List<JobStop> _stops = [];
    private float _stopTime;

    public Job(JobKind kind, Random random, Vector2 start)
    {
        Kind = kind;
        var people = s_passengers.OrderBy(_ => random.Next()).ToArray();
        var position = start;
        var count = kind == JobKind.Taxi ? Passengers * 2 : Parcels;
        for (var i = 0; i < count; i++)
        {
            var isPickup = kind == JobKind.Taxi && i % 2 == 0;
            var (shortest, longest) = kind == JobKind.Delivery ? (260, 480) : isPickup ? (120, 260) : (450, 800);
            _stops.Add(FindStop(random, position, shortest, longest, kind == JobKind.Taxi ? people[i / 2] : null, isPickup));
            position = _stops[^1].Position;
        }

        TimeLeft = FirstTime + (_stops[0].Distance / ParcelPace);
    }

    public JobKind Kind { get; }

    public IReadOnlyList<JobStop> Stops => _stops;

    public int Done { get; private set; }

    public JobStop? Next => IsOver ? null : _stops[Done];

    public bool IsOver { get; private set; }

    /// <summary>
    /// Gets how happy the passenger is, from 0 to 1.
    /// </summary>
    public float Comfort { get; private set; } = 1;

    public bool HasPassenger => Kind == JobKind.Taxi && !IsOver && !_stops[Done].IsPickup;

    /// <summary>
    /// Gets the time to bring the next parcel.
    /// </summary>
    public float TimeLeft { get; private set; }

    /// <summary>
    /// Gets how far a passenger is on the way between the pavement and the car, from 0 to 1.
    /// </summary>
    public float StopShare => MathHelper.Clamp(_stopTime / StopTime, 0, 1);

    public int Pay { get; private set; }

    /// <summary>
    /// Gets what the last stop paid.
    /// </summary>
    public int LastPay { get; private set; }

    public static bool IsAtStop(JobStop stop, Car car)
    {
        return Vector2.Distance(stop.Position, car.Position) < Reach;
    }

    /// <summary>
    /// Follows the car, and tells if a stop is done.
    /// </summary>
    public bool Update(Car car, float hit, float elapsed)
    {
        if (Next is not { } stop)
        {
            return false;
        }

        if (Kind == JobKind.Delivery)
        {
            TimeLeft -= elapsed;
            if (TimeLeft <= 0)
            {
                (TimeLeft, IsOver) = (0, true);
                return false;
            }
        }

        if (HasPassenger)
        {
            var strain = MathF.Max(0, car.Lean.Length() - SoftLimit) * 0.045f * elapsed;
            Comfort = MathF.Max(0, Comfort - strain - (hit > 1 ? MathF.Min(0.3f, hit * 0.04f) : 0));
        }

        if (!IsAtStop(stop, car) || MathF.Abs(car.Speed) > 0.6f)
        {
            _stopTime = 0;
            return false;
        }

        _stopTime += elapsed;
        // needs no wait for a parcel, because the clock runs
        if (_stopTime < (Kind == JobKind.Taxi ? StopTime : 0.3f))
        {
            return false;
        }

        Finish(stop);
        return true;
    }

    /// <summary>
    /// Stops the work early. What is done stays paid.
    /// </summary>
    public void End()
    {
        IsOver = true;
    }

    private void Finish(JobStop stop)
    {
        LastPay = Kind == JobKind.Delivery ? 180 + (int)(MathF.Min(TimeLeft, 25) * 8)
            : stop.IsPickup ? 0
            // pays the way, and as much again for a perfect ride
            : (int)(stop.Distance * 0.6f * (1 + (Comfort * Comfort)));
        Pay += LastPay;
        Done++;
        (_stopTime, IsOver) = (0, Done == _stops.Count);
        if (!IsOver)
        {
            Comfort = 1;
            // keeps a part of the time that was saved
            TimeLeft = (TimeLeft * 0.5f) + 7 + (_stops[Done].Distance / ParcelPace);
        }
    }

    private static JobStop FindStop(Random random, Vector2 from, float shortest, float longest, Passenger? passenger, bool isPickup)
    {
        while (true)
        {
            var road = Streets.All[random.Next(Streets.All.Count)];
            var index = random.Next(4, road.Points.Count - 4);
            var place = road.Points[index];
            if (Vector2.Distance(place, from) > longest || Streets.FindAround(place).Any(other => other.Road != road && other.Distance < 26))
            {
                continue;
            }

            var way = new Navigator(place).GetWay(from).ToList();
            var distance = way.Zip(way.Skip(1), Vector2.Distance).Sum();
            if (distance < shortest || distance > longest)
            {
                continue;
            }

            // waits on the right side of the car that comes
            var forward = Vector2.Normalize(way[^1] - way[^2]);
            return new JobStop(place, place + (new Vector2(-forward.Y, forward.X) * (road.HalfWidth + 1.4f)), distance, passenger, isPickup);
        }
    }
}
