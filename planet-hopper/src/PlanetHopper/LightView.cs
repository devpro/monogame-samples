using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit;

namespace PlanetHopper;

/// <summary>
/// Adds soft light to the picture: halos, pools of light on the ground, rays and far lights in the sky. Nothing flashes, and everything moves slowly.
/// </summary>
public sealed class LightView(Shapes shapes)
{
    private const float ViewRange = 85;

    // adds the color to the picture as it is, so that a dark color is a weak light
    private static readonly BlendState s_adding = new()
    {
        ColorSourceBlend = Blend.One,
        ColorDestinationBlend = Blend.One,
        AlphaSourceBlend = Blend.Zero,
        AlphaDestinationBlend = Blend.One
    };

    private Matrix _camera;
    private Vector3 _eye;

    public void Begin(Matrix view, Matrix projection)
    {
        _camera = Matrix.Invert(view);
        _eye = _camera.Translation;
        shapes.BlendState = s_adding;
        shapes.Begin(view, projection);
    }

    public void End()
    {
        shapes.End();
        shapes.BlendState = BlendState.Opaque;
    }

    /// <summary>
    /// Lights the air around a place.
    /// </summary>
    public void Halo(Vector3 center, float radius, Color color, float strength)
    {
        var light = Dim(center, color, strength);
        if (light != Color.Black)
        {
            // comes a little nearer, so that the thing in its middle does not cut it
            var near = center + (Vector3.Normalize(_eye - center) * MathF.Min(radius * 0.5f, 0.6f));
            shapes.Disc(near, _camera.Right * radius, _camera.Up * radius, light, Color.Black);
        }
    }

    /// <summary>
    /// Lights the ground around a place.
    /// </summary>
    public void Pool(Vector3 center, float radius, Color color, float strength)
    {
        var light = Dim(center, color, strength);
        if (light != Color.Black)
        {
            shapes.Disc(center + new Vector3(0, 0.05f, 0), radius, light, Color.Black);
        }
    }

    /// <summary>
    /// Draws a ray of light from above, which is wide at its foot and fades there.
    /// </summary>
    public void Ray(Vector3 top, Vector3 foot, float width, Color color, float strength)
    {
        var light = Dim(Vector3.Lerp(top, foot, 0.4f), color, strength);
        var side = Vector3.Cross(foot - top, _eye - top);
        if (light == Color.Black || side.LengthSquared() < 0.001f)
        {
            return;
        }

        side.Normalize();
        // fades at both ends and at both sides, because a sharp border looks like a blade
        (float Way, float Width, float Light)[] cuts = [(0, 0.5f, 0.3f), (0.3f, 0.7f, 1), (0.65f, 0.9f, 0.6f), (1, 1.1f, 0)];
        for (var i = 0; i < cuts.Length - 1; i++)
        {
            var (a, b) = (cuts[i], cuts[i + 1]);
            var (high, low) = (Vector3.Lerp(top, foot, a.Way), Vector3.Lerp(top, foot, b.Way));
            var (highLight, lowLight) = (new Color(light.ToVector3() * a.Light), new Color(light.ToVector3() * b.Light));
            for (var way = -1; way <= 1; way += 2)
            {
                var (highEdge, lowEdge) = (high + (side * width * a.Width * way), low + (side * width * b.Width * way));
                shapes.Triangle(high, highEdge, lowEdge, highLight, Color.Black, Color.Black);
                shapes.Triangle(high, lowEdge, low, highLight, Color.Black, lowLight);
            }
        }
    }

    /// <summary>
    /// Draws the two moons of the sky. The one that shines makes its stones solid.
    /// </summary>
    public void Moons(float amber)
    {
        Moon(new Vector3(-0.5f, 0.13f, -1), new Color(224, 168, 96), 0.25f + (0.75f * amber));
        Moon(new Vector3(0.46f, 0.17f, -1), new Color(112, 156, 224), 0.25f + (0.75f * (1 - amber)));

        void Moon(Vector3 way, Color color, float strength)
        {
            const float distance = 180;
            var center = _eye + (Vector3.Normalize(way) * distance);
            var (right, up) = (_camera.Right, _camera.Up);
            shapes.Disc(center, right * 34, up * 34, new Color(color.ToVector3() * 0.13f * strength), Color.Black);
            var disc = new Color(color.ToVector3() * 0.4f * strength);
            shapes.Disc(center, right * 10, up * 10, disc, new Color(disc.ToVector3() * 0.75f));
        }
    }

    /// <summary>
    /// Draws the northern lights as three curtains, which wave very slowly.
    /// </summary>
    public void Aurora(float time)
    {
        const int parts = 44;
        const float distance = 190;
        for (var curtain = 0; curtain < 3; curtain++)
        {
            var color = curtain switch { 0 => new Vector3(0.05f, 0.15f, 0.12f), 1 => new Vector3(0.05f, 0.12f, 0.15f), _ => new Vector3(0.1f, 0.07f, 0.15f) };
            for (var i = 0; i < parts; i++)
            {
                var (a, b) = (GetFoot(i), GetFoot(i + 1));
                var (lightA, lightB) = (GetLight(i), GetLight(i + 1));
                var up = new Vector3(0, 46 - (curtain * 8), 0);
                shapes.Triangle(a, b, b + up, lightA, lightB, Color.Black);
                shapes.Triangle(a, b + up, a + up, lightA, Color.Black, Color.Black);
                // fades down too, because a curtain with a sharp border looks like a wall
                var down = new Vector3(0, 12, 0);
                shapes.Triangle(a, b, b - down, lightA, lightB, Color.Black);
                shapes.Triangle(a, b - down, a - down, lightA, Color.Black, Color.Black);
            }

            Vector3 GetFoot(int i)
            {
                var angle = MathHelper.Lerp(-1.5f, 1.5f, i / (float)parts) + (curtain * 0.25f) + (MathF.Sin((i * 0.35f) + (time * 0.11f) + curtain) * 0.07f);
                var height = 16 + (curtain * 13) + (MathF.Sin((i * 0.24f) + (time * 0.08f)) * 5);
                return _eye + new Vector3(MathF.Sin(angle) * distance, height, -MathF.Cos(angle) * distance);
            }

            Color GetLight(int i)
            {
                var border = MathF.Sin(i * MathF.PI / parts);
                return new Color(color * border * (0.6f + (0.4f * MathF.Sin((i * 0.5f) - (time * 0.17f) + (curtain * 2)))));
            }
        }
    }

    /// <summary>
    /// Draws small lights that wander around the eye, such as fireflies or the living dust of the deep.
    /// </summary>
    public void Wanderers(float time, int count, Color color, float size)
    {
        const float box = 36;
        for (var i = 0; i < count; i++)
        {
            var place = new Vector3(i * 0.618f % 1, i * 0.414f % 1, i * 0.732f % 1) * box;
            place += new Vector3(MathF.Sin((time * 0.4f) + i), MathF.Sin((time * 0.53f) + (i * 2)) * 0.6f, MathF.Cos((time * 0.37f) + (i * 3))) * 1.2f;
            // keeps each light at its place in the world, and brings it back on the other side of the box
            var origin = _eye - new Vector3(box / 2);
            var center = origin + new Vector3(Wrap(place.X - origin.X), Wrap(place.Y - origin.Y), Wrap(place.Z - origin.Z));
            var distance = Vector3.Distance(center, _eye);
            var strength = MathHelper.Clamp((distance - 2) / 3, 0, 1) * MathHelper.Clamp(((box / 2) - distance) / 4, 0, 1) * (0.55f + (0.45f * MathF.Sin((time * 0.8f) + (i * 1.7f))));
            Halo(center, size, color, strength);
        }

        static float Wrap(float value)
        {
            return ((value % box) + box) % box;
        }
    }

    private Color Dim(Vector3 place, Color color, float strength)
    {
        // fades with the distance, because the mist cannot hide a light that is added
        var share = strength * MathHelper.Clamp(1 - (Vector3.Distance(place, _eye) / ViewRange), 0, 1);
        return share <= 0.004f ? Color.Black : new Color(color.ToVector3() * share);
    }
}
