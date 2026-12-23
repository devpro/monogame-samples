using Microsoft.Xna.Framework;

namespace QuietVale;

/// <summary>
/// The light and the colors of a part of a land. They stay soft, because the eyes rest on them for a long time.
/// </summary>
public readonly record struct Look(Vector3 Horizon, Vector3 Zenith, float FogStart, float FogEnd, Vector3 Ambient, Vector3 Sun, Vector3 Ground)
{
    public static Look Fields { get; } = Create(new(186, 178, 160), new(92, 120, 146), 38, 190, 0.62f, new(0.5f, 0.45f, 0.36f), new(0.88f, 0.86f, 0.82f));
    public static Look Pond { get; } = Create(new(164, 184, 186), new(84, 118, 148), 34, 180, 0.63f, new(0.44f, 0.45f, 0.42f), new(0.82f, 0.88f, 0.88f));
    public static Look Tower { get; } = Create(new(178, 158, 146), new(96, 98, 128), 34, 180, 0.58f, new(0.52f, 0.42f, 0.34f), new(0.88f, 0.8f, 0.76f));
    public static Look Wood { get; } = Create(new(190, 154, 108), new(118, 112, 120), 18, 105, 0.6f, new(0.54f, 0.43f, 0.28f), new(0.92f, 0.8f, 0.62f));
    public static Look Graves { get; } = Create(new(92, 88, 118), new(42, 44, 74), 16, 92, 0.52f, new(0.26f, 0.27f, 0.4f), new(0.6f, 0.58f, 0.76f));
    public static Look Home { get; } = Create(new(214, 184, 146), new(104, 134, 164), 55, 230, 0.68f, new(0.56f, 0.48f, 0.36f), new(1, 0.95f, 0.84f));

    // stays grey and blue, because white snow in full light tires the eyes
    public static Look SnowStorm { get; } = Create(new(132, 142, 162), new(92, 104, 130), 10, 74, 0.62f, new(0.3f, 0.32f, 0.38f), new(0.74f, 0.78f, 0.88f));
    public static Look SnowCalm { get; } = Create(new(150, 158, 180), new(74, 92, 132), 30, 190, 0.62f, new(0.38f, 0.37f, 0.4f), new(0.8f, 0.82f, 0.9f));
    public static Look Summit { get; } = Create(new(96, 106, 142), new(42, 52, 88), 24, 130, 0.56f, new(0.28f, 0.3f, 0.42f), new(0.64f, 0.68f, 0.84f));
    public static Look SnowDark { get; } = Create(new(56, 62, 92), new(28, 34, 60), 14, 80, 0.5f, new(0.18f, 0.2f, 0.32f), new(0.46f, 0.5f, 0.68f));
    public static Look SnowDawn { get; } = Create(new(206, 176, 164), new(108, 126, 162), 46, 230, 0.66f, new(0.48f, 0.4f, 0.34f), new(0.92f, 0.86f, 0.86f));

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
