using System.Text.Json.Serialization;

namespace NightShift;

public enum Part
{
    Engine,
    Tyres,
    Brakes,
    Weight
}

/// <summary>
/// A car in the garage of the player.
/// </summary>
public sealed record OwnedCar
{
    public string Name { get; init; } = CarSpec.Pip.Name;

    public Tuning Tuning { get; init; } = new();

    public int Paint { get; init; }
}

/// <summary>
/// What the player owns and has done, which is also the saved game.
/// </summary>
public sealed record Profile
{
    public const int FirstCredits = 500;

    public int Credits { get; set; } = FirstCredits;

    public List<OwnedCar> Cars { get; init; } = [new()];

    public int Current { get; set; }

    public Dictionary<string, Medal> Medals { get; init; } = [];

    /// <summary>
    /// Gets the best place in each race.
    /// </summary>
    public Dictionary<string, int> Ranks { get; init; } = [];

    public Dictionary<string, float> Times { get; init; } = [];

    public Dictionary<string, List<GhostPoint>> Ghosts { get; init; } = [];

    /// <summary>
    /// Gets the best pay of each kind of work.
    /// </summary>
    public Dictionary<JobKind, int> Jobs { get; init; } = [];

    public bool HasAids { get; set; } = true;

    public bool HasLine { get; set; } = true;

    /// <summary>
    /// Gets the car that is used. A saved game can be changed by hand, so the number is not trusted.
    /// </summary>
    [JsonIgnore]
    public OwnedCar Car => Cars[Math.Clamp(Current, 0, Cars.Count - 1)];

    [JsonIgnore]
    public CarSetup Setup => new(CarSpec.Find(Car.Name), Car.Tuning);

    [JsonIgnore]
    public bool HasLicences => Challenge.All.Where(challenge => challenge.Kind == ChallengeKind.Licence).All(IsDone);

    /// <summary>
    /// Gets the first event that is not done yet, which the game shows as the next step.
    /// </summary>
    [JsonIgnore]
    public Challenge? Next => Challenge.All.FirstOrDefault(challenge => !IsDone(challenge) && IsOpen(challenge));

    public static int GetLevel(Tuning tuning, Part part)
    {
        return part switch { Part.Engine => tuning.Engine, Part.Tyres => tuning.Tyres, Part.Brakes => tuning.Brakes, _ => tuning.Weight };
    }

    public static Tuning Raise(Tuning tuning, Part part)
    {
        return part switch
        {
            Part.Engine => tuning with { Engine = tuning.Engine + 1 },
            Part.Tyres => tuning with { Tyres = tuning.Tyres + 1 },
            Part.Brakes => tuning with { Brakes = tuning.Brakes + 1 },
            _ => tuning with { Weight = tuning.Weight + 1 }
        };
    }

    public bool IsOpen(Challenge challenge)
    {
        return !challenge.NeedsLicences || HasLicences;
    }

    /// <summary>
    /// Tells if an event is won, or has a medal.
    /// </summary>
    public bool IsDone(Challenge challenge)
    {
        return challenge.Kind == ChallengeKind.Race
            ? Ranks.GetValueOrDefault(challenge.Id, 9) == 1
            : Medals.GetValueOrDefault(challenge.Id) != Medal.None;
    }

    /// <summary>
    /// Gets the price of the next level of a part, or nothing when it has the last one.
    /// </summary>
    public int? GetPrice(Part part)
    {
        var level = GetLevel(Car.Tuning, part);
        var price = part switch { Part.Engine => 900, Part.Tyres => 700, Part.Brakes => 450, _ => 600 };
        // costs more for a car that costs more
        var share = 1 + (CarSpec.Find(Car.Name).Price / 12_000f);
        return level >= Tuning.MaxLevel ? null : (int)MathF.Round(price * (level + 1) * share / 50) * 50;
    }

    public bool Upgrade(Part part)
    {
        if (GetPrice(part) is not { } price || price > Credits)
        {
            return false;
        }

        Credits -= price;
        Change(Car with { Tuning = Raise(Car.Tuning, part) });
        return true;
    }

    public void MoveGearing(int step)
    {
        Change(Car with { Tuning = Car.Tuning with { Gearing = Math.Clamp(Car.Tuning.Gearing + step, -Tuning.MaxGearing, Tuning.MaxGearing) } });
    }

    public void Paint(int paint)
    {
        Change(Car with { Paint = paint });
    }

    public bool Buy(CarSpec spec)
    {
        if (spec.Price > Credits || Cars.Any(car => car.Name == spec.Name))
        {
            return false;
        }

        Credits -= spec.Price;
        Cars.Add(new OwnedCar { Name = spec.Name, Paint = Cars.Count });
        Current = Cars.Count - 1;
        return true;
    }

    /// <summary>
    /// Keeps the result of an event, and gives the credits that it brings.
    /// </summary>
    public int Settle(Session session)
    {
        if (session.State != SessionState.Finished)
        {
            return 0;
        }

        var id = session.Challenge.Id;
        var reward = session.Reward;
        if (session.Challenge.Kind == ChallengeKind.Race)
        {
            // pays a won race again, but less, so that a missing part is never far away
            reward = IsDone(session.Challenge) ? reward / 2 : reward;
            Ranks[id] = Math.Min(Ranks.GetValueOrDefault(id, 9), session.Rank);
        }
        else
        {
            // pays only the step to a better medal
            var known = Medals.GetValueOrDefault(id);
            reward = Math.Max(0, reward - GetPaid(session.Challenge.Prize, known));
            Medals[id] = session.Medal > known ? session.Medal : known;
            var time = session.Player.FinishTime!.Value;
            if (time < Times.GetValueOrDefault(id, float.PositiveInfinity))
            {
                Times[id] = time;
                Ghosts[id] = [.. session.Trace];
            }
        }

        Credits += reward;
        return reward;
    }

    /// <summary>
    /// Pays the work, and tells if it is the best evening so far.
    /// </summary>
    public bool Settle(Job job)
    {
        Credits += job.Pay;
        var isBest = job.Pay > Jobs.GetValueOrDefault(job.Kind);
        if (isBest)
        {
            Jobs[job.Kind] = job.Pay;
        }

        return isBest;
    }

    private static int GetPaid(int prize, Medal medal)
    {
        return medal switch { Medal.Gold => prize, Medal.Silver => prize / 2, Medal.Bronze => prize / 4, _ => 0 };
    }

    private void Change(OwnedCar car)
    {
        Cars[Cars.IndexOf(Car)] = car;
    }
}
