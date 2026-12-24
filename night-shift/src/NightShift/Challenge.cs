using Microsoft.Xna.Framework;

namespace NightShift;

public enum ChallengeKind
{
    Licence,
    Race,
    TimeTrial
}

public enum Medal
{
    None,
    Bronze,
    Silver,
    Gold
}

/// <summary>
/// Another car in a race.
/// </summary>
public sealed record Rival(string Name, CarSpec Spec, Tuning Tuning, float Skill, Color Paint);

/// <summary>
/// An event of the city.
/// </summary>
/// <param name="Id">The name in the saved game, which never changes.</param>
/// <param name="Title">The name on the screen.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Route">Its way.</param>
/// <param name="Laps">The number of laps, or 1 on an open way.</param>
/// <param name="Hint">What to do, in one sentence.</param>
/// <param name="Prize">The credits of the first place, or of a gold medal.</param>
/// <param name="Times">The times of the bronze, silver and gold medals. A race has none.</param>
/// <param name="Rivals">The other cars.</param>
/// <param name="Loan">The car that everybody drives in a licence.</param>
/// <param name="StopLength">The length of the box at the end where the car must stop, or 0.</param>
/// <param name="NeedsLicences">Tells if the three licences come first.</param>
public sealed record Challenge(
    string Id, string Title, ChallengeKind Kind, Route Route, int Laps, string Hint, int Prize, float[] Times, IReadOnlyList<Rival> Rivals,
    CarSpec? Loan = null, float StopLength = 0, bool NeedsLicences = false)
{
    private static readonly Color s_teal = new(46, 128, 122);
    private static readonly Color s_plum = new(120, 70, 130);
    private static readonly Color s_sand = new(196, 160, 104);

    public static readonly IReadOnlyList<Challenge> All =
    [
        new("licence-stop", "Licence 1: the brakes", ChallengeKind.Licence, new Route([new(-380, 60), new(-110, 60)], false), 1,
            "Full throttle, then stop inside the box", 600, [18.5f, 16.5f, 15.3f], [], CarSpec.Pip, 12),
        new("licence-corner", "Licence 2: the corners", ChallengeKind.Licence, new Route([new(-215, 180), new(0, 180), new(0, 60), new(200, 60)], false), 1,
            "Brake straight, then turn, then push", 800, [35, 31, 28.5f], [], CarSpec.Pip),
        new("licence-harbour", "Licence 3: the harbour", ChallengeKind.Licence,
            new Route(Streets.Follow(Streets.Ring, new Vector2(-405, 220), new Vector2(432, 40)), false), 1,
            "A fast road, and a quicker car", 1200, [39, 35, 32.5f], [], CarSpec.Marlow),
        new("race-old-town", "Old Town", ChallengeKind.Race,
            new Route([new(0, -60), new(120, -60), new(120, 60), new(240, 60), new(240, 180), new(-120, 180), new(-120, -60)], true), 3,
            "Right angles between the old houses", 2500, [],
            [
                new("Ines", CarSpec.Pip, new Tuning { Engine = 1 }, 0.6f, s_teal), new("Bruno", CarSpec.Pip, new Tuning(), 0.58f, s_sand),
                new("Odile", CarSpec.Pip, new Tuning(), 0.5f, s_plum)
            ]),
        new("race-park", "Park and Harbour", ChallengeKind.Race,
            new Route([new(0, 100), new(0, 338), .. Streets.Follow(Streets.Ring, new Vector2(20, 338), new Vector2(0, -368)).Skip(3).SkipLast(3), new(0, -368)], true), 2,
            "A long street, then the trees and the sea", 4500, [],
            [
                new("Ines", CarSpec.Marlow, new Tuning(), 0.62f, s_teal), new("Karim", CarSpec.Pip, new Tuning { Engine = 3, Tyres = 3 }, 0.66f, s_sand),
                new("Odile", CarSpec.Pip, new Tuning { Engine = 2, Tyres = 1 }, 0.6f, s_plum)
            ]),
        new("race-ring", "Night Ring", ChallengeKind.Race, new Route(Streets.Ring.Points, true), 2,
            "Three kilometers, at full speed", 9000, [],
            [
                new("Vera", CarSpec.Tundra, new Tuning { Tyres = 1 }, 0.62f, s_plum), new("Ines", CarSpec.Marlow, new Tuning { Engine = 2, Tyres = 2 }, 0.68f, s_teal),
                new("Karim", CarSpec.Marlow, new Tuning { Engine = 1, Tyres = 1 }, 0.62f, s_sand)
            ], NeedsLicences: true),
        new("time-old-town", "Old Town, alone", ChallengeKind.TimeTrial,
            new Route([new(0, -60), new(120, -60), new(120, 60), new(240, 60), new(240, 180), new(-120, 180), new(-120, -60)], true), 1,
            "One lap against the clock and your ghost", 1200, [66, 59, 54], []),
        new("time-ring", "Night Ring, alone", ChallengeKind.TimeTrial, new Route(Streets.Ring.Points, true), 1,
            "One lap against the clock and your ghost", 2500, [100, 88, 80], [])
    ];

    /// <summary>
    /// Gets where the event waits in the city.
    /// </summary>
    public Vector2 Start => Route.GetCenter(0);

    public Medal GetMedal(float time)
    {
        return time <= Times[2] ? Medal.Gold : time <= Times[1] ? Medal.Silver : time <= Times[0] ? Medal.Bronze : Medal.None;
    }
}
