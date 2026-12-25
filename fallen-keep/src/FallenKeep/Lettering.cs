using System.Globalization;
using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace FallenKeep;

/// <summary>
/// Writes sharp letters at the size of the screen, over the finished picture. A unit is a pixel of a screen with 720 lines.
/// </summary>
public sealed class Lettering : IDisposable
{
    private const float DesignHeight = 720;

    private readonly GraphicsDevice _device;
    private readonly SpriteBatch _batch;
    private readonly Texture2D _pixel;
    private readonly FontSystem _fonts = new();

    public Lettering(GraphicsDevice device, string assets)
    {
        _device = device;
        _batch = new SpriteBatch(device);
        _pixel = Images.CreatePlain(device, Color.White);
        _fonts.AddFont(File.ReadAllBytes(Path.Combine(assets, "Fonts/Cinzel.ttf")));
    }

    private float Scale => _device.Viewport.Height / DesignHeight;

    private float Middle => _device.Viewport.Width / 2f;

    /// <summary>
    /// Writes the name of a place in the middle, over a thin line.
    /// </summary>
    public void ShowPlace(string name, float strength)
    {
        var font = _fonts.GetFont(52 * Scale);
        var size = font.MeasureString(name, characterSpacing: 5 * Scale);
        var place = new Vector2(MathF.Round(Middle - (size.X / 2)), MathF.Round(205 * Scale));
        var color = new Color(238, 226, 196) * strength;
        _batch.Begin();
        // darkens the edge of the letters, because the sky behind them is bright
        foreach (var shift in new Vector2[] { new(2, 2), new(-1, 1), new(1, -1), new(0, 3) })
        {
            _batch.DrawString(font, name, place + (shift * Scale), new Color(20, 18, 16) * (strength * 0.45f), characterSpacing: 5 * Scale);
        }

        _batch.DrawString(font, name, place, color, characterSpacing: 5 * Scale);
        var width = size.X * 0.8f;
        _batch.Draw(_pixel, new Rectangle((int)(Middle - (width / 2)), (int)(278 * Scale), (int)width, Math.Max(1, (int)(1.5f * Scale))), color * 0.8f);
        _batch.End();
    }

    /// <summary>
    /// Writes a help on a plain band at the bottom.
    /// </summary>
    public void ShowHint(string text)
    {
        var font = _fonts.GetFont(19 * Scale);
        var size = font.MeasureString(text);
        var (width, height) = (size.X + (56 * Scale), 40 * Scale);
        var top = _device.Viewport.Height - (72 * Scale);
        _batch.Begin();
        _batch.Draw(_pixel, new Rectangle((int)(Middle - (width / 2)), (int)top, (int)width, (int)height), new Color(14, 15, 18) * 0.88f);
        _batch.DrawString(font, text, new Vector2(MathF.Round(Middle - (size.X / 2)), MathF.Round(top + ((height - size.Y) / 2))), new Color(232, 222, 196));
        _batch.End();
    }

    /// <summary>
    /// Shows a bar on a plain ground. The place is its left top corner, in units.
    /// </summary>
    public void ShowBar(Vector2 place, float width, float height, float share, Color color)
    {
        _batch.Begin();
        Fill(place - new Vector2(2), width + 4, height + 4, new Color(12, 13, 15) * 0.8f);
        Fill(place, width * MathHelper.Clamp(share, 0, 1), height, color);
        _batch.End();
    }

    /// <summary>
    /// Shows a small health bar over the head of a foe, at a pixel of the screen.
    /// </summary>
    public void ShowFoeBar(Vector2 pixel, float share)
    {
        ShowBar((pixel / Scale) - new Vector2(34, 0), 68, 4, share, new Color(150, 42, 36));
    }

    /// <summary>
    /// Marks the foe that the view follows with a small pale diamond.
    /// </summary>
    public void ShowMark(Vector2 pixel)
    {
        _batch.Begin();
        foreach (var (size, color) in new[] { (11f, new Color(14, 15, 18) * 0.7f), (7f, new Color(236, 226, 200)) })
        {
            _batch.Draw(_pixel, pixel, null, color, MathHelper.PiOver4, new Vector2(0.5f), size * Scale, SpriteEffects.None, 0);
        }

        _batch.End();
    }

    /// <summary>
    /// Points at a foe who can be stabbed now, with a small red arrow that does not move.
    /// </summary>
    public void ShowPointer(Vector2 pixel)
    {
        _batch.Begin();
        foreach (var (size, color) in new[] { (13, new Color(14, 15, 18) * 0.7f), (9, new Color(222, 48, 36)) })
        {
            var half = (int)MathF.Round(size * Scale);
            for (var row = 0; row < half; row++)
            {
                // keeps the same border on each side of the red part
                var place = new Vector2(MathF.Round(pixel.X) - (half - row), MathF.Round(pixel.Y) - (half / 2) + row);
                _batch.Draw(_pixel, place, null, color, 0, Vector2.Zero, new Vector2(2 * (half - row), 1), SpriteEffects.None, 0);
            }
        }

        _batch.End();
    }

    /// <summary>
    /// Shows the guardian at the bottom, with his name over his bar.
    /// </summary>
    public void ShowGuardian(string name, float share)
    {
        var left = (Middle / Scale) - 260;
        Write(name, new Vector2(left, 604), 21, new Color(238, 226, 196), true);
        ShowBar(new Vector2(left, 634), 520, 8, share, new Color(150, 42, 36));
    }

    /// <summary>
    /// Shows the souls that the knight carries, in the right corner at the bottom.
    /// </summary>
    public void ShowSouls(int souls)
    {
        var text = souls.ToString("N0", CultureInfo.InvariantCulture);
        var width = _fonts.GetFont(22 * Scale).MeasureString(text).X / Scale;
        var right = (_device.Viewport.Width / Scale) - 36;
        _batch.Begin();
        Fill(new Vector2(right - width - 52, 662), width + 64, 36, new Color(14, 15, 18) * 0.8f);
        _batch.Draw(_pixel, new Vector2(right - width - 30, 680) * Scale, null, new Color(150, 214, 196), MathHelper.PiOver4, new Vector2(0.5f), 9 * Scale, SpriteEffects.None, 0);
        _batch.End();
        Write(text, new Vector2(right - width, 669), 22, new Color(238, 226, 196));
    }

    /// <summary>
    /// Shows how many pictures are drawn in a second, in the corner that nothing else uses.
    /// </summary>
    public void ShowRate(int rate)
    {
        Write($"{rate} FPS", new Vector2((_device.Viewport.Width / Scale) - 100, 32), 17, new Color(232, 222, 196), true);
    }

    /// <summary>
    /// Shows a menu in a plain panel, with the note of the marked line under the list.
    /// </summary>
    /// <param name="keys">Names the buttons that work in the menu.</param>
    /// <param name="isAside">Tells if the panel stands on the left, and not in the middle.</param>
    public void ShowMenu(Menu menu, IReadOnlyList<(string Name, string Use)> help, string keys, bool isAside)
    {
        const float width = 500;
        var hasNotes = menu.Lines.Any(line => line.Note.Length > 0);
        // keeps the panel as high as its longest note, so that it does not jump from line to line
        var notes = hasNotes ? 20 + (22 * menu.Lines.Max(line => line.Note.Split('\n').Length)) : 0;
        var list = menu.Lines.Count * 38;
        var height = 118 + list + notes + (help.Count > 0 ? 18 + (help.Count * 25) : 0);
        // leaves the middle free while the knight sits at a fire
        var (left, top) = (isAside ? 34 : (Middle / Scale) - (width / 2), (DesignHeight - height) / 2f);
        _batch.Begin();
        Fill(new Vector2(left, top), width, height, new Color(14, 15, 18) * 0.9f);
        _batch.End();
        Write(menu.Title, new Vector2(left + 36, top + 26), 27, new Color(238, 226, 196));
        for (var i = 0; i < menu.Lines.Count; i++)
        {
            var (line, place) = (menu.Lines[i], new Vector2(left + 36, top + 82 + (i * 38)));
            if (i == menu.Index)
            {
                _batch.Begin();
                Fill(place - new Vector2(14, 5), width - 44, 33, line.IsOpen ? new Color(92, 74, 44) : new Color(48, 46, 44));
                _batch.End();
            }

            var color = !line.IsOpen ? new Color(136, 131, 120) : i == menu.Index ? new Color(255, 246, 220) : new Color(190, 184, 166);
            Write(line.Label, place, 19, color);
            var end = _fonts.GetFont(17 * Scale).MeasureString(line.Value).X / Scale;
            Write(line.Value, new Vector2(left + width - 36 - end, place.Y + 1), 17, color);
        }

        var foot = top + 88 + list;
        if (hasNotes)
        {
            foreach (var (row, text) in menu.Lines[menu.Index].Note.Split('\n').Index())
            {
                Write(text, new Vector2(left + 36, foot + (row * 22)), 16, new Color(222, 200, 150));
            }

            foot += notes;
        }

        for (var i = 0; i < help.Count; i++)
        {
            var place = new Vector2(left + 36, foot + (i * 25));
            Write(help[i].Name, place, 15, new Color(222, 200, 150));
            Write(help[i].Use, place + new Vector2(190, 0), 15, new Color(196, 190, 174));
        }

        Write(keys, new Vector2(left + 36, top + height - 32), 14, new Color(150, 145, 132));
    }

    public void Write(string text, Vector2 place, float size, Color color, bool hasShadow = false)
    {
        var font = _fonts.GetFont(size * Scale);
        var pixel = new Vector2(MathF.Round(place.X * Scale), MathF.Round(place.Y * Scale));
        _batch.Begin();
        if (hasShadow)
        {
            _batch.DrawString(font, text, pixel + new Vector2(1.5f * Scale), new Color(14, 13, 12) * 0.8f);
        }

        _batch.DrawString(font, text, pixel, color);
        _batch.End();
    }

    private void Fill(Vector2 place, float width, float height, Color color)
    {
        _batch.Draw(_pixel, new Rectangle((int)(place.X * Scale), (int)(place.Y * Scale), (int)(width * Scale), Math.Max(1, (int)(height * Scale))), color);
    }

    public void Dispose()
    {
        _fonts.Dispose();
        _pixel.Dispose();
        _batch.Dispose();
    }
}
