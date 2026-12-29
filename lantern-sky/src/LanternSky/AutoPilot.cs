using Microsoft.Xna.Framework;

namespace LanternSky;

/// <summary>
/// Flies the ship by itself, behind the title and for a pilot who only wants to look around.
/// </summary>
public static class AutoPilot
{
    public static Controls Decide(Voyage voyage)
    {
        var flight = voyage.Flight;
        var lantern = voyage.Next;
        if (lantern is null)
        {
            // goes around the last light, a little lower than its top
            var middle = voyage.Lanterns[^1].Foot;
            var away = new Vector2(flight.Position.X - middle.X, flight.Position.Z - middle.Z);
            var angle = MathF.Atan2(away.Y, away.X) + 0.5f;
            return Steer(flight, middle + new Vector3(MathF.Cos(angle) * 300, 60, MathF.Sin(angle) * 300), false);
        }

        if (voyage.CountGuards(lantern) > 0 && FindFoe(voyage, voyage.Lanterns.ToList().IndexOf(lantern)) is { } foe)
        {
            var distance = Vector3.Distance(foe.Place, flight.Position);
            // breaks away level with the flame, because a climb would end at the top of the sky
            var level = MathHelper.Clamp(lantern.Flame.Y + 30 - flight.Position.Y, -60, 60);
            var goal = distance < 60 ? flight.Position + (new Vector3(-MathF.Sin(flight.Yaw), 0, -MathF.Cos(flight.Yaw)) * 200) + new Vector3(0, level, 0) : foe.Place;
            var isInDanger = voyage.FoeShots.Any(shot => Vector3.Distance(shot.Position, flight.Position) < 26);
            return Steer(flight, goal, true) with { IsFast = foe.IsThief && distance > 220, IsRolling = isInDanger };
        }

        return Steer(flight, lantern.Flame, false);
    }

    /// <summary>
    /// Finds the best foe in sight. It takes what is ahead first, because a turn around costs more than a longer way.
    /// </summary>
    private static (Vector3 Place, bool IsThief)? FindFoe(Voyage voyage, int lantern)
    {
        var flight = voyage.Flight;
        var ahead = flight.Position + (flight.Forward * 120);
        var foes = voyage.Foes.Where(foe => foe.Lantern == lantern && !foe.IsHelper).Select(foe => (foe.Position, foe.Kind == FoeKind.Thief))
            .Concat(voyage.Boss?.Lantern == lantern ? voyage.Boss.Knots.Select(knot => (knot.Position, false)) : [])
            .Where(foe => Vector3.Distance(foe.Position, flight.Position) < 800).ToList();
        return foes.Count == 0 ? null : foes.MinBy(foe => Vector3.Distance(foe.Position, ahead));
    }

    private static Controls Steer(Flight flight, Vector3 goal, bool isFiring)
    {
        var away = goal - flight.Position;
        var turn = MathHelper.WrapAngle(flight.Yaw - MathF.Atan2(-away.X, -away.Z));
        var pitch = MathF.Atan2(away.Y, new Vector2(away.X, away.Z).Length());
        return new Controls(MathHelper.Clamp(turn * 1.8f, -1, 1), MathHelper.Clamp((pitch - flight.Pitch) * 2.5f, -1, 1), false, false, isFiring);
    }
}
