using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CometKarts;

/// <summary>
/// Paints a small picture of each item, so that a glance is enough to know it during a race.
/// </summary>
public sealed class ItemIcons(GraphicsDevice device) : IDisposable
{
    // paints each pixel from several points, so that the edges are smooth
    private const int Samples = 4;

    private readonly Dictionary<(Item Item, int Size), Texture2D> _textures = [];

    /// <summary>
    /// Gets the picture at its exact size in pixels, because a resized one is not sharp.
    /// </summary>
    public Texture2D Get(Item item, int size)
    {
        if (!_textures.TryGetValue((item, size), out var texture))
        {
            texture = new Texture2D(device, size, size);
            texture.SetData(Paint(item, size));
            _textures[(item, size)] = texture;
        }

        return texture;
    }

    public void Dispose()
    {
        foreach (var texture in _textures.Values)
        {
            texture.Dispose();
        }
    }

    internal static Color[] Paint(Item item, int size)
    {
        var pixels = new Color[size * size];
        for (var i = 0; i < pixels.Length; i++)
        {
            var sum = Vector4.Zero;
            for (var sample = 0; sample < Samples * Samples; sample++)
            {
                var x = (i % size) + (((sample % Samples) + 0.5f) / Samples);
                var y = (i / size) + (((sample / Samples) + 0.5f) / Samples);
                sum += GetColor(item, (new Vector2(x, y) * 2 / size) - Vector2.One).ToVector4();
            }

            pixels[i] = new Color(sum / (Samples * Samples));
        }

        return pixels;
    }

    /// <summary>
    /// Gets the color at a place, from -1 to 1 in both directions, with Y down.
    /// </summary>
    private static Color GetColor(Item item, Vector2 place)
    {
        return item switch
        {
            Item.Turbo => GetRocket(place),
            Item.Comet => GetComet(place),
            Item.Jelly => GetJelly(place),
            Item.Bubble => GetBubble(place),
            _ => GetHourglass(place)
        };
    }

    private static Color GetRocket(Vector2 place)
    {
        // points up and to the right
        var (x, y) = ((place.X + place.Y) * 0.7071f, (place.Y - place.X) * 0.7071f);
        var width = y < -0.1f ? 0.34f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((y + 0.1f) / 0.85f, 2))) : 0.34f - (0.1f * (y + 0.1f));
        if (y < 0.45f && MathF.Abs(x) < width)
        {
            return IsInside(x, y + 0.2f, 0.16f) ? new Color(110, 160, 196) : y < -0.55f ? new Color(200, 104, 84) : new Color(226, 220, 208);
        }

        if (y is > 0.05f and < 0.65f && MathF.Abs(x) < 0.3f + ((y - 0.05f) * 0.6f) && y < 0.4f + (MathF.Abs(x) * 0.4f))
        {
            return new Color(200, 104, 84);
        }

        var flame = 0.24f * (1 - ((y - 0.45f) / 0.55f));
        return y is < 0.45f or > 1 || MathF.Abs(x) > flame ? Color.Transparent : MathF.Abs(x) < flame * 0.5f ? new Color(236, 206, 132) : new Color(222, 150, 84);
    }

    private static Color GetComet(Vector2 place)
    {
        var head = place - new Vector2(0.3f, 0.3f);
        if (IsInside(head.X, head.Y, 0.48f))
        {
            return IsInside(head.X + 0.14f, head.Y + 0.16f, 0.12f) || IsInside(head.X - 0.2f, head.Y - 0.1f, 0.09f) ? new Color(168, 82, 74)
                : IsInside(head.X - 0.05f, head.Y - 0.05f, 0.38f) ? new Color(214, 120, 100) : new Color(226, 150, 116);
        }

        // leaves three tails behind the head, with the longest in the middle
        var (along, across) = ((head.X + head.Y) * -0.7071f, (head.Y - head.X) * 0.7071f);
        foreach (var (offset, length, width) in (ReadOnlySpan<(float, float, float)>)[(0, 1.4f, 0.17f), (-0.31f, 1.05f, 0.12f), (0.31f, 1.05f, 0.12f)])
        {
            if (along > 0 && along < length && MathF.Abs(across - offset) < width * (1 - (along / length)))
            {
                return new Color(234, 190, 122);
            }
        }

        return Color.Transparent;
    }

    private static Color GetJelly(Vector2 place)
    {
        var (x, y) = (place.X, place.Y);
        if (IsInside(MathF.Abs(x) - 0.28f, y + 0.02f, 0.13f))
        {
            return IsInside(MathF.Abs(x) - 0.25f, y + 0.07f, 0.045f) ? Color.White : new Color(44, 56, 52);
        }

        if (IsInside(x, y - 0.12f, 0.2f) && y > 0.2f)
        {
            return new Color(44, 56, 52);
        }

        var isBody = y < 0.15f ? IsInside(x / 0.82f, (y - 0.15f) / 0.85f, 1) : y < 0.62f + (0.1f * MathF.Cos(x * 12)) && MathF.Abs(x) < 0.82f + ((y - 0.15f) * 0.15f);
        return !isBody ? Color.Transparent : IsInside((x + 0.36f) / 0.2f, (y + 0.4f) / 0.1f, 1) ? new Color(196, 228, 184) : new Color(116, 180, 112);
    }

    private static Color GetBubble(Vector2 place)
    {
        var distance = place.Length();
        if (distance > 0.88f)
        {
            return Color.Transparent;
        }

        var shine = place - new Vector2(-0.34f, -0.36f);
        return distance > 0.76f ? new Color(168, 208, 232)
            : IsInside((shine.X - shine.Y) / 0.28f, (shine.X + shine.Y) / 0.13f, 1) || IsInside(place.X - 0.4f, place.Y - 0.4f, 0.08f) ? new Color(232, 242, 248)
            : new Color(112, 164, 200) * (0.35f + (0.3f * distance));
    }

    private static Color GetHourglass(Vector2 place)
    {
        var (x, y) = (MathF.Abs(place.X), place.Y);
        if (MathF.Abs(y) is > 0.72f and < 0.9f)
        {
            return x < 0.62f ? new Color(170, 118, 74) : Color.Transparent;
        }

        var width = 0.07f + (0.45f * MathF.Sqrt(MathF.Abs(y) / 0.72f));
        if (MathF.Abs(y) > 0.9f || x > width)
        {
            return Color.Transparent;
        }

        // shows some sand above, a thin line that falls, and a heap below
        var isSand = y < 0 ? y > -0.42f && x < width - 0.08f : x < 0.035f || y > 0.36f + (x * 0.6f);
        return x > width - 0.08f ? new Color(196, 214, 222) : isSand ? new Color(224, 188, 112) : new Color(150, 176, 190) * 0.45f;
    }

    private static bool IsInside(float x, float y, float radius)
    {
        return (x * x) + (y * y) < radius * radius;
    }
}
