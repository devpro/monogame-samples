using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// The head of a traffic light with three lamps, one under the other.
/// </summary>
/// <param name="Top">The middle of the red lamp.</param>
/// <param name="Direction">The way of the cars that look at it.</param>
/// <param name="Crossing">The middle of the crossing.</param>
/// <param name="IsOnTrack">Tells if it hangs over the race, where it stays green.</param>
public sealed record Signal(Vector3 Top, Vector2 Direction, Vector2 Crossing, bool IsOnTrack);

/// <summary>
/// Steps all that moves in the city by itself: the traffic, the people and the boats.
/// </summary>
public sealed class CityLife
{
    private static readonly (string Name, int Cars, int People)[] s_amounts = [("Busy", 65, 130), ("Calm", 28, 50), ("Empty", 0, 0)];

    private readonly CityBuilder _city;
    private readonly Junction[] _junctions;
    private readonly (Traffic Traffic, Crowd Crowd) _open;
    private readonly (Traffic Traffic, Crowd Crowd) _race;
    private readonly ILookup<Point, ParkedCar> _parked;
    private readonly ILookup<Point, (Signal Signal, Junction Junction)> _signals;
    private readonly ILookup<Point, Vector2> _vents;
    private bool _isRace = true;

    public CityLife(CityBuilder city, Random random)
    {
        _city = city;
        _open = (new Traffic(city.OpenStreets, random), new Crowd(city.OpenPavements, random));
        _race = (new Traffic(city.RaceStreets, random), new Crowd(city.RacePavements, random));
        _junctions = [.. city.OpenStreets.Junctions];
        _parked = city.Parked.ToLookup(car => GetKey(car.Position));
        _signals = city.Signals.Select(signal => (signal, _junctions.MinBy(junction => Vector2.DistanceSquared(junction.Center, signal.Crossing))!)).ToLookup(signal => GetKey(signal.signal.Crossing));
        _vents = city.OpenStreets.Ways.Where((way, i) => i % 9 == 0 && way.Length > 50).Select(way => way.GetPlace(way.Length * 0.4f, way.GetOffset(way.OpenLanes[0]) - 1.6f)).ToLookup(GetKey);
        Boats = new Boats(city.Water);
    }

    /// <summary>
    /// Gets or sets how full the streets are, as a number of <see cref="AmountName"/>.
    /// </summary>
    public int Amount { get; set; }

    public static int AmountCount => s_amounts.Length;

    public Traffic Traffic => _isRace ? _race.Traffic : _open.Traffic;

    public Crowd Crowd => _isRace ? _race.Crowd : _open.Crowd;

    public Boats Boats { get; }

    public static string GetAmountName(int amount)
    {
        return s_amounts[amount].Name;
    }

    public float GetHeight(Vector2 place)
    {
        return _city.Pavement.GetHeight(place);
    }

    public LightColor GetLight(Signal signal, Junction junction)
    {
        return signal.IsOnTrack && _isRace ? LightColor.Green : TrafficLights.Get(junction, signal.Direction, Traffic.Time);
    }

    public IEnumerable<ParkedCar> FindParked(Vector2 center)
    {
        return Find(_parked, center);
    }

    public IEnumerable<(Signal Signal, Junction Junction)> FindSignals(Vector2 center)
    {
        return Find(_signals, center);
    }

    /// <summary>
    /// Finds the covers in the road from which steam comes, but none on the track, where it would hide the way.
    /// </summary>
    public IEnumerable<Vector2> FindVents(Vector2 center)
    {
        return Find(_vents, center).Where(vent => !_isRace || !_city.IsOnTrack(vent));
    }

    /// <param name="isRace">Tells if the walls of the race stand.</param>
    public void Start(Vector2 center, bool isRace)
    {
        _isRace = isRace;
        (Traffic.Count, Crowd.Count) = (s_amounts[Amount].Cars, s_amounts[Amount].People);
        Traffic.Start(center);
        Crowd.Start(center);
    }

    public void Update(Car player, float elapsed)
    {
        // lets the walls keep the player and the others apart
        var car = _isRace ? null : player;
        Traffic.Update(player.Position, car, elapsed, _city.Obstacles, _city.Pavement);
        Crowd.Update(player.Position, car, elapsed, _city.Obstacles);
        Boats.Update(elapsed);
    }

    // is the size of a square of the city, of which the nine around the player are looked at
    private const float CellSize = 130;

    private static Point GetKey(Vector2 place)
    {
        return new Point((int)MathF.Floor(place.X / CellSize), (int)MathF.Floor(place.Y / CellSize));
    }

    private static IEnumerable<T> Find<T>(ILookup<Point, T> cells, Vector2 center)
    {
        var middle = GetKey(center);
        for (var x = -1; x <= 1; x++)
        {
            for (var y = -1; y <= 1; y++)
            {
                foreach (var found in cells[middle + new Point(x, y)])
                {
                    yield return found;
                }
            }
        }
    }
}
