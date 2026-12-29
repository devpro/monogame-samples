using Microsoft.Xna.Framework;
using SampleKit.Drawing;

namespace LanternSky;

/// <summary>
/// The light and the colors of a region.
/// </summary>
public sealed record Look(Sky Sky, Vector3 SunColor, Vector3 Ambient, Color Water, Color Shallow, float FogStart, float FogEnd, Vector3 PlanetWay, Color PlanetColor)
{
    public WeatherKind Weather { get; init; }

    /// <summary>Gets the color of the bands of the towers and of the roofs.</summary>
    public Color Roof { get; init; } = new(126, 72, 62);

    /// <summary>Gets the light of the water at the shores, or the heat of the lava.</summary>
    public Vector3 Shine { get; init; }

    public float Wet { get; init; }

    /// <summary>Gets how strong the lanterns light the ground. They count for more in the dark.</summary>
    public float Lamp { get; init; } = 0.7f;

    /// <summary>Gets the tone from which things glow.</summary>
    public float GlowStart { get; init; } = 0.95f;

    public static Look Get(RegionKind kind)
    {
        return kind switch
        {
            RegionKind.Sea => new Look(
                new Sky(new Color(214, 172, 150), new Color(74, 104, 156))
                {
                    Light = new Color(92, 54, 26),
                    SunWay = new Vector3(0.62f, 0.4f, -1),
                    CloudColor = new Color(236, 196, 178),
                    Clouds = 0.5f,
                    Stars = 0.12f
                },
                new Vector3(1.2f, 0.88f, 0.6f), new Vector3(0.44f, 0.5f, 0.62f), new Color(18, 62, 84), new Color(64, 150, 146), 700, 5200,
                new Vector3(-0.62f, 0.42f, -1), new Color(206, 170, 164)),
            RegionKind.Canyon => new Look(
                new Sky(new Color(222, 164, 118), new Color(96, 98, 140))
                {
                    Light = new Color(84, 44, 18),
                    SunWay = new Vector3(-0.9f, 0.46f, -0.75f),
                    CloudColor = new Color(238, 188, 156),
                    Clouds = 0.35f,
                    Stars = 0.1f
                },
                new Vector3(1.08f, 0.76f, 0.48f), new Vector3(0.42f, 0.36f, 0.46f), new Color(40, 78, 76), new Color(116, 138, 112), 500, 4200,
                new Vector3(0.7f, 0.5f, -0.9f), new Color(196, 158, 170)),
            RegionKind.Rain => new Look(
                new Sky(new Color(146, 168, 170), new Color(84, 104, 118))
                {
                    Light = new Color(38, 38, 28),
                    SunWay = new Vector3(-0.4f, 0.75f, -0.8f),
                    CloudColor = new Color(172, 186, 190),
                    Clouds = 0.95f
                },
                new Vector3(0.52f, 0.56f, 0.52f), new Vector3(0.62f, 0.7f, 0.72f), new Color(30, 84, 74), new Color(84, 140, 112), 120, 2500,
                new Vector3(0, -1, 0.1f), Color.Gray)
            { Weather = WeatherKind.Rain, Wet = 0.75f, Lamp = 1, Roof = new Color(66, 92, 96) },
            RegionKind.Blossom => new Look(
                new Sky(new Color(226, 196, 186), new Color(104, 142, 184))
                {
                    Light = new Color(78, 54, 30),
                    SunWay = new Vector3(-0.7f, 0.52f, -0.9f),
                    CloudColor = new Color(246, 222, 218),
                    Clouds = 0.55f
                },
                new Vector3(1.12f, 0.92f, 0.72f), new Vector3(0.52f, 0.54f, 0.62f), new Color(38, 96, 116), new Color(108, 170, 164), 600, 4600,
                new Vector3(0.75f, 0.45f, -0.9f), new Color(214, 188, 204))
            { Weather = WeatherKind.Petals, Roof = new Color(66, 82, 118) },
            RegionKind.Night => new Look(
                new Sky(new Color(38, 58, 92), new Color(8, 12, 38))
                {
                    Light = new Color(30, 40, 58),
                    SunWay = new Vector3(-0.42f, 0.5f, -1),
                    CloudColor = new Color(46, 120, 150),
                    Stars = 1,
                    Mist = 0.8f
                },
                new Vector3(0.44f, 0.55f, 0.78f), new Vector3(0.26f, 0.34f, 0.52f), new Color(12, 34, 56), new Color(20, 70, 84), 300, 3600,
                new Vector3(-0.42f, 0.5f, -1), new Color(206, 216, 232))
            {
                Weather = WeatherKind.Fireflies,
                Shine = new Vector3(0.04f, 0.26f, 0.32f),
                Lamp = 1.5f,
                GlowStart = 0.62f,
                Roof = new Color(70, 62, 112)
            },
            RegionKind.Ember => new Look(
                new Sky(new Color(164, 96, 82), new Color(48, 44, 78))
                {
                    Light = new Color(70, 26, 8),
                    SunWay = new Vector3(0.8f, 0.4f, -0.8f),
                    CloudColor = new Color(92, 58, 58),
                    Clouds = 0.6f,
                    Stars = 0.2f
                },
                new Vector3(0.98f, 0.68f, 0.52f), new Vector3(0.46f, 0.42f, 0.54f), new Color(44, 28, 28), new Color(60, 32, 26), 300, 3700,
                new Vector3(-0.6f, 0.5f, -1), new Color(196, 124, 108))
            {
                Weather = WeatherKind.Embers,
                Shine = new Vector3(0.9f, 0.31f, 0.07f),
                Lamp = 1.1f,
                GlowStart = 0.72f,
                Roof = new Color(94, 60, 72)
            },
            RegionKind.Snow => new Look(
                new Sky(new Color(132, 134, 178), new Color(30, 38, 84))
                {
                    Light = new Color(96, 54, 84),
                    SunWay = new Vector3(0.75f, 0.42f, -0.8f),
                    CloudColor = new Color(52, 150, 132),
                    Stars = 0.9f,
                    Mist = 0.85f
                },
                new Vector3(0.94f, 0.78f, 0.86f), new Vector3(0.42f, 0.48f, 0.68f), new Color(20, 40, 70), new Color(60, 90, 120), 500, 4600,
                new Vector3(-0.5f, 0.55f, -1), new Color(150, 160, 206))
            { Weather = WeatherKind.Snow, Lamp = 1, Roof = new Color(72, 84, 122) },
            _ => new Look(
                new Sky(new Color(206, 146, 164), new Color(44, 46, 104))
                {
                    Light = new Color(84, 46, 32),
                    SunWay = new Vector3(0.6f, 0.34f, -1),
                    CloudColor = new Color(222, 160, 176),
                    Clouds = 0.22f,
                    Stars = 0.55f,
                    Mist = 0.3f
                },
                new Vector3(1.1f, 0.78f, 0.66f), new Vector3(0.5f, 0.46f, 0.64f), Color.White, Color.White, 600, 4600,
                new Vector3(-0.35f, 0.36f, -1), new Color(210, 170, 190))
        };
    }

    /// <summary>
    /// Gets the color of the ground at a place, without its light.
    /// </summary>
    public static Color GetGround(RegionKind kind, Vector3 place, Vector3 normal, float spread)
    {
        var flat = new Vector2(place.X, place.Z);
        var patch = Noise.Sum(flat / 130, 3);
        var steep = 1 - Noise.Smooth((normal.Y - 0.58f) / 0.24f);
        switch (kind)
        {
            case RegionKind.Sea:
                {
                    var grass = Color.Lerp(new Color(64, 98, 50), new Color(128, 138, 66), patch);
                    grass = Color.Lerp(grass, new Color(104, 112, 92), Noise.Smooth((place.Y - 170) / 120));
                    var ground = Color.Lerp(new Color(206, 184, 142), grass, Noise.Smooth((place.Y - 5 - (patch * 7)) / 7));
                    return Color.Lerp(ground, Color.Lerp(new Color(112, 100, 92), new Color(150, 134, 118), spread), steep);
                }

            case RegionKind.Canyon:
                {
                    // bends the layers a little, because no stone lies quite flat
                    var layer = (place.Y / 13) + (Noise.Sum(flat / 420, 2) * 5);
                    var band = Noise.Get(layer, 3.5f);
                    var stone = Color.Lerp(new Color(142, 70, 48), new Color(216, 152, 100), band);
                    stone = Color.Lerp(stone, new Color(232, 200, 160), Noise.Smooth((Noise.Get(layer * 0.6f, 9.5f) - 0.72f) * 5));
                    var top = Color.Lerp(new Color(196, 132, 84), new Color(136, 124, 74), Noise.Smooth((patch - 0.42f) * 4));
                    var river = Color.Lerp(new Color(98, 118, 62), top, Noise.Smooth((place.Y - 14) / 26));
                    return Color.Lerp(river, stone, steep);
                }

            case RegionKind.Rain:
                {
                    var moss = Color.Lerp(new Color(44, 84, 48), new Color(96, 124, 58), patch);
                    moss = Color.Lerp(new Color(104, 104, 76), moss, Noise.Smooth((place.Y - 2) / 5));
                    // paints dark lines down the walls, where the water runs
                    var run = Noise.Get((flat.X + flat.Y) / 5, place.Y / 90);
                    var stone = Color.Lerp(new Color(82, 88, 84), new Color(150, 150, 138), run);
                    stone = Color.Lerp(stone, moss, Noise.Smooth((Noise.Sum(new Vector2(flat.X + place.Y, flat.Y - place.Y) / 34, 3) - 0.46f) * 6));
                    return Color.Lerp(moss, stone, steep);
                }

            case RegionKind.Blossom:
                {
                    var grass = Color.Lerp(new Color(92, 130, 62), new Color(164, 170, 84), patch);
                    // lays flowers in wide patches over the fields
                    var bloom = Noise.Smooth((Noise.Sum((flat / 90) + new Vector2(3, 7), 3) - 0.56f) * 8) * (0.35f + (spread * 0.5f));
                    grass = Color.Lerp(grass, Color.Lerp(new Color(222, 150, 172), new Color(232, 206, 130), Noise.Get(flat.X / 300, flat.Y / 300)), bloom);
                    var ground = Color.Lerp(new Color(202, 184, 148), grass, Noise.Smooth((place.Y - 2) / 4));
                    return Color.Lerp(ground, Color.Lerp(new Color(128, 112, 96), new Color(158, 140, 116), spread), steep * 0.8f);
                }

            case RegionKind.Night:
                {
                    var moss = Color.Lerp(new Color(48, 74, 78), new Color(72, 84, 116), patch);
                    moss = Color.Lerp(new Color(84, 92, 110), moss, Noise.Smooth((place.Y - 1.5f) / 4));
                    return Color.Lerp(moss, Color.Lerp(new Color(52, 56, 78), new Color(80, 82, 104), spread), steep);
                }

            case RegionKind.Ember:
                {
                    var ash = Color.Lerp(new Color(62, 64, 78), new Color(118, 114, 122), patch);
                    var stone = Color.Lerp(new Color(50, 50, 64), new Color(96, 84, 90), spread);
                    // keeps the banks of the lava red, as warm stone is
                    return Color.Lerp(new Color(146, 58, 34), Color.Lerp(ash, stone, steep), Noise.Smooth(place.Y / 11));
                }

            case RegionKind.Snow:
                {
                    var stone = Color.Lerp(new Color(74, 78, 98), new Color(112, 110, 124), spread);
                    var snow = Color.Lerp(new Color(182, 194, 216), new Color(212, 214, 224), patch);
                    var bare = 1 - Noise.Smooth((normal.Y - 0.5f - (spread * 0.12f)) / 0.16f);
                    return Color.Lerp(snow, stone, bare);
                }

            default:
                {
                    var stone = Color.Lerp(new Color(116, 92, 108), new Color(166, 134, 134), spread);
                    return Color.Lerp(Color.Lerp(new Color(92, 110, 84), new Color(142, 138, 96), patch), stone, steep);
                }
        }
    }
}
