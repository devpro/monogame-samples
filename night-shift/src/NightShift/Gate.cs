using Microsoft.Xna.Framework;

namespace NightShift;

/// <summary>
/// A place in the city where events start.
/// </summary>
public sealed record Gate(Vector2 Position, IReadOnlyList<Challenge> Challenges)
{
    public const float Reach = 11;

    public static readonly Vector2 Garage = new(-168, 60);

    /// <summary>
    /// Gets where the work starts.
    /// </summary>
    public static readonly IReadOnlyList<(JobKind Kind, Vector2 Position)> Stands = [(JobKind.Taxi, new Vector2(60, 60)), (JobKind.Delivery, new Vector2(-120, -120))];

    /// <summary>
    /// Gets the gates, where the events that start at the same point share one.
    /// </summary>
    public static readonly IReadOnlyList<Gate> All =
        [.. Challenge.All.GroupBy(challenge => challenge.Start).Select(group => new Gate(group.Key, [.. group]))];

    public static Gate Find(Challenge challenge)
    {
        return All.First(gate => gate.Challenges.Contains(challenge));
    }
}

/// <summary>
/// A closed side street during an event.
/// </summary>
public readonly record struct Barrier(Vector2 From, Vector2 To)
{
    /// <summary>
    /// Finds where another street leaves the way of an event, because a driver must see the wall that is there.
    /// </summary>
    public static IReadOnlyList<Barrier> FindAll(Route route)
    {
        const float edge = Route.HalfWidth + Streets.Pavement;
        var barriers = new List<Barrier>();
        for (var i = 0; i < (route.IsClosed ? route.Count : route.Count - 1); i++)
        {
            foreach (var side in new[] { edge, -edge })
            {
                var (from, to) = (route.GetCenter(i) + (route.GetRight(i) * side), route.GetCenter(i + 1) + (route.GetRight(i + 1) * side));
                if (Streets.GetExcess((from + to) / 2) < 2)
                {
                    barriers.Add(new Barrier(from, to));
                }
            }
        }

        return barriers;
    }
}
