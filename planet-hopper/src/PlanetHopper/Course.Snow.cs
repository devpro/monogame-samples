using Microsoft.Xna.Framework;

namespace PlanetHopper;

public sealed partial class Course
{
    private void BuildSnow()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(0, 17.75f, -102.6f), new Vector3(-5, 7, -29.4f));
        AddIsland(new Vector3(-4, 0, 0), "100", "000", "000");
        AddIsland(new Vector3(0, 1.8f, -7), "0");
        AddIsland(new Vector3(-5, 3.6f, -13), "0");
        AddIsland(new Vector3(0, 5.4f, -19), "0");
        AddIsland(new Vector3(-6, 7, -32), "0110", "0000");
        AddIsland(new Vector3(0, 7, -46), "0", "0", "0");
        _platforms.Add(new FallingPlatform(new Vector3(4, 8.5f, -53)));
        _platforms.Add(new FallingPlatform(new Vector3(0, 10, -58.5f)));
        AddIsland(new Vector3(-6, 11.5f, -72), "2112", "0000");
        AddIsland(new Vector3(0, 13.3f, -80), "0");
        AddIsland(new Vector3(0, 15, -87), "0");
        AddIsland(new Vector3(-8, 16.5f, -106), "20002", "10001", "00000");
        _creatures.AddRange([
            (CreatureKind.Grumble, new Vector3(4, 0, 1)), (CreatureKind.Puffcap, new Vector3(2, 9, -32)),
            (CreatureKind.Grumble, new Vector3(5, 7, -28)), (CreatureKind.Puffcap, new Vector3(6, 15.5f, -72)),
            (CreatureKind.Grumble, new Vector3(-4, 11.5f, -69)), (CreatureKind.Grumble, new Vector3(-4.6f, 16.5f, -98)),
            (CreatureKind.Grumble, new Vector3(4.6f, 16.5f, -98))]);

        AddProp("space/basemodule_E", new Vector3(4, 0, 7.6f), 1.6f, 1.6f, 2.5f);
        AddProp("space/rocks_B", new Vector3(-6.4f, 7, -32.6f), 1.3f, 1, 1.2f);
        AddProp("space/windturbine_low", new Vector3(6.4f, 7, -32.6f), 2, 0.8f, 1.3f);
        AddProp("space/rocks_B", new Vector3(6.6f, 11.5f, -67.4f), 1.2f, 0.9f, 1.1f);
        _pieces.Add(new Piece("space/lights", new Vector3(-1.5f, 7, -47.5f), 1.4f));
        _pieces.Add(new Piece("space/lights", new Vector3(-5, 16.5f, -96.8f), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(5, 16.5f, -96.8f), 1.6f));

        _crates.AddRange([
            new Vector3(-4.8f, 0, 6), new Vector3(-5, 0, 7.4f), new Vector3(-4, 2, -0.6f), new Vector3(-2, 9, -32.6f), new Vector3(6.8f, 7, -26.8f),
            new Vector3(-6, 15.5f, -72.6f), new Vector3(-8, 20.5f, -106.6f), new Vector3(8, 20.5f, -106.6f), new Vector3(-9, 16.5f, -97.4f)]);

        AddArc(new Vector3(0, 0, 0), new Vector3(0, 1.8f, -7), 1.6f, 4);
        AddArc(new Vector3(0, 1.8f, -7), new Vector3(-5, 3.6f, -13), 1.6f, 4);
        AddArc(new Vector3(-5, 3.6f, -13), new Vector3(0, 5.4f, -19), 1.6f, 4);
        AddArc(new Vector3(0, 5.4f, -19), new Vector3(0, 7, -27), 1.6f, 4);
        AddArc(new Vector3(0, 7, -38), new Vector3(0, 7, -46), 0, 5);
        AddArc(new Vector3(4, 8.5f, -53), new Vector3(0, 10, -58.5f), 1.6f, 4);
        AddArc(new Vector3(0, 13.5f, -73), new Vector3(0, 13.3f, -80), 1.6f, 4);
        AddArc(new Vector3(0, 15, -88), new Vector3(0, 16.5f, -97), 1.8f, 4);
    }

    private void BuildSnowballSlope()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(0, 17.25f, -99.6f), new Vector3(-4, 8, -44.4f));
        AddIsland(new Vector3(-4, 0, 0), "000", "000", "000");
        AddIsland(new Vector3(-4, 0, -32), "333", "333", "222", "222", "111", "111", "000");
        for (var i = 0; i < 3; i++)
        {
            var x = (i * 4) - 4;
            AddSnowDoor([
                new(x, 6, -32), new(x, 6, -26), new(x, 4, -24.6f), new(x, 4, -18), new(x, 2, -16.6f), new(x, 2, -10), new(x, 0, -8.6f), new(x, 0, -5.6f),
                new(x, -9, -3)], 4.8f, i * 0.33f);
        }

        AddIsland(new Vector3(-4, 8, -44), "001", "000");
        _platforms.Add(new FallingPlatform(new Vector3(3, 9, -51)));
        _platforms.Add(new FallingPlatform(new Vector3(-1, 9.6f, -56.5f)));
        AddIsland(new Vector3(-8, 10, -84), "22222", "22222", "11111", "11111", "00000", "00000");
        for (var i = 0; i < 5; i++)
        {
            var x = (i * 4) - 8;
            AddSnowDoor([
                new(x, 14, -84), new(x, 14, -78), new(x, 12, -76.6f), new(x, 12, -70), new(x, 10, -68.6f), new(x, 10, -61.6f), new(x, 0, -58)], 5.5f, i * 0.4f % 1);
        }

        AddIsland(new Vector3(-8, 16, -102), ".000.", "10001", "00000");
        _creatures.AddRange([
            (CreatureKind.Curler, new Vector3(3, 0, 2)), (CreatureKind.Curler, new Vector3(3, 8, -40)), (CreatureKind.Grumble, new Vector3(-2, 8, -40.6f)),
            (CreatureKind.Curler, new Vector3(-6, 16, -94.6f)), (CreatureKind.Grumble, new Vector3(6, 16, -94.6f)), (CreatureKind.Curler, new Vector3(3, 16, -94.6f))]);

        AddProp("space/basemodule_E", new Vector3(4, 0, 7.6f), 1.6f, 1.6f, 2.5f);
        AddProp("space/rocks_B", new Vector3(-4.6f, 0, -0.6f), 1.3f, 1, 1.2f);
        AddProp("space/windturbine_low", new Vector3(8.4f, 18, -98.6f), 2, 0.8f, 1.3f);
        AddLights(new Vector3(-3, 0, 2), new Vector3(3, 0, 2), new Vector3(-3, 8, -45.4f), new Vector3(2, 8, -45.4f), new Vector3(-5, 16, -93), new Vector3(5, 16, -93));

        _crates.AddRange([
            new Vector3(-4.8f, 0, 6), new Vector3(-5, 0, 7.4f), new Vector3(4.4f, 10, -44.6f), new Vector3(5, 6, -33), new Vector3(-5, 6, -33),
            new Vector3(-9, 14, -85), new Vector3(9, 14, -85), new Vector3(-8.4f, 18, -98.6f), new Vector3(9, 16, -92.6f)]);

        AddArc(new Vector3(-2, 0, -8), new Vector3(-2, 6, -28), 1, 9);
        AddArc(new Vector3(3, 9, -51), new Vector3(-1, 9.6f, -56.5f), 1.6f, 4);
        AddArc(new Vector3(2, 10, -64), new Vector3(2, 14, -80), 1, 8);
        AddArc(new Vector3(0, 14, -87), new Vector3(0, 16, -93), 1.8f, 4);
    }

    private void BuildGiantDoor()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(6.4f, 7.25f, -49.6f), new Vector3(-4, 4, -24.4f));
        AddIsland(new Vector3(-4, 0, 0), "000", "000", "000");
        _ferries.Add(new Ferry(new Vector3(0, 0, -5), new Vector3(0, 3.5f, -14.5f), 7));
        AddIsland(new Vector3(-4, 4, -24), "001", "000");
        _ferries.Add(new Ferry(new Vector3(-4, 5, -29.5f), new Vector3(4, 5, -29.5f), 7));
        AddIsland(new Vector3(-8, 6, -52), "00000", "00000", "00000", "00000", ".000.");
        // is the seat of the giant, which no jump reaches from the front
        AddIsland(new Vector3(-6, 4, -63), "00", "00");
        BossHome = new Vector3(-4, 4, -61);
        _creatures.AddRange([(CreatureKind.Curler, new Vector3(3, 0, 2)), (CreatureKind.Curler, new Vector3(3, 4, -20)), (CreatureKind.Grumble, new Vector3(-3, 4, -20.6f))]);

        AddProp("space/rocks_B", new Vector3(-4.6f, 0, -0.6f), 1.3f, 1, 1.2f);
        AddLights(new Vector3(-3, 0, -1), new Vector3(3, 0, -1), new Vector3(-9, 6, -53), new Vector3(1.6f, 6, -53), new Vector3(-5, 6, -35), new Vector3(5, 6, -35));

        _crates.AddRange([
            new Vector3(-4.8f, 0, 6), new Vector3(-5, 0, 7.4f), new Vector3(4.8f, 0, 7), new Vector3(4.4f, 6, -24.6f), new Vector3(9, 6, -39), new Vector3(-9, 6, -39)]);

        AddArc(new Vector3(0, 0.4f, -5), new Vector3(0, 3.9f, -14.5f), 0, 6);
        AddArc(new Vector3(-4, 5.4f, -29.5f), new Vector3(4, 5.4f, -29.5f), 0, 5);
    }

    private void AddSnowDoor(Vector3[] way, float period, float phase)
    {
        _snowDoors.Add(new SnowDoor(way, period, phase));
    }
}
