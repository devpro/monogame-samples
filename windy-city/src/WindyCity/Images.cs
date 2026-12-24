using System.Security.Cryptography;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace WindyCity;

/// <summary>
/// Loads and paints the images of the city, with their smaller copies, without which the far ground would flicker.
/// </summary>
public static class Images
{
    private static readonly Dictionary<string, Texture2D> s_loaded = [];

    public static Texture2D Load(GraphicsDevice device, string path)
    {
        return Load(device, File.ReadAllBytes(path));
    }

    public static Texture2D Load(GraphicsDevice device, byte[] image)
    {
        // reads an image once, because the cars share those of their tyres, their seats and their lamps
        var key = Convert.ToHexString(SHA256.HashData(image));
        if (s_loaded.TryGetValue(key, out var loaded) && !loaded.IsDisposed)
        {
            return loaded;
        }

        using var stream = new MemoryStream(image);
        using var source = Texture2D.FromStream(device, stream);
        // lets the graphics card make the smaller copies, because the images of the models are many and large
        var target = new RenderTarget2D(device, source.Width, source.Height, true, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        using var batch = new SpriteBatch(device);
        device.SetRenderTarget(target);
        batch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.PointClamp);
        batch.Draw(source, Vector2.Zero, Color.White);
        batch.End();
        device.SetRenderTarget(null);
        s_loaded[key] = target;
        return target;
    }

    /// <summary>
    /// Tells if other models may use an image too, so that nobody frees it alone.
    /// </summary>
    public static bool IsShared(Texture2D image)
    {
        return s_loaded.ContainsValue(image);
    }

    /// <summary>
    /// Frees the images of all the models, at the end of the game.
    /// </summary>
    public static void Release()
    {
        foreach (var image in s_loaded.Values)
        {
            image.Dispose();
        }

        s_loaded.Clear();
    }

    /// <summary>
    /// Gets the light that brings the middle color of an image to one, so that the color of a wall is chosen apart from its material.
    /// </summary>
    public static Vector3 GetBalance(Texture2D texture)
    {
        var pixel = new Color[1];
        texture.GetData(texture.LevelCount - 1, null, pixel, 0, 1);
        var color = pixel[0].ToVector3();
        return new Vector3(1 / Light(color.X), 1 / Light(color.Y), 1 / Light(color.Z));

        static float Light(float value)
        {
            return MathF.Max(0.02f, MathF.Pow(value, 2.2f));
        }
    }

    /// <summary>
    /// Paints the light that the street lamps throw on the ground, seen from above. The shader reads it once for each pixel, however many lamps there are.
    /// </summary>
    public static Texture2D PaintLamps(GraphicsDevice device, IReadOnlyList<Vector2> lamps, Vector2 low, Vector2 high)
    {
        const int size = 2048;
        const float reach = 24;
        var step = (high - low) / size;
        var light = new float[size * size];
        foreach (var lamp in lamps)
        {
            var (first, last) = ((lamp - low - new Vector2(reach)) / step, (lamp - low + new Vector2(reach)) / step);
            for (var y = Math.Max(0, (int)first.Y); y <= Math.Min(size - 1, (int)last.Y); y++)
            {
                for (var x = Math.Max(0, (int)first.X); x <= Math.Min(size - 1, (int)last.X); x++)
                {
                    var distance = Vector2.Distance(low + (new Vector2(x + 0.5f, y + 0.5f) * step), lamp);
                    light[(y * size) + x] += MathF.Pow(1 + (distance * distance / 90), -1.5f) * MathHelper.Clamp((reach - distance) / 8, 0, 1);
                }
            }
        }

        var texture = new Texture2D(device, size, size);
        // bends the sum under one, because lamps that stand close would be too bright together
        texture.SetData([.. light.Select(value => new Color(new Vector3(1 - MathF.Exp(-1.1f * value))))]);
        return texture;
    }

    /// <summary>
    /// Paints a bunch of leaves, with holes between them.
    /// </summary>
    public static Texture2D PaintLeaves(GraphicsDevice device)
    {
        const int size = 128;
        var random = new Random(5);
        var pixels = new Color[size * size];
        for (var leaf = 0; leaf < 230; leaf++)
        {
            var angle = random.NextSingle() * MathHelper.TwoPi;
            var center = new Vector2(size / 2f) + (Car.GetForward(angle) * MathF.Sqrt(random.NextSingle()) * 52);
            var along = Car.GetForward(random.NextSingle() * MathHelper.TwoPi);
            var light = 0.62f + (random.NextSingle() * 0.38f);
            for (var y = -9; y <= 9; y++)
            {
                for (var x = -9; x <= 9; x++)
                {
                    var offset = new Vector2(x, y);
                    var (length, width) = (Vector2.Dot(offset, along) / 8, Vector2.Dot(offset, new Vector2(-along.Y, along.X)) / 3.6f);
                    var place = center + offset;
                    if ((length * length) + (width * width) < 1 && place.X is >= 0 and < size && place.Y is >= 0 and < size)
                    {
                        pixels[((int)place.Y * size) + (int)place.X] = new Color(light, light, light, 1);
                    }
                }
            }
        }

        return Create(device, pixels, size);
    }

    private static Texture2D Create(GraphicsDevice device, Color[] pixels, int width)
    {
        var height = pixels.Length / width;
        var texture = new Texture2D(device, width, height, true, SurfaceFormat.Color);
        for (var level = 0; level < texture.LevelCount; level++)
        {
            texture.SetData(level, null, pixels, 0, width * height);
            var (source, sourceWidth, sourceHeight) = (pixels, width, height);
            (width, height) = (Math.Max(1, width / 2), Math.Max(1, height / 2));
            pixels = new Color[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var (right, bottom) = (Math.Min((x * 2) + 1, sourceWidth - 1), Math.Min((y * 2) + 1, sourceHeight - 1));
                    var (a, b) = (source[(y * 2 * sourceWidth) + (x * 2)], source[(y * 2 * sourceWidth) + right]);
                    var (c, d) = (source[(bottom * sourceWidth) + (x * 2)], source[(bottom * sourceWidth) + right]);
                    pixels[(y * width) + x] = new Color((a.R + b.R + c.R + d.R) / 4, (a.G + b.G + c.G + d.G) / 4, (a.B + b.B + c.B + d.B) / 4, (a.A + b.A + c.A + d.A) / 4);
                }
            }
        }

        return texture;
    }
}
