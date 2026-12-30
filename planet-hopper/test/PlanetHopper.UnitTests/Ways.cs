using Microsoft.Xna.Framework;

namespace PlanetHopper.UnitTests;

public enum StopKind
{
    /// <summary>Is a place on the ground.</summary>
    Ground,

    /// <summary>Is a place in the air or in the water, which the hero only passes.</summary>
    Pass,

    /// <summary>Is a ferry, with its number.</summary>
    Ferry,

    /// <summary>Is a raft, with its number.</summary>
    Raft,

    /// <summary>Is a geyser, which throws the hero to the next place.</summary>
    Geyser,

    /// <summary>Is a bell to ring, with its number.</summary>
    Bell
}

public readonly record struct Stop(Vector3 Place, StopKind Kind = StopKind.Ground, int Index = 0);

/// <summary>
/// The way of the pilot through each level, from the start to the ship.
/// </summary>
public static class Ways
{
    public static IReadOnlyList<Stop> Get(LevelKind level)
    {
        return level switch
        {
            LevelKind.FerryRoad =>
            [
                At(0, 0, -1), Ferry(0), At(0, 0, -18), At(0, 0, -23), Ferry(1), At(0, 6, -32), At(0, 8, -37), Ferry(2), Ferry(3), At(0, 8, -53), At(0, 8, -60),
                At(0, 8, -65), Ferry(4), At(0, 2, -94.8f), At(0, 3.25f, -99.4f)
            ],
            LevelKind.GeyserField =>
            [
                Geyser(0, 0, 0), At(0, 6, -6), At(2, 6, -11), At(3, 6.6f, -16.5f), At(-1, 7.4f, -21.5f), At(0, 8, -28), Geyser(2, 8, -32), At(1, 14, -38),
                Geyser(0, 14, -42), At(0, 10, -76), At(0, 10, -81), Geyser(0, 10, -90), Geyser(5, 15, -99), At(0, 20, -110), At(0, 21.25f, -113.4f)
            ],
            LevelKind.Garden =>
            [
                At(0, 0, 0), At(0, 0.6f, -5.5f), At(3, 1.4f, -10), At(0, 2, -14.5f), At(1, 2, -20), At(6, 4, -24), At(6, 6, -28),
                At(8, 6, -29.4f), At(8, 6, -33.5f), At(5, 6.6f, -38), At(1, 7.2f, -42.2f), At(0, 8, -48), At(0, 8, -53.6f), At(0, 0, -76),
                At(0, 1.25f, -89.4f)
            ],
            LevelKind.FirstWind =>
            [
                At(0, 0, 0), At(0, 8, -13), At(0, 8, -18.8f), At(0, 8, -51.5f), At(3, 8, -53), At(3, 8, -57.2f), At(0, 18, -71.5f),
                At(0, 18, -77), At(0, 6, -103), At(0, 7.25f, -107.4f)
            ],
            LevelKind.WindRoad =>
            [
                At(0, 0, 0), Pass(0, 7.5f, -7), At(0, 6, -58), At(0, 6, -63), Pass(0, 15, -70), At(38, 10, -82), At(40, 10, -85), Pass(40, 21, -91),
                At(16, 12, -130), At(16, 13.25f, -133.4f)
            ],
            LevelKind.MothNest => [At(0, 0, 0), At(0, 6, -14), At(0, 6, -19), At(0, 0, -33), At(0, 0, -43), At(0, 1.25f, -47.4f)],
            LevelKind.FarStones =>
            [
                At(0, 0, 0), At(0, 2.4f, -13), At(6, 5.6f, -27), At(-2, 9, -41), At(0, 12, -56), At(-2, 14, -60.8f), At(0, 13, -76),
                At(-6, 16, -90), At(2, 19, -104), At(0, 20, -120), At(0, 20, -125), At(0, 14, -143), At(0, 15.25f, -146.4f)
            ],
            LevelKind.TwinMoons =>
            [
                At(0, 0, 0), At(0, 1, -11), At(5, 2.5f, -21), At(-1, 4, -31), At(0, 5, -41), At(-2, 6, -52), At(-2, 6, -57), At(-4, 7, -67), At(-6, 8.5f, -77),
                At(3, 10, -86), At(4, 12, -96), At(-2, 13, -107), At(0, 14, -119.4f), At(0, 15.25f, -123.4f)
            ],
            LevelKind.SilentQuarry => [At(0, 0, 0), At(0, 1, -11), At(0, 2, -22), At(0, 3, -32), At(0, 2, -45), At(0, 2, -59), At(0, 3.25f, -61.4f)],
            LevelKind.LongClimb =>
            [
                At(0, 0, 0), At(0, 1.8f, -7), At(-5, 3.6f, -13), At(0, 5.4f, -19), At(0, 7, -28), At(0, 9, -32), At(0, 7, -38),
                At(0, 7, -46), At(4, 8.5f, -53), At(0, 10, -58.5f), At(0, 11.5f, -68), At(0, 13.5f, -72.5f), At(0, 13.3f, -80), At(0, 15, -87),
                At(0, 16.5f, -97.4f), At(0, 17.75f, -100.4f)
            ],
            LevelKind.SnowballSlope =>
            [
                At(-2, 0, 0), At(-2, 0, -8), At(-2, 2, -12), At(-2, 4, -20), At(-2, 6, -28), At(-2, 6, -32.6f), At(-1, 8, -40), At(1, 8, -44.6f), At(3, 9, -51), At(-1, 9.6f, -56.5f),
                At(-2, 10, -64), At(-2, 12, -72), At(-2, 14, -80), At(-2, 14, -84.6f), At(0, 16, -93.6f), At(0, 17.25f, -97.4f)
            ],
            LevelKind.GiantDoor => [At(0, 0, 0), Ferry(0), At(0, 4, -20), At(0, 4, -24.4f), Ferry(1), At(0, 6, -36), At(6.4f, 6, -44), At(6.4f, 7.25f, -47.4f)],
            LevelKind.JellyBay =>
            [
                At(0, 0, 0), At(0, -1.4f, -9), At(0, -1.4f, -17), At(0, 1, -28), At(-2, 1, -32), At(0, -1.4f, -41), At(4, -1.4f, -48),
                At(0, -1.4f, -55), At(0, 3, -64), At(0, 3, -68.5f), At(0, 8, -86), At(-3.5f, 8, -87), At(-3.5f, 8, -89.6f), At(0, 0, -117.4f),
                At(0, 1.25f, -119.4f)
            ],
            LevelKind.SlowTide =>
            [
                At(0, 0, 0), At(0, -2.4f, -6), At(2, -2.4f, -11), At(0, -2.4f, -15.6f), At(0, 0, -20), At(0, 0, -24.6f), Raft(0), At(0, 2, -36), At(0, 2, -40.6f), Raft(1), Raft(2),
                At(-4, 2, -60), At(-2, 2, -63.4f), At(0, -2.4f, -70.4f), At(3.6f, -2.4f, -75), At(1, -2.4f, -80), At(-2, -2.4f, -85), At(0, -2.4f, -89.6f), At(0, 0, -94),
                At(0, 1.25f, -97.4f)
            ],
            LevelKind.CrabThrone => [At(0, 0, 0), At(0, -1.4f, -9), At(0, -1.4f, -17), At(0, 0, -28), At(5.6f, 0, -42), At(0, 1.25f, -44.4f)],
            LevelKind.FirstDive =>
            [
                At(0, 0, 0), Pass(0, -10, -12), Pass(0, -15, -20), Pass(-4, -14, -34), Pass(-4, -7, -40), Pass(-4, -7, -50), Pass(4, -11, -66), Pass(4, -11, -76),
                Pass(0, -15, -87), Pass(0, -15, -96), At(0, -14.75f, -102.4f)
            ],
            LevelKind.BellGates =>
            [
                Ring(0, 6, -9, -6), Pass(-2, -15, -11), Pass(-2, -15, -20), Ring(1, -8, -5, -30), Ring(2, 8, -14, -36), Pass(2, -11, -39), Pass(2, -11, -48), Ring(3, -9, -13, -56),
                Ring(4, 9, -4, -60), Ring(5, 8, -13, -71), Pass(-2, -15, -71), Pass(-2, -15, -80), Pass(0, -14, -96), At(0, -14.75f, -102.4f)
            ],
            LevelKind.DarkLantern => [Pass(0, -7, -7), Pass(0, -7, -20), Pass(0, -10, -32), Pass(4, -11, -58), At(0, -14.75f, -64.4f)],
            _ => throw new ArgumentOutOfRangeException(nameof(level))
        };
    }

    private static Stop At(float x, float y, float z)
    {
        return new Stop(new Vector3(x, y, z), StopKind.Ground);
    }

    private static Stop Pass(float x, float y, float z)
    {
        return new Stop(new Vector3(x, y, z), StopKind.Pass);
    }

    private static Stop Geyser(float x, float y, float z)
    {
        return new Stop(new Vector3(x, y, z), StopKind.Geyser);
    }

    private static Stop Ring(int index, float x, float y, float z)
    {
        return new Stop(new Vector3(x, y, z), StopKind.Bell, index);
    }

    private static Stop Ferry(int index)
    {
        return new Stop(default, StopKind.Ferry, index);
    }

    private static Stop Raft(int index)
    {
        return new Stop(default, StopKind.Raft, index);
    }
}
