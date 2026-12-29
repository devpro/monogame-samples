using Microsoft.Xna.Framework;

namespace LanternSky;

/// <summary>
/// The pixels of a TGA file in true color, from its top. MonoGame reads this format in its content pipeline only.
/// </summary>
public sealed record TgaImage(int Width, int Height, Color[] Pixels)
{
    private const int HeaderSize = 18;
    private const int Plain = 2;
    private const int Packed = 10;

    public static TgaImage Parse(byte[] data)
    {
        var (kind, size) = (data[2], data[16] / 8);
        if (kind is not (Plain or Packed) || size is not (3 or 4))
        {
            throw new InvalidDataException("The TGA file is not in true color.");
        }

        var (width, height) = (data[12] | (data[13] << 8), data[14] | (data[15] << 8));
        var pixels = new Color[width * height];
        var place = HeaderSize + data[0];
        for (var i = 0; i < pixels.Length;)
        {
            var (count, isRun) = (1, false);
            if (kind == Packed)
            {
                (count, isRun) = ((data[place] & 127) + 1, data[place] > 127);
                place++;
            }

            for (var j = 0; j < count; j++, i++)
            {
                // leaves the alpha out, because the ship has no hole
                pixels[i] = new Color(data[place + 2], data[place + 1], data[place]);
                place += isRun && j < count - 1 ? 0 : size;
            }
        }

        var startsAtTop = (data[17] & 32) != 0;
        return new TgaImage(width, height, startsAtTop ? pixels : [.. Enumerable.Range(0, height).Reverse().SelectMany(row => pixels.Skip(row * width).Take(width))]);
    }

    /// <summary>
    /// Makes the same image in half the size, for a ship that is far away.
    /// </summary>
    public TgaImage Halve()
    {
        var (width, height) = (Math.Max(1, Width / 2), Math.Max(1, Height / 2));
        var pixels = new Color[width * height];
        for (var i = 0; i < pixels.Length; i++)
        {
            var (x, y) = (i % width * 2, i / width * 2);
            var (right, low) = (Math.Min(x + 1, Width - 1), Math.Min(y + 1, Height - 1));
            var sum = Pixels[(y * Width) + x].ToVector3() + Pixels[(y * Width) + right].ToVector3()
                + Pixels[(low * Width) + x].ToVector3() + Pixels[(low * Width) + right].ToVector3();
            pixels[i] = new Color(sum / 4);
        }

        return new TgaImage(width, height, pixels);
    }
}
