using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Drawing;

namespace SampleKit;

/// <summary>
/// Draws text and rectangles over the 3D scene. The letters are drawn at the pixels of the screen, so that they are sharp at every size.
/// </summary>
public sealed class Hud : IDisposable
{
    public const int LineHeight = 10;

    private const float DesignHeight = 720;
    private const float LetterSize = 10.5f;
    private const float LetterTop = -1.6f;

    private readonly SpriteBatch _spriteBatch;
    private readonly Texture2D _pixel;
    private readonly FontSystem _letters = new();

    public Hud(GraphicsDevice device)
    {
        _spriteBatch = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
        _letters.AddFont(Resources.Read("overpass-bold.ttf"));
    }

    /// <summary>
    /// Gets the size of a HUD unit in pixels, so that the HUD takes the same part of a small and of a large screen.
    /// </summary>
    public float Scale => MathF.Max(0.5f, MathF.Min(_spriteBatch.GraphicsDevice.Viewport.Height / DesignHeight, _spriteBatch.GraphicsDevice.Viewport.Width / 1100f));

    public int Measure(string text, int scale)
    {
        return (int)MathF.Ceiling(GetLetters(scale).MeasureString(text).X / Scale);
    }

    public void Begin()
    {
        _spriteBatch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: Matrix.CreateScale(Scale));
    }

    public void End()
    {
        _spriteBatch.End();
    }

    public void Rectangle(float x, float y, float width, float height, Color color)
    {
        // ends on whole pixels, because a border between two would be blurred
        var (left, top) = (MathF.Round(x * Scale), MathF.Round(y * Scale));
        var size = new Vector2(MathF.Round((x + width) * Scale) - left, MathF.Round((y + height) * Scale) - top) / Scale;
        _spriteBatch.Draw(_pixel, new Vector2(left, top) / Scale, null, color, 0, Vector2.Zero, size, SpriteEffects.None, 0);
    }

    /// <summary>
    /// Draws a picture that is already made at its size on the screen.
    /// </summary>
    public void Picture(Texture2D picture, float x, float y)
    {
        _spriteBatch.Draw(picture, new Vector2(x, y), null, Color.White, 0, Vector2.Zero, 1f / Scale, SpriteEffects.None, 0);
    }

    /// <summary>
    /// Draws a picture with pixels of the size of the font, or larger.
    /// </summary>
    public void Picture(Texture2D picture, float x, float y, float scale)
    {
        _spriteBatch.Draw(picture, new Vector2(x, y), null, Color.White, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
    }

    /// <summary>
    /// Draws a part of a picture, such as the place on a map where the player is.
    /// </summary>
    public void Picture(Texture2D picture, Rectangle part, float x, float y, float scale)
    {
        _spriteBatch.Draw(picture, new Vector2(x, y), part, Color.White, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
    }

    public void Bar(float x, float y, float width, float height, float ratio, Color color)
    {
        Rectangle(x - 2, y - 2, width + 4, height + 4, Color.Black * 0.6f);
        Rectangle(x, y, width * MathHelper.Clamp(ratio, 0, 1), height, color);
    }

    public void Text(string text, float x, float y, Color color, int scale = 2)
    {
        // needs a thin shadow only, which follows the strength of the color, so that a text can fade with it
        WriteLetters(text, x + 1, y + 1, Color.Black * (0.55f * color.A / byte.MaxValue), scale);
        WriteLetters(text, x, y, color, scale);
    }

    public void CenteredText(string text, float centerX, float y, Color color, int scale = 2)
    {
        Text(text, MathF.Round(centerX - (Measure(text, scale) / 2f)), y, color, scale);
    }

    /// <summary>
    /// Writes a longer text, a little larger than a label.
    /// </summary>
    public void Prose(string text, float x, float y, Color color, int scale = 3)
    {
        Text(text, x, y, color, scale);
    }

    /// <summary>
    /// Cuts a text into lines between its words.
    /// </summary>
    public IReadOnlyList<string> Wrap(string text, float width, int scale)
    {
        var lines = new List<string>();
        foreach (var word in text.Split(' '))
        {
            if (lines.Count > 0 && Measure($"{lines[^1]} {word}", scale) <= width)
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
        var viewport = _spriteBatch.GraphicsDevice.Viewport;
        var (width, height) = (viewport.Width / Scale, viewport.Height / Scale);
        var top = (height / 2) - 70;
        Rectangle(0, top, width, 140, Color.Black * 0.7f);
        CenteredText(title, width / 2f, top + 30, color, 6);
        CenteredText(subtitle, width / 2f, top + 95, Color.White, 2);
    }

    public void Dispose()
    {
        _spriteBatch.Dispose();
        _pixel.Dispose();
        _letters.Dispose();
    }

    private SpriteFontBase GetLetters(int scale)
    {
        // makes the smallest text a little larger, because it would be hard to read
        return _letters.GetFont(LetterSize * (scale == 1 ? 1.25f : scale) * Scale);
    }

    private void WriteLetters(string text, float x, float y, Color color, int scale)
    {
        var place = new Vector2(MathF.Round(x * Scale) / Scale, MathF.Round((y + (LetterTop * scale)) * Scale) / Scale);
        // is drawn at the pixels of the screen, and the batch makes everything larger
        _spriteBatch.DrawString(GetLetters(scale), text, place, color, scale: new Vector2(1 / Scale));
    }
}
