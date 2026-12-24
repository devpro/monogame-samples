using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StardustSalvage;

/// <summary>
/// Draws the texts and the panels over the world. The screen is always 720 units high,
/// but each letter is made at its real size in pixels, so that a text is sharp on any screen.
/// </summary>
public sealed class Canvas : IDisposable
{
    private const float DesignWidth = 1280;
    private const float DesignHeight = 720;

    private readonly GraphicsDevice _device;
    private readonly SpriteBatch _batch;
    private readonly Texture2D _pixel;
    /// <summary>
    /// Is the size of a text to read, which is large but thin.
    /// </summary>
    public const int Reading = 1;

    private readonly FontSystem _thin = new();
    private readonly FontSystem _plain = new();
    private readonly FontSystem _bold = new();

    public Canvas(GraphicsDevice device, string folder)
    {
        _device = device;
        _batch = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
        _thin.AddFont(File.ReadAllBytes(Path.Combine(folder, "Kanit-Regular.ttf")));
        _plain.AddFont(File.ReadAllBytes(Path.Combine(folder, "Kanit-Medium.ttf")));
        _bold.AddFont(File.ReadAllBytes(Path.Combine(folder, "Kanit-SemiBold.ttf")));
    }

    /// <summary>
    /// Gets the size of a unit in pixels.
    /// </summary>
    public float Scale => MathF.Max(0.25f, MathF.Min(_device.Viewport.Width / DesignWidth, _device.Viewport.Height / DesignHeight));

    public int Width => (int)(_device.Viewport.Width / Scale);

    public int Height => (int)(_device.Viewport.Height / Scale);

    public void Begin()
    {
        _batch.Begin(samplerState: SamplerState.PointClamp);
    }

    public void End()
    {
        _batch.End();
    }

    public void Rectangle(float x, float y, float width, float height, Color color)
    {
        // rounds the borders and not the size, so that two panels side by side have no gap
        var (left, top) = (MathF.Round(x * Scale), MathF.Round(y * Scale));
        var size = new Vector2(MathF.Max(1, MathF.Round((x + width) * Scale) - left), MathF.Max(1, MathF.Round((y + height) * Scale) - top));
        if (width > 0 && height > 0)
        {
            _batch.Draw(_pixel, new Vector2(left, top), null, color, 0, Vector2.Zero, size, SpriteEffects.None, 0);
        }
    }

    public void Bar(float x, float y, float width, float height, float ratio, Color color)
    {
        Rectangle(x - 2, y - 2, width + 4, height + 4, Color.Black * 0.6f);
        Rectangle(x, y, width * MathHelper.Clamp(ratio, 0, 1), height, color);
    }

    public void Picture(Texture2D picture, float x, float y, float scale, Color? tint = null)
    {
        _batch.Draw(picture, new Vector2(MathF.Round(x * Scale), MathF.Round(y * Scale)), null, tint ?? Color.White, 0, Vector2.Zero, scale * Scale, SpriteEffects.None, 0);
    }

    /// <summary>
    /// Writes a line. The place is the left side and the top of the capitals.
    /// </summary>
    public void Text(string text, float x, float y, Color color, int size = 2)
    {
        var font = GetFont(size);
        var letter = font.TextBounds("H", Vector2.Zero);
        // puts the middle of the capitals on the middle of the line, because the fonts leave a different room over them
        var middle = (y + (GetCapital(size) / 2)) * Scale;
        var place = new Vector2(MathF.Round(x * Scale), MathF.Round(middle - ((letter.Y + letter.Y2) / 2)));
        var shadow = MathF.Max(1, MathF.Round(Scale * (size < 4 ? 1 : 2)));
        font.DrawText(_batch, text, place + new Vector2(shadow), Color.Black * (0.55f * color.A / byte.MaxValue));
        font.DrawText(_batch, text, place, color);
    }

    public void CenteredText(string text, float centerX, float y, Color color, int size = 2)
    {
        Text(text, centerX - (Measure(text, size) / 2), y, color, size);
    }

    public float Measure(string text, int size)
    {
        return GetFont(size).MeasureString(text).X / Scale;
    }

    /// <summary>
    /// Cuts a text into lines between its words.
    /// </summary>
    public IReadOnlyList<string> Wrap(string text, float width, int size)
    {
        var lines = new List<string>();
        foreach (var word in text.Split(' '))
        {
            if (lines.Count > 0 && Measure($"{lines[^1]} {word}", size) <= width)
            {
                lines[^1] += $" {word}";
            }
            else
            {
                lines.Add(word);
            }
        }

        return lines;
    }

    /// <summary>
    /// Draws a message in the middle of the screen, on a dark band.
    /// </summary>
    public void Banner(string title, string subtitle, Color color)
    {
        var top = (Height / 2f) - 70;
        Rectangle(0, top, Width + 1, 140, Color.Black * 0.7f);
        CenteredText(title, Width / 2f, top + 32, color, 5);
        CenteredText(subtitle, Width / 2f, top + 94, Color.White, 3);
    }

    public void Dispose()
    {
        _batch.Dispose();
        _pixel.Dispose();
        _thin.Dispose();
        _plain.Dispose();
        _bold.Dispose();
    }

    private static float GetCapital(int size)
    {
        return size * 7;
    }

    private SpriteFontBase GetFont(int size)
    {
        var height = size switch { Reading => 35, <= 2 => 21, 3 => 27, 4 => 37, 5 => 46, _ => size * 9.6f };
        return (size == Reading ? _thin : size < 3 ? _plain : _bold).GetFont(MathF.Round(height * Scale));
    }
}
