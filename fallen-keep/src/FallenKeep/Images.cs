using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StbImageSharp;

namespace FallenKeep;

/// <summary>
/// Loads and paints the images, with their smaller copies, without which far stones would flicker.
/// </summary>
public static class Images
{
    // is the width up to which an image always keeps its size
    private const int SmallSize = 1024;

    /// <summary>
    /// Loads many images, several at once, because the start would wait for them longer than for all the rest.
    /// </summary>
    /// <param name="isFine">Tells if a large image keeps its size, or only half of it.</param>
    public static IEnumerable<Texture2D> LoadMany(GraphicsDevice device, IEnumerable<byte[]> images, bool isFine)
    {
        // goes on by small groups, because an open image takes many times the memory of its file
        foreach (var group in images.Chunk(8))
        {
            foreach (var image in group.AsParallel().AsOrdered().Select(Open).ToList())
            {
                using var source = new Texture2D(device, image.Width, image.Height);
                source.SetData(image.Data);
                yield return AddCopies(device, source, isFine || source.Width <= SmallSize ? 1 : 2);
            }
        }
    }

    private static ImageResult Open(byte[] file)
    {
        var image = ImageResult.FromMemory(file, ColorComponents.RedGreenBlueAlpha);
        // takes the color out of the clear pixels, which would show at the border of a hole
        var pixels = MemoryMarshal.Cast<byte, uint>(image.Data.AsSpan());
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = pixels[i] >> 24 == 0 ? 0 : pixels[i];
        }

        return image;
    }

    public static Texture2D CreatePlain(GraphicsDevice device, Color color)
    {
        var texture = new Texture2D(device, 1, 1);
        texture.SetData([color]);
        return texture;
    }

    /// <summary>
    /// Paints soft spots of many sizes, without a seam. The clouds, the mist and the stains of the stone all come from it.
    /// </summary>
    public static Texture2D PaintNoise(GraphicsDevice device)
    {
        const int size = 512;
        var pixels = new Color[size * size];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var (value, share, total) = (0f, 1f, 0f);
                for (var period = 4; period <= 128; period *= 2)
                {
                    value += Noise.GetTiled(x * period / (float)size, y * period / (float)size, period) * share;
                    total += share;
                    share *= 0.55f;
                }

                // spreads the values, because a sum of many always stays close to the middle
                var level = MathHelper.Clamp((((value / total) - 0.5f) * 1.7f) + 0.5f, 0, 1);
                pixels[(y * size) + x] = new Color(level, level, level);
            }
        }

        using var source = new Texture2D(device, size, size);
        source.SetData(pixels);
        return AddCopies(device, source);
    }

    /// <summary>
    /// Paints a bunch of small leaves on a clear ground.
    /// </summary>
    public static Texture2D PaintLeaves(GraphicsDevice device)
    {
        const int size = 256;
        var random = new Random(4);
        // starts from the color of a leaf without its cover, so that the edges stay clean in the small copies
        var pixels = Enumerable.Repeat(new Color(190, 175, 120, 0), size * size).ToArray();
        for (var i = 0; i < 95; i++)
        {
            var angle = random.NextSingle() * MathHelper.TwoPi;
            var center = new Vector2(size / 2f) + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * MathF.Sqrt(random.NextSingle()) * size * 0.42f);
            var turn = random.NextSingle() * MathHelper.TwoPi;
            var way = new Vector2(MathF.Cos(turn), MathF.Sin(turn));
            var length = 13 + (random.NextSingle() * 9);
            var light = 0.6f + (random.NextSingle() * 0.4f);
            for (var y = -24; y <= 24; y++)
            {
                for (var x = -24; x <= 24; x++)
                {
                    var (along, across) = (Vector2.Dot(new Vector2(x, y), way) / length, Vector2.Dot(new Vector2(x, y), new Vector2(-way.Y, way.X)));
                    var width = (1 - (along * along)) * length * 0.42f;
                    var (pixelX, pixelY) = ((int)center.X + x, (int)center.Y + y);
                    if (MathF.Abs(along) < 1 && MathF.Abs(across) < width && pixelX is >= 0 and < size && pixelY is >= 0 and < size)
                    {
                        var shade = light * (MathF.Abs(across) < 0.8f ? 0.78f : 1);
                        pixels[(pixelY * size) + pixelX] = new Color(shade, shade * 0.95f, shade * 0.72f, 1f);
                    }
                }
            }
        }

        using var source = new Texture2D(device, size, size);
        source.SetData(pixels);
        return AddCopies(device, source);
    }

    /// <summary>
    /// Paints an old banner: a dark red cloth with a pale veiled crown, and a torn end.
    /// </summary>
    public static Texture2D PaintBanner(GraphicsDevice device)
    {
        const int width = 256;
        const int height = 768;
        var pixels = new Color[width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var (across, down) = ((x / (float)width * 2) - 1, y / (float)height);
                var stain = Noise.Get(x * 0.02f, y * 0.012f);
                var thread = 0.92f + (0.08f * MathF.Sin(x * 1.9f) * MathF.Sin(y * 1.7f));
                var color = Vector3.Lerp(new Vector3(0.33f, 0.07f, 0.06f), new Vector3(0.20f, 0.10f, 0.08f), stain) * thread;
                var border = MathF.Abs(MathF.Abs(across) - 0.84f) < 0.035f;
                // draws a crown of five points over a long drop, as a face behind a veil
                var (signX, signY) = (across / 0.5f, (down - 0.34f) / 0.16f);
                var drop = MathF.Abs(MathF.Sqrt((signX * signX) + (signY * signY * (signY > 0 ? 0.45f : 1.4f))) - 0.8f) < 0.09f && signY > -0.75f;
                var point = MathF.Abs((((signX + 1) * 2.5f) % 1) - 0.5f) * 2;
                var crown = MathF.Abs(signX) < 1 && signY > -1.75f + (point * 0.55f) && signY < -1;
                if (border || drop || crown || (MathF.Abs(across) < 0.035f && signY is > -0.6f and < 1.9f))
                {
                    color = Vector3.Lerp(color, new Vector3(0.62f, 0.53f, 0.36f) * thread, 0.4f + (stain * 0.5f));
                }

                // tears the end and opens some holes
                var torn = 0.80f + (0.2f * Noise.Get(x * 0.045f, 3)) - (0.09f * Noise.Get(x * 0.17f, 9));
                var isGone = down > torn || (Noise.Get((x * 0.035f) + 50, y * 0.028f) > 0.80f && down > 0.3f);
                pixels[(y * width) + x] = new Color(color.X, color.Y, color.Z, isGone ? 0f : 1f);
            }
        }

        using var source = new Texture2D(device, width, height);
        source.SetData(pixels);
        return AddCopies(device, source);
    }

    /// <summary>
    /// Lets the graphics card make the smaller copies, because the images are many and large.
    /// </summary>
    private static RenderTarget2D AddCopies(GraphicsDevice device, Texture2D source, int divisor = 1)
    {
        var target = new RenderTarget2D(
            device, source.Width / divisor, source.Height / divisor, true, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        using var batch = new SpriteBatch(device);
        device.SetRenderTarget(target);
        batch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, divisor == 1 ? SamplerState.PointClamp : SamplerState.LinearClamp);
        batch.Draw(source, target.Bounds, Color.White);
        batch.End();
        device.SetRenderTarget(null);
        return target;
    }
}
