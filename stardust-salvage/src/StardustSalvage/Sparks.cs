using Microsoft.Xna.Framework;
using SampleKit;

namespace StardustSalvage;

/// <summary>
/// Small soft lights that fly and fade, and the numbers of the blows.
/// </summary>
public sealed class Sparks
{
    private static readonly Color s_fire = new(250, 190, 96);
    private static readonly Color s_fireEnd = new(214, 92, 42);
    private static readonly Color s_fireDark = new(140, 48, 36);
    private static readonly Color s_fireHeart = new(250, 220, 140);

    private readonly List<Spark> _sparks = [];
    private readonly List<Number> _numbers = [];
    private readonly Random _random = new(1);

    public IReadOnlyList<Number> Numbers => _numbers;

    /// <summary>
    /// Sends sparks to all sides. A negative weight lets them rise.
    /// </summary>
    public void Burst(Vector3 place, int count, float speed, Color color, float size = 0.16f, float life = 0.6f, float weight = 6)
    {
        for (var i = 0; i < count; i++)
        {
            var angle = _random.NextSingle() * MathHelper.TwoPi;
            var way = new Vector3(MathF.Cos(angle), (_random.NextSingle() * 1.3f) - 0.2f, MathF.Sin(angle)) * (speed * (0.4f + (0.6f * _random.NextSingle())));
            _sparks.Add(new Spark(place, way, color, size * (0.7f + (0.6f * _random.NextSingle())), life * (0.6f + (0.4f * _random.NextSingle())), weight));
        }
    }

    /// <summary>
    /// Makes a ball of fire that turns into smoke. It grows in a few moments, because a sudden light is hard on the eyes.
    /// </summary>
    public void Explode(Vector3 place, float radius)
    {
        // adds the smoke first, so that the fire is drawn over it
        for (var i = 0; i < 16; i++)
        {
            var way = GetWay();
            _sparks.Add(new Spark(place + (way * radius * 0.2f), way * radius * 0.34f, new Color(78, 70, 78), radius * 0.2f, 1.3f + (0.8f * _random.NextSingle()), -1.4f)
            {
                Age = -0.16f - (0.2f * _random.NextSingle()),
                End = new Color(112, 104, 112),
                Growth = 1.6f
            });
        }

        for (var i = 0; i < 34; i++)
        {
            var way = GetWay();
            _sparks.Add(new Spark(place + (way * radius * 0.08f), way * radius * (0.35f + (0.75f * _random.NextSingle())), s_fire,
                radius * (0.13f + (0.09f * _random.NextSingle())), 0.55f + (0.5f * _random.NextSingle()), -3)
            {
                Age = -0.1f * _random.NextSingle(),
                End = Color.Lerp(s_fireEnd, s_fireDark, _random.NextSingle()),
                Growth = 0.9f
            });
        }

        // keeps a warm heart in the middle, which gives the ball its depth
        for (var i = 0; i < 12; i++)
        {
            var way = GetWay();
            _sparks.Add(new Spark(place + (way * radius * 0.05f), way * radius * 0.5f, s_fireHeart, radius * 0.12f, 0.45f + (0.3f * _random.NextSingle()), -3)
            {
                Age = -0.05f - (0.1f * _random.NextSingle()),
                End = s_fire,
                Growth = 0.5f
            });
        }
    }

    /// <summary>
    /// Lets a small fire burn on the ground.
    /// </summary>
    public void Burn(Vector3 place, float time)
    {
        for (var i = 0; i < 90; i++)
        {
            var angle = _random.NextSingle() * MathHelper.TwoPi;
            var from = place + (new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * (0.75f * MathF.Sqrt(_random.NextSingle()))) + new Vector3(0, 0.12f, 0);
            var start = _random.NextSingle();
            // makes the last flames smaller, so that the fire goes out slowly
            _sparks.Add(new Spark(from, new Vector3(0, 1.1f, 0), s_fire, 0.42f * (1.1f - (0.7f * start)), 0.5f + (0.3f * _random.NextSingle()), -0.6f)
            {
                Age = -start * time,
                End = s_fireEnd,
                Growth = -0.55f
            });
        }
    }

    private Vector3 GetWay()
    {
        var angle = _random.NextSingle() * MathHelper.TwoPi;
        var height = (_random.NextSingle() * 1.25f) - 0.25f;
        return new Vector3(MathF.Cos(angle), height, MathF.Sin(angle)) * (0.4f + (0.6f * _random.NextSingle()));
    }

    /// <summary>
    /// Sends a circle of sparks that grows in the air.
    /// </summary>
    public void Ring(Vector3 place, float speed, Color color, float life)
    {
        const int count = 44;
        for (var i = 0; i < count; i++)
        {
            var angle = i * MathHelper.TwoPi / count;
            _sparks.Add(new Spark(place, new Vector3(MathF.Cos(angle), 0.06f, MathF.Sin(angle)) * speed, color, 0.24f, life, 0));
        }
    }

    public void Show(string text, Vector3 place, Color color)
    {
        _numbers.Add(new Number(text, place + new Vector3((_random.NextSingle() - 0.5f) * 0.7f, 0, 0), color));
    }

    public void Update(float elapsed)
    {
        foreach (var spark in _sparks)
        {
            spark.Age += elapsed;
            if (spark.Age < 0)
            {
                continue;
            }

            spark.Speed += new Vector3(0, -spark.Weight * elapsed, 0);
            spark.Place += spark.Speed * elapsed;
        }

        foreach (var number in _numbers)
        {
            number.Age += elapsed;
        }

        _sparks.RemoveAll(spark => spark.Age >= spark.Life);
        _numbers.RemoveAll(number => number.Age > Number.Life);
    }

    public void Draw(Shapes shapes, Vector3 right, Vector3 up)
    {
        foreach (var spark in _sparks.Where(spark => spark.Age >= 0))
        {
            var part = spark.Age / spark.Life;
            var (color, strength, size) = (spark.Color, 0.75f * (1 - part), spark.Size);
            if (spark.End is { } end)
            {
                color = Color.Lerp(color, end, MathF.Min(1, part * 1.4f));
                strength = 0.85f * MathF.Min(1, spark.Age / 0.09f) * (1 - (part * part));
                size *= 1 + (spark.Growth * part);
            }

            shapes.Disc(spark.Place, right * size, up * size, color * strength, Color.Transparent);
        }
    }

    public sealed class Number(string text, Vector3 place, Color color)
    {
        public const float Life = 0.9f;

        public string Text { get; } = text;

        public Vector3 Place => place + new Vector3(0, 1.1f * MathF.Sqrt(Age), 0);

        public Color Color { get; } = color;

        public float Age { get; set; }
    }

    private sealed class Spark(Vector3 place, Vector3 speed, Color color, float size, float life, float weight)
    {
        public Vector3 Place { get; set; } = place;

        public Vector3 Speed { get; set; } = speed;

        public Color Color { get; } = color;

        public float Size { get; } = size;

        public float Life { get; } = life;

        /// <summary>
        /// Gets the color that a flame or a smoke turns into, or null for a plain spark.
        /// </summary>
        public Color? End { get; init; }

        public float Growth { get; init; }

        public float Weight { get; } = weight;

        public float Age { get; set; }
    }
}
