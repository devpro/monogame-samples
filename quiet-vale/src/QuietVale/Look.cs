using Microsoft.Xna.Framework;

namespace QuietVale;

/// <summary>
/// The light and the colors of a part of the valley. They stay soft, because the eyes rest on them for a long time.
/// </summary>
public readonly record struct Look(Vector3 Horizon, Vector3 Zenith, float FogStart, float FogEnd, Vector3 Ambient, Vector3 Sun, Vector3 Ground)
{
    private static readonly Look s_fields = Create(new(186, 178, 160), new(92, 120, 146), 38, 190, 0.62f, new(0.5f, 0.45f, 0.36f), new(0.88f, 0.86f, 0.82f));
    private static readonly Look s_pond = Create(new(164, 184, 186), new(84, 118, 148), 34, 180, 0.63f, new(0.44f, 0.45f, 0.42f), new(0.82f, 0.88f, 0.88f));
    private static readonly Look s_tower = Create(new(178, 158, 146), new(96, 98, 128), 34, 180, 0.58f, new(0.52f, 0.42f, 0.34f), new(0.88f, 0.8f, 0.76f));
    private static readonly Look s_wood = Create(new(190, 154, 108), new(118, 112, 120), 18, 105, 0.6f, new(0.54f, 0.43f, 0.28f), new(0.92f, 0.8f, 0.62f));
    private static readonly Look s_graves = Create(new(92, 88, 118), new(42, 44, 74), 16, 92, 0.52f, new(0.26f, 0.27f, 0.4f), new(0.6f, 0.58f, 0.76f));
    private static readonly Look s_home = Create(new(214, 184, 146), new(104, 134, 164), 55, 230, 0.68f, new(0.56f, 0.48f, 0.36f), new(1, 0.95f, 0.84f));

    public static Look Get(Vector2 place, Chapter chapter)
    {
        if (chapter >= Chapter.TheWayHome)
        {
            // clears the sky of the whole valley, and most of all the one of the graves
            return s_home;
        }

        return place.Y < Valley.RidgeY + 4 ? s_graves
            : place.Y < -14 ? s_wood
            : Vector2.Distance(place, Valley.Lake) < 34 ? s_pond
            : place.X < -34 ? s_tower : s_fields;
    }

    public static Look Lerp(Look from, Look to, float amount)
    {
        return new Look(
            Vector3.Lerp(from.Horizon, to.Horizon, amount), Vector3.Lerp(from.Zenith, to.Zenith, amount),
            MathHelper.Lerp(from.FogStart, to.FogStart, amount), MathHelper.Lerp(from.FogEnd, to.FogEnd, amount),
            Vector3.Lerp(from.Ambient, to.Ambient, amount), Vector3.Lerp(from.Sun, to.Sun, amount), Vector3.Lerp(from.Ground, to.Ground, amount));
    }

    private static Look Create(Color horizon, Color zenith, float fogStart, float fogEnd, float ambient, Vector3 sun, Vector3 ground)
    {
        return new Look(horizon.ToVector3(), zenith.ToVector3(), fogStart, fogEnd, new Vector3(ambient) * Vector3.Lerp(Vector3.One, ground, 0.5f), sun, ground);
    }
}
