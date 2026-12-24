using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// One car of a race, with its place on the circuit.
/// </summary>
/// <param name="pace">The part of the possible speed that its driver uses. The player has none.</param>
public sealed class Racer(string name, Car car, Circuit circuit, float pace)
{
    public string Name => name;

    public Car Car => car;

    public Circuit Circuit => circuit;

    public float Pace => pace;

    /// <summary>
    /// Gets or sets the place on the circuit, which goes on after each lap.
    /// </summary>
    public float Progress { get; set; }

    /// <summary>
    /// Gets the time at the end of the race, or null on the way.
    /// </summary>
    public float? FinishTime { get; internal set; }

    /// <summary>
    /// Gets or sets how far the driver stays from the fast line, to pass another car. It is positive on the right.
    /// </summary>
    internal float Aside { get; set; }

    internal float StandingTime { get; set; }
}

/// <summary>
/// Runs a race: the countdown, the rivals, the touches between the cars and the order. The first racer is the player.
/// </summary>
public sealed class Race
{
    public const float CountdownTime = 4;

    // is the room between the middles of two cars side by side, with a little air
    private const float SideRoom = 2.8f;
    private const float WallRoom = 1.9f;

    private readonly Racer[] _racers;

    public Race(IReadOnlyList<Racer> racers, int laps)
    {
        (_racers, Laps) = ([.. racers], laps);
        // puts the player at the back, so that there is somebody to pass
        foreach (var (slot, racer) in _racers.Skip(1).Append(_racers[0]).Index())
        {
            var index = -4 - (slot * 3);
            var side = slot % 2 == 0 ? -3f : 3f;
            racer.Car.Place(racer.Circuit.GetCenter(index) + (racer.Circuit.GetRight(index) * side), Car.GetHeading(racer.Circuit.GetForward(index)));
            racer.Progress = index;
            racer.Aside = side - racer.Circuit.GetSide(racer.Circuit.GetLine(index), index);
        }
    }

    public IReadOnlyList<Racer> Racers => _racers;

    public Racer Player => _racers[0];

    public int Laps { get; }

    /// <summary>
    /// Gets the time before the start, which is zero during the race.
    /// </summary>
    public float Countdown { get; private set; } = CountdownTime;

    public float Time { get; private set; }

    /// <summary>
    /// Gets the cars from the first to the last.
    /// </summary>
    public IReadOnlyList<Racer> Order => [.. _racers.OrderBy(racer => racer.FinishTime ?? float.MaxValue).ThenByDescending(racer => racer.Progress)];

    public int GetPlace(Racer racer)
    {
        return Order.Index().First(entry => entry.Item == racer).Index + 1;
    }

    public int GetLap(Racer racer)
    {
        return Math.Clamp((int)MathF.Floor(racer.Progress / racer.Circuit.Count) + 1, 1, Laps);
    }

    public void Update(Pedals pedals, float elapsed)
    {
        if (Countdown > 0)
        {
            Countdown = MathF.Max(0, Countdown - elapsed);
            return;
        }

        Time += elapsed;
        // decides for everybody first, so that no driver knows more than another
        var choices = _racers.Select(racer => racer == Player && racer.FinishTime is null ? pedals : Think(racer, elapsed)).ToArray();
        foreach (var (racer, choice) in _racers.Zip(choices))
        {
            Contact.Move(racer.Car, choice, racer.Circuit, racer.Progress, elapsed);
        }

        for (var i = 0; i < _racers.Length; i++)
        {
            for (var j = i + 1; j < _racers.Length; j++)
            {
                Contact.Collide(_racers[i].Car, _racers[j].Car);
            }
        }

        foreach (var racer in _racers)
        {
            racer.Progress = racer.Circuit.FindProgress(racer.Car.Position, racer.Progress);
            var excess = racer.Progress - (Laps * racer.Circuit.Count);
            if (racer.FinishTime is null && excess >= 0)
            {
                // finds the moment on the line itself, because two cars can pass it in the same step
                racer.FinishTime = Time - MathF.Min(elapsed, excess * Circuit.Spacing / MathF.Max(racer.Car.Speed, 1));
            }

            if (racer != Player)
            {
                racer.Car.LastHit = 0;
                racer.StandingTime = MathF.Abs(racer.Car.Speed) < 1.5f ? racer.StandingTime + elapsed : 0;
                if (racer.StandingTime > 2.5f)
                {
                    PutBack(racer);
                }
            }
        }
    }

    /// <summary>
    /// Puts a car back on the road, where no other car stands.
    /// </summary>
    public void PutBack(Racer racer)
    {
        var index = (int)MathF.Round(racer.Progress);
        var (center, right) = (racer.Circuit.GetCenter(index), racer.Circuit.GetRight(index));
        var place = new[] { 0, 3f, -3f }.Select(side => center + (right * side))
            .MaxBy(spot => MathF.Min(6, _racers.Where(other => other != racer).Min(other => Vector2.Distance(other.Car.Position, spot))));
        racer.Car.Place(place, Car.GetHeading(racer.Circuit.GetForward(index)));
        (racer.StandingTime, racer.Aside) = (0, 0);
    }

    /// <summary>
    /// Drives a rival: it follows the fast line, and leaves it to pass a slower car.
    /// </summary>
    private Pedals Think(Racer racer, float elapsed)
    {
        var (car, circuit) = (racer.Car, racer.Circuit);
        var index = (int)MathF.Round(racer.Progress);
        var side = circuit.GetSide(car.Position, racer.Progress);
        var limit = circuit.GetHalfWidth(index) - WallRoom;
        var (wished, highest) = (0f, float.MaxValue);
        var near = _racers.Where(other => other != racer)
            .Select(other => (Racer: other, Gap: MathF.IEEERemainder(other.Progress - racer.Progress, circuit.Count) * Circuit.Spacing))
            .Where(other => other.Gap > -5.5f && other.Gap < 9 + MathF.Max(0, (car.Speed - other.Racer.Car.Speed) * 2.2f))
            .OrderBy(other => MathF.Abs(other.Gap)).FirstOrDefault();
        if (near.Racer is { } blocker)
        {
            var its = circuit.GetSide(blocker.Car.Position, blocker.Progress);
            // takes the nearest side with enough room
            var target = new[] { its - SideRoom, its + SideRoom }.Where(way => MathF.Abs(way) <= limit).DefaultIfEmpty(side).MinBy(way => MathF.Abs(way - side));
            wished = target - circuit.GetSide(circuit.GetLine(index), index);
            if (near.Gap > 0 && MathF.Abs(side - its) < 2.1f)
            {
                highest = blocker.Car.Speed + (MathF.Max(0, near.Gap - 5.5f) * 0.9f);
            }
        }

        var pace = elapsed * (near.Racer is null ? 1.5f : 4);
        racer.Aside += MathHelper.Clamp(wished - racer.Aside, -pace, pace);
        // lets the player come back a little after a mistake
        var ease = racer != Player && (racer.Progress - Player.Progress) * Circuit.Spacing > 90 ? 0.96f : 1;
        var effort = racer.FinishTime is null && racer.Pace > 0 ? racer.Pace * ease : 0.6f;
        var pedals = Driver.Drive(car, circuit, racer.Progress, effort * (1 - (0.012f * MathF.Abs(racer.Aside))), racer.Aside);
        pedals = pedals with { Throttle = pedals.Throttle * MathF.Min(1, effort * 1.04f) };
        return car.Speed > highest ? pedals with { Throttle = 0, Brake = MathF.Max(pedals.Brake, MathHelper.Clamp((car.Speed - highest) / 5, 0, 0.9f)) } : pedals;
    }
}
