using Microsoft.Xna.Framework;

namespace CometKarts.UnitTests;

/// <summary>
/// Plays like a person who drifts in the long corners and lets go when the boost is ready.
/// </summary>
public sealed class Pilot(KartRace race, bool canDrift = true)
{
    // is the turn to come that makes a drift worth it, in radians
    private const float LongTurn = 0.7f;

    private bool _isHeld;

    public Orders Play(float elapsed)
    {
        var orders = race.Steer(race.Player, elapsed);
        var kart = race.Player.Kart;
        if (!canDrift || kart.SpinTime > 0)
        {
            return orders;
        }

        var nearest = race.Track.FindNearest(kart.Position);
        if (kart.Drift == 0)
        {
            var ahead = GetTurn(nearest + 4, nearest + 16);
            var isReady = MathF.Abs(ahead) > LongTurn && orders.Steering * MathF.Sign(ahead) > 0.5f && kart.Speed > 20;
            var isHop = isReady && !_isHeld && !kart.IsAirborne;
            _isHeld = isReady || (_isHeld && kart.IsAirborne);
            return orders with { IsHopPressed = isHop, IsDriftHeld = _isHeld };
        }

        // turns the wheel by the path of the kart, because its nose points to the inside of the corner
        var turn = orders.Steering / 3.5f * kart.Drift;
        // lets go when the way out is straight, or when the drift turns too much
        _isHeld = kart.DriftLevel < 3 && GetTurn(nearest + 1, nearest + 8) * kart.Drift > 0.15f && turn > -0.25f;
        return new Orders(turn > 0.6f ? 0 : 1, MathHelper.Clamp((turn * 3.5f) - 0.9f, -1, 1) * kart.Drift, IsDriftHeld: _isHeld, IsItemPressed: orders.IsItemPressed);
    }

    private float GetTurn(int from, int to)
    {
        return MathHelper.WrapAngle(Kart.GetHeading(race.Track.GetDirection(from)) - Kart.GetHeading(race.Track.GetDirection(to)));
    }
}
