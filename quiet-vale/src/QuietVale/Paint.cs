using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace QuietVale;

/// <summary>
/// Makes a texture with other colors, so that one model shows several people, or the same tree in another season.
/// </summary>
public static class Paint
{
    /// <summary>
    /// A low saturation gives grey hair to the old people.
    /// </summary>
    public static Texture2D Apply(GraphicsDevice device, Texture2D source, Vector3 paint, float saturation)
    {
        var pixels = new Color[source.Width * source.Height];
        source.GetData(pixels);
        for (var i = 0; i < pixels.Length; i++)
        {
            var color = pixels[i].ToVector3();
            var grey = new Vector3(Vector3.Dot(color, new Vector3(0.3f, 0.59f, 0.11f)));
            pixels[i] = new Color(Vector3.Lerp(grey, color, saturation) * paint);
        }

        var texture = new Texture2D(device, source.Width, source.Height);
        texture.SetData(pixels);
        return texture;
    }
}
