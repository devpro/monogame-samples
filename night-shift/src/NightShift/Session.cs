using Microsoft.Xna.Framework;

namespace NightShift;

public enum SessionState
{
    Countdown,
    Running,
    Finished,
    Failed
}

/// <summary>
/// One place of a ghost: the best lap, ten times a second.
/// </summary>
public readonly record struct GhostPoint(float X, float Y, float Heading);

/// <summary>
/// A car in an event, with how far it is on the way, counted in points of the route from the first start.
/// </summary>
public sealed class Racer(string name, Car car, Driver? driver, Color paint)
{
    public string Name { get; } = name;

    public Car Car { get; } = car;

    public Driver? Driver { get; } = driver;

    public Color Paint { get; } = paint;

    public float Progress { get; internal set; }

    public float? FinishTime { get; internal set; }

    internal float LapStart { get; set; }

    public float BestLap { get; internal set; } = float.PositiveInfinity;
}

/// <summary>
/// Runs an event, from the countdown to the result.
/// </summary>
public sealed class Session
{
    public const float CountdownTime = 3;

    private const float GhostStep = 0.1f;
    private const float SlowRadius = 26;

    // counts in points of the route
    private const float LongLead = 50;

    private readonly List<Racer> _racers = [];
    private readonly List<GhostPoint> _trace = [];
    private float _wait = CountdownTime;

    public Session(Challenge challenge, CarSetup setup, Color paint, bool hasAids)
    {
        Challenge = challenge;
        for (var i = 0; i < challenge.Rivals.Count; i++)
        {
            var rival = challenge.Rivals[i];
            var rivalSetup = new CarSetup(rival.Spec, rival.Tuning);
            Add(rival.Name, rivalSetup, new Driver(challenge.Route, rivalSetup, rival.Skill), rival.Paint, i);
        }

        var own = challenge.Loan is null ? setup : new CarSetup(challenge.Loan, new Tuning());
        Player = Add("You", own, null, paint, challenge.Rivals.Count);
        Player.Car.HasAids = hasAids;
        Plan = new SpeedPlan(challenge.Route, own, 0.92f);
    }

    public Challenge Challenge { get; }

    public IReadOnlyList<Racer> Racers => _racers;

    public Racer Player { get; }

    /// <summary>
    /// Gets the speeds of a good driver in the car of the player, for the colors of the line on the road.
    /// </summary>
    public SpeedPlan Plan { get; }

    public SessionState State { get; private set; }

    /// <summary>
    /// Gets the time before the start, then zero.
    /// </summary>
    public float Wait => MathF.Max(0, _wait);

    public float Time { get; private set; }

    public string? Failure { get; private set; }

    public IReadOnlyList<GhostPoint> Trace => _trace;

    public int Lap => Math.Clamp((int)MathF.Floor(Player.Progress / Challenge.Route.Count) + 1, 1, Challenge.Laps);

    /// <summary>
    /// Gets where the player must be to finish, in points of the route.
    /// </summary>
    public float Goal => Challenge.Route.IsClosed ? Challenge.Laps * Challenge.Route.Count : Challenge.Route.Count - 1;

    public int Rank => 1 + _racers.Count(other => other != Player && IsAhead(other, Player));

    public Medal Medal => State == SessionState.Finished && Challenge.Times.Length > 0 ? Challenge.GetMedal(Player.FinishTime!.Value) : Medal.None;

    /// <summary>
    /// Gets the credits of the result.
    /// </summary>
    public int Reward => State != SessionState.Finished ? 0
        : Challenge.Kind == ChallengeKind.Race ? Rank switch { 1 => Challenge.Prize, 2 => Challenge.Prize / 2, 3 => Challenge.Prize / 4, _ => Challenge.Prize / 10 }
        : Medal switch { Medal.Gold => Challenge.Prize, Medal.Silver => Challenge.Prize / 2, Medal.Bronze => Challenge.Prize / 4, _ => 0 };

    public void Update(Pedals pedals, float elapsed)
    {
        if (_wait > 0)
        {
            _wait -= elapsed;
            State = _wait > 0 ? SessionState.Countdown : SessionState.Running;
            return;
        }

        var isRunning = State == SessionState.Running;
        Time += isRunning ? elapsed : 0;
        foreach (var racer in _racers)
        {
            if (racer.Driver is not null)
            {
                // waits a little when far ahead, because a race alone is no race
                racer.Driver.Pace = 1 - (0.1f * MathHelper.Clamp((racer.Progress - Player.Progress) / LongLead, 0, 1));
            }

            var orders = racer.Driver is { } driver ? driver.Drive(racer.Car, racer.Progress, GetOthers(racer), elapsed)
                : isRunning ? pedals : new Pedals(0, racer.Car.Speed > 0.5f ? 0.6f : 0, pedals.Steering);
            if (racer.Driver is not null && racer.FinishTime is not null)
            {
                orders = orders with { Throttle = MathF.Min(orders.Throttle, 0.3f) };
            }

            racer.Car.Shelter = FindShelter(racer);
            Contact.Move(racer.Car, orders, elapsed);
            KeepOnRoute(racer);
        }

        Contact.Separate([.. _racers.Select(racer => racer.Car)]);
        foreach (var racer in _racers)
        {
            Follow(racer);
        }

        if (isRunning)
        {
            Record();
            Judge();
        }
    }

    /// <summary>
    /// Puts the player back on the way, with the nose ahead.
    /// </summary>
    public void Rescue()
    {
        var index = (int)MathF.Round(Player.Progress);
        Player.Car.Place(Challenge.Route.GetAny(index), Car.GetHeading(Challenge.Route.GetAnyForward(index)));
    }

    /// <summary>
    /// Gets the racers from the first to the last.
    /// </summary>
    public IReadOnlyList<Racer> GetRanking()
    {
        return [.. _racers.OrderBy(racer => racer.FinishTime ?? float.PositiveInfinity).ThenByDescending(racer => racer.Progress)];
    }

    private static bool IsAhead(Racer first, Racer second)
    {
        return (first.FinishTime, second.FinishTime) switch
        {
            ({ } one, { } other) => one < other,
            (not null, null) => true,
            (null, not null) => false,
            _ => first.Progress > second.Progress
        };
    }

    private Racer Add(string name, CarSetup setup, Driver? driver, Color paint, int row)
    {
        var route = Challenge.Route;
        var isAlone = Challenge.Rivals.Count == 0;
        // starts in two columns behind the line, and the player last
        var index = isAlone ? 0 : -3 - (row * 3);
        var side = isAlone ? 0 : row % 2 == 0 ? 2.6f : -2.6f;
        var forward = route.GetAnyForward(index);
        var car = new Car(setup, route.GetAny(index) + (new Vector2(-forward.Y, forward.X) * side), Car.GetHeading(forward));
        var racer = new Racer(name, car, driver, paint) { Progress = index };
        _racers.Add(racer);
        return racer;
    }

    private IEnumerable<Car> GetOthers(Racer racer)
    {
        return _racers.Where(other => other != racer).Select(other => other.Car);
    }

    /// <summary>
    /// Finds how much air a car ahead takes away, which helps to pass it.
    /// </summary>
    private float FindShelter(Racer racer)
    {
        return GetOthers(racer).Select(other =>
        {
            var offset = other.Position - racer.Car.Position;
            var ahead = Vector2.Dot(offset, racer.Car.Forward);
            var isBehind = ahead is > 3 and < SlowRadius && MathF.Abs(Vector2.Dot(offset, racer.Car.Right)) < 1.8f;
            return isBehind ? 1 - (ahead / SlowRadius) : 0;
        }).DefaultIfEmpty(0).Max();
    }

    /// <summary>
    /// Closes the streets that are not a part of the way.
    /// </summary>
    private void KeepOnRoute(Racer racer)
    {
        var route = Challenge.Route;
        var progress = route.FindProgress(racer.Car.Position, racer.Progress);
        var index = (int)MathF.Round(progress);
        var forward = route.GetAnyForward(index);
        var right = new Vector2(-forward.Y, forward.X);
        var side = Vector2.Dot(racer.Car.Position - route.GetAny(index), right);
        var excess = MathF.Abs(side) - Route.HalfWidth - Streets.Pavement + 0.5f;
        if (excess > 0)
        {
            Contact.Hit(racer.Car, -right * MathF.Sign(side) * excess);
        }
    }

    private void Follow(Racer racer)
    {
        var route = Challenge.Route;
        var lap = MathF.Floor(racer.Progress / route.Count);
        racer.Progress = route.FindProgress(racer.Car.Position, racer.Progress);
        if (route.IsClosed && MathF.Floor(racer.Progress / route.Count) > lap && lap >= 0 && racer.FinishTime is null)
        {
            racer.BestLap = MathF.Min(racer.BestLap, Time - racer.LapStart);
            racer.LapStart = Time;
        }

        if (Challenge.StopLength == 0 && racer.FinishTime is null && racer.Progress >= Goal)
        {
            racer.FinishTime = Time;
        }
    }

    private void Record()
    {
        if (Time >= _trace.Count * GhostStep)
        {
            _trace.Add(new GhostPoint(Player.Car.Position.X, Player.Car.Position.Y, Player.Car.Heading));
        }
    }

    private void Judge()
    {
        if (Challenge.StopLength > 0)
        {
            var left = (Goal - Player.Progress) * Route.Spacing;
            if (left < 0)
            {
                (State, Failure) = (SessionState.Failed, "The car went past the box");
            }
            else if (left < Challenge.StopLength && MathF.Abs(Player.Car.Speed) < 0.3f)
            {
                Player.FinishTime = Time;
            }
        }

        if (Player.FinishTime is not null)
        {
            State = SessionState.Finished;
        }
    }
}
