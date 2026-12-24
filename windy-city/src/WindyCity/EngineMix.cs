namespace WindyCity;

/// <summary>
/// One recording of the engine in the mix.
/// </summary>
/// <param name="Index">The number of the recording, from zero.</param>
/// <param name="Volume">Its volume, from 0 to 1.</param>
/// <param name="Pitch">The change of its pitch, in octaves.</param>
public readonly record struct EngineLayer(int Index, float Volume, float Pitch);

/// <summary>
/// Mixes recordings made at fixed engine speeds, because a single one sounds like a toy when its pitch goes far from the original.
/// </summary>
public static class EngineMix
{
    public const int Count = 8;

    // is the distance between two recordings, in turns per minute
    private const float Step = 1000;

    /// <summary>
    /// Gets the two recordings around an engine speed.
    /// </summary>
    public static (EngineLayer Low, EngineLayer High) GetLayers(float engineSpeed)
    {
        var speed = Math.Clamp(engineSpeed, Step * 0.6f, Step * Count * 1.1f);
        var low = Math.Clamp((int)(speed / Step) - 1, 0, Count - 2);
        var share = Math.Clamp((speed / Step) - 1 - low, 0, 1);
        // keeps the same power through the change, or the engine would be weaker between two recordings
        return (Create(low, MathF.Cos(share * MathF.PI / 2)), Create(low + 1, MathF.Sin(share * MathF.PI / 2)));

        EngineLayer Create(int index, float volume)
        {
            // rounds away a volume just under zero, which the sound card refuses
            return new EngineLayer(index, Math.Clamp(volume, 0, 1), Math.Clamp(MathF.Log2(speed / (Step * (index + 1))), -1, 1));
        }
    }
}
