using Microsoft.Xna.Framework;

namespace NightShift.UnitTests;

/// <summary>
/// Plays an event as a person does, with a skill, and with keys that are only up or down.
/// </summary>
public static class TestDriver
{
    private const float Elapsed = 1 / 60f;

    public static (int Hits, float Hardest) Play(Session session, float skill, bool hasKeys = false)
    {
        var (route, car) = (session.Challenge.Route, session.Player.Car);
        var driver = new Driver(route, car.Setup, skill);
        var (hits, hardest) = (0, 0f);
        for (var i = 0; i < 400 * 60 && session.State is SessionState.Countdown or SessionState.Running; i++)
        {
            var pedals = driver.Drive(car, session.Player.Progress, session.Racers.Where(racer => racer != session.Player).Select(racer => racer.Car), Elapsed);
            if (session.Challenge.StopLength > 0)
            {
                var left = ((session.Goal - session.Player.Progress) * Route.Spacing) - (session.Challenge.StopLength * 0.6f);
                pedals = car.Speed * car.Speed / (2 * car.Setup.Braking * 0.9f * skill) >= left ? new Pedals(0, 1, 0) : pedals;
                pedals = left < 0 && car.Speed < 1 ? default : pedals;
            }

            if (!car.HasAids && car.Speed > 5)
            {
                // is gentle in the corners, and steers into a slide
                var slide = MathHelper.WrapAngle(car.Heading - Car.GetHeading(car.Velocity));
                pedals = pedals with { Throttle = pedals.Throttle * (1 - (0.7f * MathF.Abs(pedals.Steering))), Steering = pedals.Steering + (slide * 2.5f) };
            }

            if (hasKeys)
            {
                pedals = new Pedals(pedals.Throttle > 0.4f ? 1 : 0, pedals.Brake > 0.25f ? 1 : 0, MathF.Abs(pedals.Steering) > 0.3f ? MathF.Sign(pedals.Steering) : 0);
            }

            session.Update(pedals, Elapsed);
            hits += car.LastHit > 1 ? 1 : 0;
            hardest = MathF.Max(hardest, car.LastHit);
            car.LastHit = 0;
        }

        return (hits, hardest);
    }
}
