using Microsoft.Xna.Framework;

namespace QuietVale;

public enum Place
{
    Hearthmere,
    Millpond,
    Watchtower,
    MurmurWood,
    Stillgrave,
    Lanternrest,
    GlassLake,
    LostCamp,
    BowedPines,
    HighLamp,
    Lowlight,
    OldWorkings,
    StillWater,
    WhistlingShaft,
    Heart,
    Saltwick,
    FishMarket,
    WreckBeach,
    RopeWalk,
    Breakwater,
    Landing,
    WarmPools,
    PalmGrove,
    OldGarden,
    FirstStone
}

public enum LandKind
{
    Vale,
    Road,
    Deep,
    Harbour,
    Island,
    Feast
}

public sealed record Area(Place Place, string Name, Vector2 Center, float Radius);

/// <summary>
/// One model of the landscape. A solid radius of zero lets everybody walk through it.
/// </summary>
public sealed record Prop(string Model, Vector2 Position, float Turn, float Scale, float Solid = 0, float Lift = 0);

/// <summary>
/// A land of the tale: its heights, its paths, its scenery, and where one can walk. North is toward negative Y.
/// All the lands have the same size, with a wall across the north that hides the last fight.
/// </summary>
public abstract class Land
{
    private static readonly float[] s_slides = [0.4f, -0.4f, 0.8f, -0.8f, 1.2f, -1.2f, 1.5f, -1.5f];

    public const float HalfWidth = 88;
    public const float North = -138;
    public const float South = 92;
    public const float WaterLevel = -1.1f;
    public const float RidgeY = -78;
    public const float LakeRadius = 17;

    private const float CellSize = 8;
    private const float GateHalfWidth = 2.4f;

    private readonly Dictionary<Point, List<Prop>> _solids = [];
    private readonly List<Prop> _props = [];

    /// <summary>
    /// Gets which land this is, for the words and the music that belong to it.
    /// </summary>
    public abstract LandKind Kind { get; }

    /// <summary>
    /// Gets the place where the hero starts.
    /// </summary>
    public abstract Vector2 Start { get; }

    /// <summary>
    /// Gets the middle of the place where people live.
    /// </summary>
    public abstract Vector2 Square { get; }

    public abstract Vector2 Lake { get; }

    public abstract Vector2 Gate { get; }

    public abstract Vector2 Arena { get; }

    public abstract FighterKind BossKind { get; }

    public abstract IReadOnlyList<Area> Areas { get; }

    public abstract IReadOnlyList<Vector2[]> Paths { get; }

    public abstract IReadOnlyList<Landmark> Marks { get; }

    public abstract IReadOnlyList<(FighterKind Kind, float X, float Y)> Foes { get; }

    /// <summary>
    /// Gets if the snow falls, and covers the ground and the roofs.
    /// </summary>
    public virtual bool IsSnowy => false;

    /// <summary>
    /// Gets if the rain falls.
    /// </summary>
    public virtual bool IsRainy => false;

    /// <summary>
    /// Gets if the sea lies around the ground.
    /// </summary>
    public virtual bool HasSea => false;

    /// <summary>
    /// Gets the colors of the sea, in the hollow and on the top of its waves.
    /// </summary>
    public virtual (Vector3 Deep, Vector3 Light) SeaColors => (new(0.2f, 0.31f, 0.38f), new(0.36f, 0.48f, 0.53f));

    /// <summary>
    /// Gets if high walls stand around the paths, so that the camera must stay between them.
    /// </summary>
    public virtual bool HasWalls => false;

    public IReadOnlyList<Prop> Props => _props;

    protected virtual bool HasWater => true;

    public static Land Create(Chapter chapter)
    {
        return chapter >= Chapter.TheFeast ? new Valley(true) : chapter >= Chapter.TheNoon ? new Island() : chapter >= Chapter.TheRain ? new Harbour()
            : chapter >= Chapter.TheDeep ? new Galleries() : chapter >= Chapter.TheLamps ? new WhiteRoad() : new Valley();
    }

    public abstract float GetHeight(Vector2 point);

    /// <summary>
    /// Tells if the ground is ice, where one goes on gliding.
    /// </summary>
    public virtual bool IsIce(Vector2 place)
    {
        return false;
    }

    /// <summary>
    /// Tells if grass can grow somewhere.
    /// </summary>
    public virtual bool HasGrass(Vector2 place)
    {
        return true;
    }

    /// <summary>
    /// Gets the color of the ground, for the ground itself and for the map.
    /// </summary>
    public abstract Color GetGroundColor(Vector2 place);

    /// <summary>
    /// Gets how much stronger the enemies of a place are.
    /// </summary>
    public abstract float GetDanger(Vector2 place);

    /// <summary>
    /// Gets the light of a place. It changes with the chapter, and with the number of lamps that burn or bells that ring.
    /// </summary>
    public abstract Look GetLook(Vector2 place, Chapter chapter, int count);

    /// <summary>
    /// Gets the distance to the middle of the nearest path.
    /// </summary>
    public float GetPathDistance(Vector2 point)
    {
        var best = float.MaxValue;
        foreach (var path in Paths)
        {
            for (var i = 1; i < path.Length; i++)
            {
                var way = path[i] - path[i - 1];
                var amount = MathHelper.Clamp(Vector2.Dot(point - path[i - 1], way) / way.LengthSquared(), 0, 1);
                best = MathF.Min(best, Vector2.Distance(point, path[i - 1] + (way * amount)));
            }
        }

        // bends the border of the path, which looks drawn with a ruler otherwise
        return best + ((Noise(point / 3) - 0.5f) * 1.2f);
    }

    public Area? FindArea(Vector2 point)
    {
        return Areas.FirstOrDefault(area => Vector2.Distance(area.Center, point) < area.Radius);
    }

    /// <summary>
    /// Gets a smooth random number from 0 to 1, always the same at the same place.
    /// </summary>
    public static float Noise(Vector2 point)
    {
        var (x, y) = ((int)MathF.Floor(point.X), (int)MathF.Floor(point.Y));
        var (u, v) = (Smooth(point.X - x), Smooth(point.Y - y));
        return MathHelper.Lerp(
            MathHelper.Lerp(Hash(x, y), Hash(x + 1, y), u),
            MathHelper.Lerp(Hash(x, y + 1), Hash(x + 1, y + 1), u), v);
    }

    public static float Smooth(float amount)
    {
        var value = MathHelper.Clamp(amount, 0, 1);
        return value * value * (3 - (2 * value));
    }

    /// <summary>
    /// Moves a body, which slides along what stops it.
    /// </summary>
    public Vector2 Move(Vector2 from, Vector2 step, float radius, bool isGateOpen)
    {
        var to = PushOut(from + step, radius);
        if (IsOpen(to, isGateOpen))
        {
            return to;
        }

        // slides along the wall, whatever its slant, so that a corner never holds anybody
        foreach (var angle in s_slides)
        {
            var (sin, cos) = MathF.SinCos(angle);
            var side = new Vector2((step.X * cos) - (step.Y * sin), (step.X * sin) + (step.Y * cos)) * MathF.Max(cos, 0.3f);
            to = PushOut(from + side, radius);
            if (IsOpen(to, isGateOpen))
            {
                return to;
            }
        }

        return from;
    }

    /// <summary>
    /// Tells if the ground itself can be walked, without the scenery.
    /// </summary>
    public virtual bool IsOpen(Vector2 point, bool isGateOpen)
    {
        var ridge = MathF.Abs(point.Y - RidgeY);
        return GetBorder(point) < 0.86f && (!HasWater || Vector2.Distance(point, Lake) > LakeRadius - 1.5f)
            && (ridge > 6 || MathF.Abs(point.X - Gate.X) < GateHalfWidth) && (isGateOpen || ridge > 1);
    }

    /// <summary>
    /// Tells if a body stands somewhere without touching the scenery.
    /// </summary>
    public bool IsFree(Vector2 point, float radius, bool isGateOpen = true)
    {
        return IsOpen(point, isGateOpen) && PushOut(point, radius) == point;
    }

    /// <summary>
    /// Tells if nothing of the scenery stands between two places.
    /// </summary>
    public bool IsClear(Vector2 from, Vector2 to)
    {
        const float step = 0.4f;
        var count = (int)(Vector2.Distance(from, to) / step) + 1;
        return Enumerable.Range(0, count + 1).Select(i => Vector2.Lerp(from, to, i / (float)count)).All(place => PushOut(place, 0.9f) == place);
    }

    /// <summary>
    /// Gets how far a point is from the middle of the valley: 1 is on the crest around it.
    /// </summary>
    protected static float GetBorder(Vector2 point)
    {
        var x = point.X / HalfWidth;
        var y = (point.Y - ((North + South) / 2)) / ((South - North) / 2);
        // is squarer than an ellipse, so that the corners can be used
        return MathF.Pow(MathF.Pow(MathF.Abs(x), 2.6f) + MathF.Pow(MathF.Abs(y), 2.6f), 1 / 2.6f);
    }

    private static float Hash(int x, int y)
    {
        var value = unchecked((uint)((x * 374761393) + (y * 668265263)));
        value = unchecked((value ^ (value >> 13)) * 1274126177);
        return ((value ^ (value >> 16)) & 0xFFFF) / 65535f;
    }

    private Vector2 PushOut(Vector2 point, float radius)
    {
        if (!_solids.TryGetValue(new Point((int)MathF.Floor(point.X / CellSize), (int)MathF.Floor(point.Y / CellSize)), out var solids))
        {
            return point;
        }

        foreach (var solid in solids)
        {
            var away = point - solid.Position;
            var free = solid.Solid + radius;
            if (away.LengthSquared() < free * free)
            {
                point = solid.Position + (away.LengthSquared() > 0.0001f ? Vector2.Normalize(away) * free : new Vector2(free, 0));
            }
        }

        return point;
    }

    protected void Add(string model, float x, float y, float turn = 0, float scale = 1, float solid = 0, float lift = 0)
    {
        _props.Add(new Prop(model, new Vector2(x, y), MathHelper.ToRadians(turn), scale, solid, lift));
    }

    /// <summary>
    /// Finds the solid things of each part of the land, once all of them are placed.
    /// </summary>
    protected void Close()
    {
        foreach (var prop in _props.Where(prop => prop.Solid > 0))
        {
            var reach = prop.Solid + 1.5f;
            for (var x = (int)MathF.Floor((prop.Position.X - reach) / CellSize); x <= (int)MathF.Floor((prop.Position.X + reach) / CellSize); x++)
            {
                for (var y = (int)MathF.Floor((prop.Position.Y - reach) / CellSize); y <= (int)MathF.Floor((prop.Position.Y + reach) / CellSize); y++)
                {
                    if (!_solids.TryGetValue(new Point(x, y), out var list))
                    {
                        _solids[new Point(x, y)] = list = [];
                    }

                    list.Add(prop);
                }
            }
        }
    }

    protected void AddMountains(Random random)
    {
        for (var i = 0; i < 46; i++)
        {
            var angle = i * MathHelper.TwoPi / 46;
            var side = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            var middle = new Vector2(0, (North + South) / 2);
            var reach = 1f;
            while (GetBorder(middle + (side * reach)) < 1.08f)
            {
                reach += 1;
            }

            var place = middle + (side * reach);
            Add($"medieval/mountain_{"ABC"[random.Next(3)]}", place.X, place.Y, random.Next(360), 10 + (random.NextSingle() * 6), 0, 5);
        }
    }
}
