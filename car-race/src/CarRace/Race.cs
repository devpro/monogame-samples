using Microsoft.Xna.Framework;

namespace CarRace;

public sealed class Racer(string name, Car car)
{
    public string Name { get; } = name;

    public Car Car { get; } = car;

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

    private readonly float[] _lanes;

    public Race(Random random)
    {
        (string Name, Color Color, float Power)[] entries =
        [
            ("Player", Color.Red, 1), ("Blue", Color.DodgerBlue, 0.97f), ("Yellow", Color.Gold, 0.93f), ("White", Color.WhiteSmoke, 0.89f)
        ];
        Racers =
        [
            .. entries.Select((entry, i) =>
            {
                // puts the player last on the grid
                var index = 4 + ((entries.Length - 1 - i) * 2);
                var side = i % 2 == 0 ? 3 : -3;
                var position = Track[index] + (Track.GetRight(index) * side);
                return new Racer(entry.Name, new Car(entry.Color, position, Car.GetHeading(Track.GetDirection(index)), entry.Power));
            })
        ];
        _lanes = [.. Racers.Select(_ => (random.NextSingle() * 4) - 2)];
    }

    public Track Track { get; } = new();

    public IReadOnlyList<Racer> Racers { get; }

    public Racer Player => Racers[0];

    public float Countdown { get; private set; } = 3;

    public float Time { get; private set; }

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
            Drive(racer, isAutomatic ? Steer(racer.Car, _lanes[i]) : player, elapsed);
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

    private Controls Steer(Car car, float lane)
    {
        var nearest = Track.FindNearest(car.Position);
        var target = nearest + 3 + (int)(car.Speed / 10);
        var aim = Track[target] + (Track.GetRight(target) * lane) - car.Position;
        var turn = MathHelper.WrapAngle(car.Heading - Car.GetHeading(aim));
        // looks further than the aim, because a car needs time to brake before a corner
        var bend = 0f;
        for (var i = nearest + 2; i < nearest + 6 + (int)(car.Speed / 3); i++)
        {
            var angle = Car.GetHeading(Track.GetDirection(i + 4)) - Car.GetHeading(Track.GetDirection(i));
            bend = MathF.Max(bend, MathF.Abs(MathHelper.WrapAngle(angle)));
        }

        var speed = MathHelper.Lerp(Car.RoadSpeed + 5, 13, MathHelper.Clamp(bend / 0.7f, 0, 1));
        return new Controls(car.Speed > speed ? -0.6f : 1, turn * 4);
    }

    private void Separate()
    {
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
                    a.Velocity -= normal * impact * 0.6f;
                    b.Velocity += normal * impact * 0.6f;
                }
            }
        }
    }
}
