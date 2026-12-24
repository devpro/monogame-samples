using Microsoft.Xna.Framework;

namespace NightShift;

/// <summary>
/// What a traffic light shows.
/// </summary>
public enum Signal
{
    Go,
    Slow,
    Stop
}

/// <summary>
/// A road that passes a crossing, or ends there.
/// </summary>
public readonly record struct Arm(Road Road, int Index)
{
    public bool CanLeave(int direction)
    {
        return Road.IsClosed || (direction > 0 ? Index < Road.Points.Count - 3 : Index > 2);
    }

    public bool IsEnd => !CanLeave(1) || !CanLeave(-1);

    public Vector2 GetForward(int direction)
    {
        return Road.GetForward(Index) * direction;
    }
}

/// <summary>
/// The place where two roads meet. The lights let one road go, then the other.
/// </summary>
public sealed record Crossing(Arm First, Arm Second)
{
    private const float GoTime = 7;
    private const float SlowTime = 1.6f;

    // empties the crossing before the other road goes
    private const float HalfCycle = 10;

    public static readonly IReadOnlyList<Crossing> All = FindAll();

    private static readonly ILookup<Road, Crossing> s_byRoad =
        All.SelectMany(crossing => new[] { (crossing.First.Road, crossing), (crossing.Second.Road, crossing) }).ToLookup(item => item.Road, item => item.crossing);

    public Vector2 Position => First.Road.Points[First.Index];

    /// <summary>
    /// Gets if there are lights. A corner where two roads end needs none, because each lane has its own way.
    /// </summary>
    public bool HasLights => !First.IsEnd || !Second.IsEnd;

    public Arm GetArm(Road road)
    {
        return First.Road == road ? First : Second;
    }

    public Signal GetSignal(Road road, float time)
    {
        if (!HasLights)
        {
            return Signal.Go;
        }

        // starts each crossing at its own moment, so that the city does not stop all at once
        var shift = MathF.Abs((Position.X * 0.13f) + (Position.Y * 0.07f)) + (First.Road == road ? 0 : HalfCycle);
        var place = (time + shift) % (HalfCycle * 2);
        return place < GoTime ? Signal.Go : place < GoTime + SlowTime ? Signal.Slow : Signal.Stop;
    }

    /// <summary>
    /// Finds the next crossing along a road.
    /// </summary>
    public static Crossing? FindNext(Road road, int index, int direction)
    {
        Crossing? best = null;
        var least = int.MaxValue;
        foreach (var crossing in s_byRoad[road])
        {
            var steps = (crossing.GetArm(road).Index - index) * direction;
            steps = road.IsClosed ? ((steps % road.Points.Count) + road.Points.Count) % road.Points.Count : steps;
            if (steps > 0 && steps < least)
            {
                (best, least) = (crossing, steps);
            }
        }

        return best;
    }

    private static int FindNearest(Road road, Vector2 position)
    {
        return Enumerable.Range(0, road.Points.Count).MinBy(index => Vector2.DistanceSquared(road.Points[index], position));
    }

    private static List<Crossing> FindAll()
    {
        const float reach = 4.6f;
        var crossings = new List<Crossing>();
        for (var i = 0; i < Streets.All.Count; i++)
        {
            for (var j = i + 1; j < Streets.All.Count; j++)
            {
                var (first, second) = (Streets.All[i], Streets.All[j]);
                var places = Enumerable.Range(0, second.Points.Count)
                    .Select(index => (Index: index, Nearest: FindNearest(first, second.Points[index])))
                    .Where(place => Vector2.Distance(first.Points[place.Nearest], second.Points[place.Index]) < reach)
                    .OrderBy(place => Vector2.Distance(first.Points[place.Nearest], second.Points[place.Index]));
                foreach (var (index, nearest) in places)
                {
                    if (!crossings.Any(crossing => Vector2.Distance(crossing.Position, first.Points[nearest]) < 30))
                    {
                        crossings.Add(new Crossing(new Arm(first, nearest), new Arm(second, index)));
                    }
                }
            }
        }

        return crossings;
    }
}
