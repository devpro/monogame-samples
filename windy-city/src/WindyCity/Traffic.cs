using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Keeps the streets around the player full of cars. The city far away stays empty, because nobody sees it.
/// </summary>
public sealed class Traffic
{
    // puts new cars at least this far, where they are small and mostly behind a house
    private const float NearestBirth = 190;
    private const float FarthestBirth = 330;
    private const float Farthest = 380;

    private readonly StreetGraph _graph;
    private readonly Random _random;
    private readonly (Way Way, float Along, Vector2 Place)[] _spots;
    private readonly List<Vehicle> _vehicles = [];
    private readonly List<(Way Way, float Along, Vector2 Place)> _near = [];
    private Vector2 _nearCenter = new(float.MaxValue);
    private float _time;
    private int _born;

    public Traffic(StreetGraph graph, Random random)
    {
        (_graph, _random) = (graph, random);
        _spots =
        [
            .. graph.Ways.SelectMany(way => Enumerable.Range(0, (int)(way.Length / 14)).Select(i => (way, (i * 14) + 6f, way.GetPlace((i * 14) + 6, 0))))
        ];
    }

    /// <summary>
    /// Gets or sets how many cars drive around the player.
    /// </summary>
    public int Count { get; set; } = 55;

    public IReadOnlyList<Vehicle> Vehicles => _vehicles;

    public float Time => _time;

    /// <summary>
    /// Gets the cars that use their horn in this step.
    /// </summary>
    public IEnumerable<Vehicle> Horns => _vehicles.Where(vehicle => vehicle.IsHonking);

    /// <summary>
    /// Fills the streets at once, also close to the player.
    /// </summary>
    public void Start(Vector2 center)
    {
        _vehicles.Clear();
        FindNear(center);
        for (var i = 0; i < Count * 6 && _vehicles.Count < Count; i++)
        {
            TryAdd(center, 22);
        }
    }

    /// <param name="player">The car that the others see and touch, or null when the walls of a race keep them apart.</param>
    public void Update(Vector2 center, Car? player, float elapsed, Obstacles? obstacles = null, Pavement? pavement = null)
    {
        _time += elapsed;
        if (Vector2.DistanceSquared(center, _nearCenter) > 40 * 40)
        {
            FindNear(center);
        }

        _vehicles.RemoveAll(vehicle => Vector2.DistanceSquared(vehicle.Position, center) > (vehicle.IsBroken ? 150 * 150 : Farthest * Farthest));
        for (var i = 0; i < 4 && _vehicles.Count < Count; i++)
        {
            TryAdd(center, NearestBirth);
        }

        foreach (var vehicle in _vehicles)
        {
            vehicle.Update(_vehicles, player, _time, elapsed, obstacles, pavement);
        }

        if (player is not null)
        {
            Collide(player);
        }
    }

    private void Collide(Car player)
    {
        foreach (var vehicle in _vehicles)
        {
            var body = vehicle.Body;
            var before = (Hit: player.LastHit, Heading: body.Heading);
            (player.LastHit, body.LastHit) = (0, 0);
            Contact.Collide(player, body, vehicle.Kind.Reach);
            // lets a light touch pass, but not a car that is pushed
            if (body.LastHit > 0.4f)
            {
                vehicle.Strike();
            }

            player.LastHit = MathF.Max(player.LastHit, before.Hit);
        }

        for (var i = 0; i < _vehicles.Count; i++)
        {
            // pushes the next cars too, when a struck one slides into them
            if (_vehicles[i] is not { IsStruck: true, Speed: > 0.5f } struck)
            {
                continue;
            }

            foreach (var other in _vehicles.Where(other => other != struck && Vector2.DistanceSquared(other.Position, struck.Position) < 144))
            {
                other.Body.LastHit = 0;
                Contact.Collide(struck.Body, other.Body, other.Kind.Reach);
                if (other.Body.LastHit > 0.4f)
                {
                    other.Strike();
                }
            }
        }
    }

    private void FindNear(Vector2 center)
    {
        _nearCenter = center;
        _near.Clear();
        _near.AddRange(_spots.Where(spot => Vector2.DistanceSquared(spot.Place, center) < FarthestBirth * FarthestBirth));
    }

    private void TryAdd(Vector2 center, float nearest)
    {
        if (_near.Count == 0)
        {
            return;
        }

        var (way, along, _) = _near[_random.Next(_near.Count)];
        var lane = way.OpenLanes[_random.Next(way.OpenLanes.Count)];
        var place = way.GetPlace(along, way.GetOffset(lane));
        if (Vector2.DistanceSquared(place, center) < nearest * nearest || _vehicles.Exists(vehicle => Vector2.DistanceSquared(vehicle.Position, place) < 15 * 15))
        {
            return;
        }

        var kind = Choose(way);
        _vehicles.Add(new Vehicle(_graph, way, lane, along, kind, _random.Next(1000), _born++, _random));
    }

    private VehicleKind Choose(Way way)
    {
        // keeps the buses on the wide streets
        var kinds = VehicleKind.All.Where(kind => kind != VehicleKind.Bus || way.Street.Width > 13).ToArray();
        var left = _random.NextSingle() * kinds.Sum(kind => kind.Share);
        foreach (var kind in kinds)
        {
            left -= kind.Share;
            if (left <= 0)
            {
                return kind;
            }
        }

        return kinds[0];
    }
}
