using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SampleKit;

/// <summary>
/// Draws text and rectangles over the 3D scene, with a 5x7 pixel font that needs no asset file.
/// </summary>
public sealed class Hud : IDisposable
{
    public const int LineHeight = 10;

    private const int DesignHeight = 720;
    private const char FirstGlyph = ' ';
    private const char LastGlyph = 'z';
    private const int GlyphWidth = 5;
    private const int GlyphHeight = 8;
    private const int Advance = GlyphWidth + 1;

    // holds one byte per column, with the top pixel in the lowest bit
    private const string Glyphs =
        "0000000000" + "00005F0000" + "0007000700" + "147F147F14" + "242A7F2A12" + "2313086462" + "3649562050" + "0008070300"
        + "001C224100" + "0041221C00" + "2A1C7F1C2A" + "08083E0808" + "0080703000" + "0808080808" + "0000606000" + "2010080402"
        + "3E5149453E" + "00427F4000" + "7249494946" + "2141494D33" + "1814127F10" + "2745454539" + "3C4A494931" + "4121110907"
        + "3649494936" + "464949291E" + "0000140000" + "0040340000" + "0008142241" + "1414141414" + "0041221408" + "0201590906"
        + "3E415D594E" + "7C1211127C" + "7F49494936" + "3E41414122" + "7F4141413E" + "7F49494941" + "7F09090901" + "3E41415173"
        + "7F0808087F" + "00417F4100" + "2040413F01" + "7F08142241" + "7F40404040" + "7F021C027F" + "7F0408107F" + "3E4141413E"
        + "7F09090906" + "3E4151215E" + "7F09192946" + "2649494932" + "03017F0103" + "3F4040403F" + "1F2040201F" + "3F4038403F"
        + "6314081463" + "0304780403" + "6159494D43"
        // skips the six signs that stand between the capitals and the small letters
        + "000000000000000000000000000000" + "000000000000000000000000000000"
        + "2054545478" + "7F48444438" + "3844444420" + "384444487F" + "3854545418" + "087E090102" + "18A4A4A47C" + "7F08040478"
        + "00447D4000" + "4080847D00" + "7F10284400" + "00417F4000" + "7C04180478" + "7C08040478" + "3844444438" + "FC24242418"
        + "18242418FC" + "7C08040408" + "4854545420" + "043F444020" + "3C4040207C" + "1C2040201C" + "3C4030403C" + "4428102844"
        + "1CA0A0A07C" + "4464544C44";

    private readonly SpriteBatch _spriteBatch;
    private readonly Texture2D _pixel;
    private readonly Texture2D _font;

    public Hud(GraphicsDevice device)
    {
        _spriteBatch = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);

        var columns = Convert.FromHexString(Glyphs);
        var pixels = new Color[columns.Length * GlyphHeight];
        for (var x = 0; x < columns.Length; x++)
        {
            for (var y = 0; y < GlyphHeight; y++)
            {
                pixels[(y * columns.Length) + x] = (columns[x] >> y & 1) == 1 ? Color.White : Color.Transparent;
            }
        }

        _font = new Texture2D(device, columns.Length, GlyphHeight);
        _font.SetData(pixels);
    }

    /// <summary>
    /// Gets the size of a HUD unit in pixels. Stays a whole number, so that the font is sharp on a large screen.
    /// </summary>
    public int Scale => Math.Max(1, _spriteBatch.GraphicsDevice.Viewport.Height / DesignHeight);

    public static int Measure(string text, int scale)
    {
        return ((text.Length * Advance) - 1) * scale;
    }

    public void Begin()
    {
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Matrix.CreateScale(Scale));
    }

    public void End()
    {
        _spriteBatch.End();
    }

    public void Rectangle(float x, float y, float width, float height, Color color)
    {
        _spriteBatch.Draw(_pixel, new Vector2(x, y), null, color, 0, Vector2.Zero, new Vector2(width, height), SpriteEffects.None, 0);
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
        // follows the strength of the color, so that a text can fade with its shadow
        WriteText(text, x + scale, y + scale, Color.Black * (0.7f * color.A / byte.MaxValue), scale);
        WriteText(text, x, y, color, scale);
    }

    public void CenteredText(string text, float centerX, float y, Color color, int scale = 2)
    {
        Text(text, MathF.Round(centerX - (Measure(text, scale) / 2f)), y, color, scale);
    }

    /// <summary>
    /// Writes a text with its small letters, which are easier to read in a long sentence.
    /// </summary>
    public void Prose(string text, float x, float y, Color color, int scale = 3)
    {
        // stays on whole units, because half of one shows a piece of the next letter
        (x, y) = (MathF.Round(x), MathF.Round(y));
        WriteGlyphs(text, x + scale, y + scale, Color.Black * (0.7f * color.A / byte.MaxValue), scale);
        WriteGlyphs(text, x, y, color, scale);
    }

    /// <summary>
    /// Cuts a text into lines between its words.
    /// </summary>
    public static IReadOnlyList<string> Wrap(string text, float width, int scale)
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
        _font.Dispose();
    }

    private void WriteText(string text, float x, float y, Color color, int scale)
    {
        WriteGlyphs(text.ToUpperInvariant(), x, y, color, scale);
    }

    private void WriteGlyphs(string text, float x, float y, Color color, int scale)
    {
        foreach (var character in text)
        {
            var glyph = character is >= FirstGlyph and <= LastGlyph ? character : '?';
            var source = new Rectangle((glyph - FirstGlyph) * GlyphWidth, 0, GlyphWidth, GlyphHeight);
            _spriteBatch.Draw(_font, new Vector2(x, y), source, color, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
            x += Advance * scale;
        }
    }
}
