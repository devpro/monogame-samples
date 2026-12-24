using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Turns what the car does into the strength of the two motors of a pad.
/// </summary>
public sealed class Rumble
{
    // is the weakest strength that a hand feels, because a motor hardly turns under it
    private const float Weakest = 0.2f;

    private float _shock;
    private float _bump;

    /// <summary>
    /// Shakes the pad for a moment, to show that it works.
    /// </summary>
    public void Test()
    {
        _shock = 0.8f;
    }

    /// <param name="car">The car of the player, or null in a menu.</param>
    /// <returns>The strength of the heavy motor, then of the light one, from 0 to 1.</returns>
    public (float Heavy, float Light) Update(Car? car, float elapsed)
    {
        // lets a shock fade over a third of a second, because a motor needs time to turn
        (_shock, _bump) = (_shock * MathF.Exp(-4 * elapsed), _bump * MathF.Exp(-11 * elapsed));
        var (heavy, light) = (0f, 0f);
        if (car is not null)
        {
            _shock = car.LastHit > 1 ? MathF.Max(_shock, MathHelper.Clamp(car.LastHit * 0.09f, 0.35f, 1)) : _shock;
            _bump = MathF.Max(_bump, car.LastBump * 0.7f);
            var pace = MathHelper.Clamp((MathF.Max(car.Velocity.Length(), MathF.Abs(car.RearSpin)) - 1.5f) / 4, 0, 1);
            heavy = MathF.Max(Scale((car.RearSlide - 1.1f) / 2.5f, 0.6f), Scale((-car.Lean.Y - 6) / 14, 0.35f)) * pace;
            light = Scale((car.FrontSlide - 1) / 1.5f, 0.55f) * pace;
        }

        // rounds the strength, so that the pad is not called for every tiny change
        return (Round(MathF.Max(heavy, MathF.Max(_shock, _bump))), Round(MathF.Max(light, MathF.Max(_shock * 0.6f, _bump))));

        static float Scale(float share, float most)
        {
            return share <= 0 ? 0 : MathHelper.Lerp(Weakest, most, MathF.Min(1, share));
        }

        static float Round(float value)
        {
            return value < 0.06f ? 0 : MathF.Round(MathF.Min(1, value) * 20) / 20;
        }
    }
}
