using Microsoft.Xna.Framework;
using SampleKit;

namespace StardustSalvage;

/// <summary>
/// Small soft lights that fly and fade, and the numbers of the blows.
/// </summary>
public sealed class Sparks
{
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
        foreach (var spark in _sparks)
        {
            var strength = 1 - (spark.Age / spark.Life);
            shapes.Disc(spark.Place, right * spark.Size, up * spark.Size, spark.Color * (0.75f * strength), Color.Transparent);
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

        public float Weight { get; } = weight;

        public float Age { get; set; }
    }
}
