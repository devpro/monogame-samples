using Microsoft.Xna.Framework;

namespace CarRace;

public sealed class Racer(string name, Car car, float boldness)
{
    public string Name { get; } = name;

    public Car Car { get; } = car;

    /// <summary>
    /// Gets the part of the corner speed that an automatic driver dares to use.
    /// </summary>
    public float Boldness { get; } = boldness;

    public LapCounter Counter { get; } = new();

    public float LapTime { get; set; }

    public float? BestLap { get; set; }

    public float? FinishTime { get; set; }
}

/// <summary>
/// Holds the rules: the first car is the one of the player, and the others follow the road by themselves.
/// </summary>
public sealed class Race
{
    public const int Laps = 3;

    private const float CarRadius = 1.6f;

    // slows the cars that lead by this part of a lap or more, so that the race stays open
    private const float WideLead = 0.25f;
    private const float LeadHandicap = 0.12f;

    private readonly RacingLine _line;
    private readonly float[] _lanes;

    public Race(Random random)
    {
        _line = new RacingLine(Track);
        (string Name, Color Color, float Power, float Boldness)[] entries =
        [
            ("Player", Color.Red, 1, 1), ("Purple", Color.MediumPurple, 1, 1.08f), ("Yellow", Color.Gold, 1, 1.02f), ("Green", Color.LimeGreen, 0.99f, 0.96f)
        ];
        Racers =
        [
            .. entries.Select((entry, i) =>
            {
                // puts the player last on the grid
                var index = 4 + ((entries.Length - 1 - i) * 2);
                var side = i % 2 == 0 ? 3 : -3;
                var position = Track[index] + (Track.GetRight(index) * side);
                return new Racer(entry.Name, new Car(entry.Color, position, Car.GetHeading(Track.GetDirection(index)), entry.Power), entry.Boldness);
            })
        ];
        _lanes = [.. Racers.Select(_ => (random.NextSingle() * 1.6f) - 0.8f)];
    }

    public Track Track { get; } = new();

    public IReadOnlyList<Racer> Racers { get; }

    public Racer Player => Racers[0];

    public float Countdown { get; private set; } = 3;

    public float Time { get; private set; }

    /// <summary>
    /// Gets the force of the last hit on the car of the player, for the sound.
    /// </summary>
    public float PlayerImpact { get; private set; }

    public bool IsFinished => Player.FinishTime is not null;

    public int PlayerRank => Rank().ToList().IndexOf(Player) + 1;

    public IEnumerable<Racer> Rank()
    {
        return Racers.OrderBy(racer => racer.FinishTime ?? float.MaxValue).ThenByDescending(racer => racer.Counter.Progress);
    }

    public void Update(Controls player, float elapsed)
    {
        if (Countdown > 0)
        {
            Countdown -= elapsed;
            return;
        }

        Time += elapsed;
        for (var i = 0; i < Racers.Count; i++)
        {
            var racer = Racers[i];
            var isAutomatic = i > 0 || racer.FinishTime is not null;
            Drive(racer, isAutomatic ? Steer(racer, _lanes[i]) : player, elapsed);
        }

        Separate();
    }

    private void Drive(Racer racer, Controls controls, float elapsed)
    {
        var car = racer.Car;
        car.Update(controls, Track.GetDistance(car.Position) < Track.HalfWidth, elapsed);
        racer.LapTime += elapsed;
        var laps = racer.Counter.Laps;
        racer.Counter.Update(Track.FindNearest(car.Position) / (float)Track.Count);
        if (racer.Counter.Laps == laps)
        {
            return;
        }

        racer.BestLap = MathF.Min(racer.BestLap ?? float.MaxValue, racer.LapTime);
        racer.LapTime = 0;
        if (racer.Counter.Laps == Laps)
        {
            racer.FinishTime = Time;
        }
    }

    private Controls Steer(Racer racer, float lane)
    {
        var car = racer.Car;
        var nearest = Track.FindNearest(car.Position);
        var target = nearest + 2 + (int)(car.Speed / 9);
        var aim = _line.GetPoint(target) + (Track.GetRight(target) * lane) - car.Position;
        var turn = MathHelper.WrapAngle(car.Heading - Car.GetHeading(aim));
        var speed = _line.GetSpeed(nearest + 1) * racer.Boldness * (1 - GetHandicap(racer));
        return new Controls(car.Speed > speed + 1 ? -1 : car.Speed > speed ? 0 : 1, turn * 4);
    }

    private float GetHandicap(Racer racer)
    {
        var lead = racer.Counter.Progress - Player.Counter.Progress;
        return Player.FinishTime is null ? LeadHandicap * MathHelper.Clamp(lead / WideLead, 0, 1) : 0;
    }

    private void Separate()
    {
        PlayerImpact = 0;
        for (var i = 0; i < Racers.Count; i++)
        {
            for (var j = i + 1; j < Racers.Count; j++)
            {
                var (a, b) = (Racers[i].Car, Racers[j].Car);
                var offset = b.Position - a.Position;
                var distance = offset.Length();
                if (distance is 0 or >= CarRadius * 2)
                {
                    continue;
                }

                var normal = offset / distance;
                var push = normal * ((CarRadius * 2) - distance) / 2;
                a.Position -= push;
                b.Position += push;
                var impact = Vector2.Dot(a.Velocity - b.Velocity, normal);
                if (impact > 0)
                {
                    PlayerImpact = i == 0 ? MathF.Max(PlayerImpact, impact) : PlayerImpact;
                    a.Velocity -= normal * impact * 0.6f;
                    b.Velocity += normal * impact * 0.6f;
                }
            }
        }
    }
}
