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

    public static Look Deep { get; } = Create(new(34, 38, 60), new(14, 15, 30), 16, 82, 0.66f, new(0.3f, 0.3f, 0.36f), new(0.92f, 0.94f, 1));
    public static Look DeepWarm { get; } = Create(new(50, 42, 54), new(18, 15, 26), 16, 80, 0.66f, new(0.4f, 0.33f, 0.28f), new(1, 0.92f, 0.84f));
    public static Look DeepWater { get; } = Create(new(26, 48, 62), new(10, 18, 32), 18, 92, 0.64f, new(0.24f, 0.33f, 0.36f), new(0.84f, 0.98f, 1));
    public static Look DeepViolet { get; } = Create(new(44, 36, 66), new(16, 13, 32), 14, 76, 0.64f, new(0.32f, 0.27f, 0.4f), new(0.94f, 0.88f, 1));
    public static Look DeepHeart { get; } = Create(new(28, 34, 62), new(10, 11, 28), 18, 90, 0.62f, new(0.28f, 0.3f, 0.42f), new(0.86f, 0.9f, 1));
    // stays light enough to read the ground, because a grey world tires the eyes when it is dark
    public static Look Rain { get; } = Create(new(116, 126, 140), new(82, 92, 110), 14, 92, 0.6f, new(0.28f, 0.29f, 0.32f), new(0.78f, 0.82f, 0.9f));
    public static Look RainThin { get; } = Create(new(142, 148, 154), new(98, 110, 128), 24, 150, 0.63f, new(0.36f, 0.35f, 0.34f), new(0.86f, 0.87f, 0.92f));
    public static Look RainSea { get; } = Create(new(94, 108, 126), new(62, 74, 98), 20, 115, 0.58f, new(0.28f, 0.29f, 0.34f), new(0.72f, 0.78f, 0.88f));
    public static Look HarbourDawn { get; } = Create(new(222, 186, 150), new(112, 142, 172), 50, 240, 0.68f, new(0.54f, 0.46f, 0.36f), new(1, 0.94f, 0.86f));

    // stays under full white, because a noon that is as bright as a real one tires the eyes
    public static Look Noon { get; } = Create(new(186, 210, 212), new(98, 148, 186), 44, 230, 0.7f, new(0.44f, 0.42f, 0.36f), new(0.96f, 0.95f, 0.9f));
    public static Look Afternoon { get; } = Create(new(216, 192, 152), new(112, 146, 172), 44, 225, 0.66f, new(0.54f, 0.45f, 0.32f), new(0.97f, 0.89f, 0.77f));
    public static Look Sunset { get; } = Create(new(218, 146, 112), new(92, 94, 142), 40, 220, 0.6f, new(0.52f, 0.36f, 0.26f), new(0.9f, 0.74f, 0.68f));
    public static Look Feast { get; } = Create(new(148, 112, 130), new(48, 54, 98), 36, 190, 0.58f, new(0.42f, 0.34f, 0.32f), new(0.76f, 0.68f, 0.76f));

    public static Look DeepSong { get; } = Create(new(82, 74, 92), new(30, 28, 52), 30, 140, 0.8f, new(0.46f, 0.4f, 0.38f), new(1.1f, 1.06f, 1.04f));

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
