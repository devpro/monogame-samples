using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Tells how something in the city sounds from the car of the player.
/// </summary>
public static class SoundField
{
    private const float SpeedOfSound = 343;

    /// <summary>
    /// Gets the volume at a distance, from 0 to 1. It is a half at the reach, and nothing at five times the reach.
    /// </summary>
    public static float GetVolume(float distance, float reach)
    {
        var share = distance / reach;
        // ends at zero, because a voice that changes its car must not be heard
        return MathHelper.Clamp((1 / (1 + (share * share))) - (1 / 26f), 0, 1);
    }

    /// <summary>
    /// Gets the side from which a sound comes, from -1 on the left to 1 on the right. Close to the car it comes from everywhere.
    /// </summary>
    public static float GetPan(Vector2 offset, Vector2 right)
    {
        return MathHelper.Clamp(Vector2.Dot(offset, right) / (offset.Length() + 6), -0.8f, 0.8f);
    }

    /// <summary>
    /// Gets the change of the pitch in octaves: a car that comes sounds higher than one that leaves.
    /// </summary>
    /// <param name="offset">The way from the player to the sound.</param>
    /// <param name="velocity">The speed of the sound, seen from the player.</param>
    public static float GetPitch(Vector2 offset, Vector2 velocity)
    {
        var leaving = offset.LengthSquared() < 0.01f ? 0 : Vector2.Dot(velocity, Vector2.Normalize(offset));
        return MathF.Log2(SpeedOfSound / (SpeedOfSound + MathHelper.Clamp(leaving, -110, 110)));
    }

    /// <summary>
    /// Gets how fast the engine of a car in the traffic turns. It has a few gears, which are heard as steps.
    /// </summary>
    public static float GetEngineSpeed(float speed)
    {
        const float gear = 6;
        // slides from the end of one gear into the next, because a jump would click
        var place = MathF.Max(0, speed) / gear;
        var inside = place - MathF.Floor(place);
        var climb = inside < 0.85f ? inside / 0.85f : (1 - inside) / 0.15f;
        return 850 + (MathF.Min(place, 1) * 450) + (climb * 700);
    }
}

/// <summary>
/// Shares a few voices between many cars. A car keeps its voice while it is near, so that no engine jumps from one to another.
/// </summary>
public sealed class VoiceChooser<T>(int count)
    where T : class
{
    private readonly T?[] _owners = new T?[count];

    public IReadOnlyList<T?> Owners => _owners;

    /// <param name="near">The cars that can be heard, the nearest first.</param>
    public void Update(IReadOnlyList<T> near)
    {
        for (var i = 0; i < _owners.Length; i++)
        {
            // keeps a car that is a little behind the others, or two equal ones would change all the time
            if (_owners[i] is { } owner && !near.Take(_owners.Length + 2).Contains(owner))
            {
                _owners[i] = null;
            }
        }

        foreach (var car in near.Take(_owners.Length))
        {
            var free = Array.IndexOf(_owners, null);
            if (free < 0)
            {
                return;
            }

            if (!_owners.Contains(car))
            {
                _owners[free] = car;
            }
        }
    }
}
