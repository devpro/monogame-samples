using Microsoft.Xna.Framework;

namespace WindyCity;

public enum Motion
{
    Walk,
    Idle,
    Clap,
    Run
}

/// <summary>
/// Somebody on the pavement.
/// </summary>
public sealed class Person(Vector2 position, float heading, int look, float stride)
{
    public Vector2 Position { get; internal set; } = position;

    public float Heading { get; internal set; } = heading;

    /// <summary>
    /// Gets the number from which the body and the clothes follow.
    /// </summary>
    public int Look { get; } = look;

    /// <summary>
    /// Gets the usual speed of the walk, in meters per second.
    /// </summary>
    public float Stride { get; } = stride;

    public Motion Motion { get; internal set; }

    /// <summary>
    /// Gets the moment inside the movement, in seconds.
    /// </summary>
    public float Moment { get; internal set; }

    internal Vector2[]? Walk { get; init; }

    internal float Along { get; set; }

    internal int Direction { get; set; } = 1;

    internal float Aside { get; init; }

    internal float Rest { get; set; }

    internal float Fear { get; set; }
}

/// <summary>
/// Keeps people on the pavements around the player. They always jump out of the way of a car, so nobody is ever hit.
/// </summary>
public sealed class Crowd(Pavements pavements, Random random)
{
    // is the room that a car gets, measured from the line between its two axles
    public const float Clearance = 1.45f;

    private const float NearestBirth = 85;
    private const float FarthestBirth = 140;
    private const float Farthest = 160;

    private readonly List<Person> _people = [];
    private readonly List<Vector2[]> _walks = [];
    private readonly List<(Vector2 Place, Vector2 Look)> _stands = [];
    private Vector2 _center = new(float.MaxValue);

    public int Count { get; set; } = 70;

    public IReadOnlyList<Person> People => _people;

    public void Start(Vector2 center)
    {
        _people.Clear();
        FindNear(center);
        for (var i = 0; i < Count * 8 && _people.Count < Count; i++)
        {
            TryAdd(center, 6);
        }
    }

    public void Update(Vector2 center, Car? car, float elapsed, Obstacles? obstacles = null)
    {
        if (Vector2.DistanceSquared(center, _center) > 25 * 25)
        {
            FindNear(center);
        }

        _people.RemoveAll(person => Vector2.DistanceSquared(person.Position, center) > Farthest * Farthest);
        for (var i = 0; i < 6 && _people.Count < Count; i++)
        {
            TryAdd(center, NearestBirth);
        }

        foreach (var person in _people)
        {
            person.Moment += elapsed;
            if (car is not null && Flee(person, car, elapsed, obstacles))
            {
                continue;
            }

            Walk(person, elapsed);
        }
    }

    private static void Walk(Person person, float elapsed)
    {
        if (person.Walk is not { } walk)
        {
            return;
        }

        if (person.Rest > 0)
        {
            person.Rest -= elapsed;
            Play(person, Motion.Idle);
            return;
        }

        var target = GetPlace(person, walk, person.Along);
        var way = target - person.Position;
        // walks back to the line first, after a jump away
        if (way.Length() < 0.6f)
        {
            person.Along += person.Direction * person.Stride * elapsed / Pavements.Spacing;
            if (person.Along <= 0 || person.Along >= walk.Length - 1.01f)
            {
                person.Along = MathHelper.Clamp(person.Along, 0, walk.Length - 1.01f);
                (person.Direction, person.Rest) = (-person.Direction, 1.5f + (person.Look % 5));
            }

            way = GetPlace(person, walk, person.Along + (person.Direction * 0.35f)) - person.Position;
        }

        Play(person, Motion.Walk);
        Step(person, way, person.Stride, elapsed);
    }

    /// <summary>
    /// Runs aside when the car comes close. Tells if the person does so.
    /// </summary>
    private static bool Flee(Person person, Car car, float elapsed, Obstacles? obstacles)
    {
        var gap = person.Position - car.Position;
        if (gap.LengthSquared() > 90 * 90)
        {
            return false;
        }

        // looks at the nearest point of the way that the car drives in the next moment
        var way = car.Velocity * 1.3f;
        var share = MathHelper.Clamp(Vector2.Dot(gap, way) / MathF.Max(way.LengthSquared(), 0.01f), 0, 1);
        var away = gap - (way * share);
        var speed = car.Velocity.Length();
        person.Fear = away.Length() < 2.6f && speed > 1 ? 0.6f : person.Fear - elapsed;
        if (person.Fear > 0)
        {
            Play(person, Motion.Run);
            var side = speed > 1 ? new Vector2(-car.Velocity.Y, car.Velocity.X) / speed : Vector2.Normalize(gap + new Vector2(0.001f, 0));
            Step(person, side * (Vector2.Dot(gap, side) < 0 ? -1 : 1), 5.5f, elapsed);
        }

        if (obstacles?.FindWayBack(person.Position, 0.35f) is { } back)
        {
            person.Position += back;
        }

        // makes room at once for a car that is too fast, or that pushes somebody against a wall
        var along = MathHelper.Clamp(Vector2.Dot(person.Position - car.Position, car.Forward), -Contact.CircleOffset - 0.4f, Contact.CircleOffset + 0.4f);
        var body = person.Position - car.Position - (car.Forward * along);
        if (body.Length() < Clearance)
        {
            var normal = body.LengthSquared() > 0.0001f ? Vector2.Normalize(body) : car.Right;
            person.Position = car.Position + (car.Forward * along) + (normal * Clearance);
        }

        return person.Fear > 0;
    }

    private static void Step(Person person, Vector2 way, float speed, float elapsed)
    {
        if (way.LengthSquared() < 0.0001f)
        {
            return;
        }

        var turn = MathHelper.WrapAngle(Car.GetHeading(way) - person.Heading);
        person.Heading = MathHelper.WrapAngle(person.Heading + MathHelper.Clamp(turn, -7 * elapsed, 7 * elapsed));
        person.Position += Vector2.Normalize(way) * MathF.Min(speed * elapsed, way.Length() + 0.02f);
    }

    private static Vector2 GetPlace(Person person, Vector2[] walk, float along)
    {
        along = MathHelper.Clamp(along, 0, walk.Length - 1.01f);
        var index = (int)along;
        var way = walk[index + 1] - walk[index];
        return walk[index] + (way * (along - index)) + (Vector2.Normalize(new Vector2(-way.Y, way.X)) * person.Aside);
    }

    private static void Play(Person person, Motion motion)
    {
        if (person.Motion != motion)
        {
            (person.Motion, person.Moment) = (motion, 0);
        }
    }

    private void FindNear(Vector2 center)
    {
        _center = center;
        const float reach = (FarthestBirth + 40) * (FarthestBirth + 40);
        _walks.Clear();
        _walks.AddRange(pavements.Walks.Where(walk => Vector2.DistanceSquared(walk[0], center) < reach || Vector2.DistanceSquared(walk[^1], center) < reach || Vector2.DistanceSquared(walk[walk.Length / 2], center) < reach));
        _stands.Clear();
        _stands.AddRange(pavements.Stands.Where(stand => Vector2.DistanceSquared(stand.Place, center) < FarthestBirth * FarthestBirth));
    }

    private void TryAdd(Vector2 center, float nearest)
    {
        var isStanding = _stands.Count > 0 && random.NextSingle() < 0.55f;
        if (isStanding)
        {
            var (place, look) = _stands[random.Next(_stands.Count)];
            Add(new Person(place, Car.GetHeading(look) + ((random.NextSingle() - 0.5f) * 0.8f), random.Next(100_000), 1.3f)
            {
                Motion = random.NextSingle() < 0.6f ? Motion.Clap : Motion.Idle,
                Moment = random.NextSingle() * 5
            });
            return;
        }

        if (_walks.Count == 0)
        {
            return;
        }

        var walk = _walks[random.Next(_walks.Count)];
        var along = random.NextSingle() * (walk.Length - 1.1f);
        var direction = random.Next(2) == 0 ? -1 : 1;
        var person = new Person(Vector2.Zero, Car.GetHeading((walk[(int)along + 1] - walk[(int)along]) * direction), random.Next(100_000), 1.15f + (random.NextSingle() * 0.4f))
        {
            Walk = walk,
            Along = along,
            Direction = direction,
            // keeps to the right, so that two people do not walk through each other
            Aside = direction * (0.25f + (random.NextSingle() * 0.45f)),
            Moment = random.NextSingle() * 5
        };
        person.Position = GetPlace(person, walk, along);
        Add(person);

        void Add(Person person)
        {
            var distance = Vector2.DistanceSquared(person.Position, center);
            if (distance > nearest * nearest && distance < FarthestBirth * FarthestBirth && !_people.Exists(other => Vector2.DistanceSquared(other.Position, person.Position) < 0.8f))
            {
                _people.Add(person);
            }
        }
    }
}
