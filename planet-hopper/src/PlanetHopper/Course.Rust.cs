using Microsoft.Xna.Framework;

namespace PlanetHopper;

public sealed partial class Course
{
    private void BuildRust()
    {
        (Start, Goal, BossHome, Stall) = (new Vector3(0, 0, 11), new Vector3(0, 1.25f, -91.6f), new Vector3(0, 0, -83), new Vector3(-3, 2, -20.6f));
        // describes each island from north to south, where a digit is a height and a dot is empty
        AddIsland(new Vector3(-6, 0, 0), "1000", "1000", "0000", ".000");
        AddPlatform(new Vector3(0, 0.6f, -5.5f));
        AddPlatform(new Vector3(3, 1.4f, -10));
        AddPlatform(new Vector3(0, 2, -14.5f));
        AddIsland(new Vector3(-6, 2, -28), "00122", "00012", "0000.");
        _platforms.Add(new FallingPlatform(new Vector3(8, 6, -33.5f)));
        _platforms.Add(new FallingPlatform(new Vector3(5, 6.6f, -38)));
        _platforms.Add(new FallingPlatform(new Vector3(1, 7.2f, -42.2f)));
        AddIsland(new Vector3(-4, 8, -52), "000", "000");
        AddIsland(new Vector3(-12, 0, -96), "0001000", "0000000", "0000000", "0000000", "0000000", "..000..");
        _creatures.AddRange([
            (CreatureKind.Grumble, new Vector3(4, 0, 2)),
            (CreatureKind.Grumble, new Vector3(-3, 2, -24)), (CreatureKind.Puffcap, new Vector3(2, 4, -28)),
            (CreatureKind.Grumble, new Vector3(2.5f, 8, -50)),
            (CreatureKind.Grumble, new Vector3(-8, 0, -92)), (CreatureKind.Grumble, new Vector3(8, 0, -92)),
            (CreatureKind.Puffcap, new Vector3(-5, 0, -96))]);
        DecorateRust();
        PlaceRustCoins();
    }

    private void DecorateRust()
    {
        AddProp("space/basemodule_B", new Vector3(-5.6f, 0, 8), 1.7f, 1.7f, 1.7f, MathHelper.PiOver2);
        AddProp("space/windturbine_tall", new Vector3(6.6f, 0, 12.4f), 2.4f, 0.6f, 4);
        AddProp("space/rocks_B", new Vector3(-6.4f, 2, -0.6f), 1.4f, 1, 1.3f);
        AddProp("space/basemodule_E", new Vector3(-6, 2, -27.6f), 1.7f, 1.7f, 2.6f);
        AddProp("space/drill_structure", new Vector3(-2, 2, -28.4f), 1.3f, 1.1f, 2.6f);
        AddProp("space/spacetruck", new Vector3(6, 2, -20.3f), 3, 0.9f, 1.4f, 0.5f);
        AddProp("space/windturbine_low", new Vector3(-4.6f, 8, -52.6f), 2.2f, 0.9f, 1.4f);
        AddProp("space/windturbine_tall", new Vector3(-12.6f, 0, -96.6f), 2.6f, 0.6f, 4);
        AddProp("space/basemodule_B", new Vector3(9, 0, -96), 1.7f, 1.7f, 1.7f);
        _pieces.Add(new Piece("space/lights", new Vector3(3.4f, 8, -52.8f), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(-3.4f, 8, -46.9f), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(-5, 0, -75), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(5, 0, -75), 1.6f));
        _pieces.Add(new Piece("space/rock_B", new Vector3(12.6f, 0, -89), 1.8f));

        _crates.AddRange([
            new Vector3(5, 0, 7), new Vector3(6.2f, 0, 7.4f), new Vector3(5.6f, 0, 8.6f), new Vector3(-5.6f, 2, 4),
            new Vector3(-6.4f, 2, -20.4f), new Vector3(-5, 2, -20.6f), new Vector3(9.2f, 6, -24.8f),
            new Vector3(3.8f, 8, -48), new Vector3(-12, 0, -92), new Vector3(-11, 0, -91), new Vector3(12, 0, -92.5f)]);
    }

    private void PlaceRustCoins()
    {
        AddArc(new Vector3(0, 0, 7), new Vector3(0, 0, 3), 0, 4);
        AddArc(new Vector3(0, 0, -1.6f), new Vector3(0, 0.6f, -5.5f), 1.4f, 3);
        AddArc(new Vector3(0, 0.6f, -5.5f), new Vector3(3, 1.4f, -10), 1.5f, 4);
        AddArc(new Vector3(3, 1.4f, -10), new Vector3(0, 2, -14.5f), 1.5f, 4);
        AddArc(new Vector3(8, 6, -33.5f), new Vector3(5, 6.6f, -38), 1.6f, 4);
        AddArc(new Vector3(5, 6.6f, -38), new Vector3(1, 7.2f, -42.2f), 1.6f, 4);
        // shows the way of the glide, which goes down slowly
        AddArc(new Vector3(0, 8.6f, -56), new Vector3(0, 2.4f, -72), 1.2f, 8);
    }

    private void BuildFerryRoad()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(0, 3.25f, -101.6f), new Vector3(-4, 0, -22.4f));
        AddIsland(new Vector3(-4, 0, 0), "100", "000", "000");
        _ferries.Add(new Ferry(new Vector3(0, 0, -5), new Vector3(0, 0, -13), 7));
        AddIsland(new Vector3(-4, 0, -22), "0001", "000.");
        // is a lift
        _ferries.Add(new Ferry(new Vector3(0, 0, -27), new Vector3(0, 6, -27), 7));
        AddIsland(new Vector3(-4, 6, -36), "010", "000");
        _ferries.Add(new Ferry(new Vector3(-5, 6, -41.5f), new Vector3(5, 6, -41.5f), 8));
        _ferries.Add(new Ferry(new Vector3(5, 7, -47), new Vector3(-5, 7, -47), 8));
        _platforms.Add(new FallingPlatform(new Vector3(0, 8, -53)));
        AddIsland(new Vector3(-4, 8, -64), "000", "000");
        _ferries.Add(new Ferry(new Vector3(0, 8, -69.5f), new Vector3(0, 2, -87), 10));
        AddIsland(new Vector3(-8, 2, -104), ".000.", "10001", "00000");
        _creatures.AddRange([
            (CreatureKind.Grumble, new Vector3(4, 0, 1)), (CreatureKind.Tumbler, new Vector3(-3, 0, -18.5f)),
            (CreatureKind.Puffcap, new Vector3(0, 8, -36)), (CreatureKind.Tumbler, new Vector3(4, 8, -63)),
            (CreatureKind.Tumbler, new Vector3(-6, 2, -96.5f)), (CreatureKind.Grumble, new Vector3(6, 2, -96.5f))]);

        AddProp("space/windturbine_tall", new Vector3(4.8f, 0, 7), 2.4f, 0.6f, 4);
        AddProp("space/rocks_B", new Vector3(-4.6f, 2, -0.6f), 1.3f, 1, 1.2f);
        AddProp("space/drill_structure", new Vector3(4.4f, 6, -36.6f), 1.3f, 1.1f, 2.6f);
        AddProp("space/spacetruck", new Vector3(-4.4f, 8, -64), 3, 0.9f, 1.4f, 0.5f);
        AddProp("space/basemodule_B", new Vector3(-8.4f, 4, -100.4f), 1.7f, 1.7f, 1.7f);
        AddLights(new Vector3(-3, 0, -1), new Vector3(3, 0, -1), new Vector3(-3, 6, -31.4f), new Vector3(3, 6, -31.4f), new Vector3(-3, 8, -65.4f), new Vector3(3, 8, -65.4f));

        _crates.AddRange([
            new Vector3(-4.8f, 0, 6), new Vector3(-5, 0, 7.4f), new Vector3(8, 2, -22.4f), new Vector3(8.8f, 2, -21), new Vector3(-4.8f, 6, -36.6f),
            new Vector3(5, 8, -59.4f), new Vector3(8.4f, 4, -100.6f), new Vector3(-9, 2, -94.8f)]);

        AddArc(new Vector3(0, 0, 6), new Vector3(0, 0, 1), 0, 4);
        AddArc(new Vector3(0, 0.4f, -5), new Vector3(0, 0.4f, -13), 0, 5);
        AddArc(new Vector3(0, 1.5f, -27), new Vector3(0, 6.5f, -27), 0, 4);
        AddArc(new Vector3(-5, 6.4f, -41.5f), new Vector3(5, 6.4f, -41.5f), 0, 5);
        AddArc(new Vector3(-5, 7.4f, -47), new Vector3(5, 7.4f, -47), 0, 5);
        AddArc(new Vector3(0, 8.6f, -69), new Vector3(0, 2.6f, -87), 0, 8);
    }

    private void BuildGeyserField()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(0, 21.25f, -115.6f), new Vector3(-4, 8, -32.4f));
        AddIsland(new Vector3(-4, 0, 0), "000", "000", "000");
        _geysers.Add(new Geyser(new Vector3(0, 0, 0)));
        AddIsland(new Vector3(-4, 6, -10), "100", "000");
        _platforms.Add(new FallingPlatform(new Vector3(3, 6.6f, -16.5f)));
        _platforms.Add(new FallingPlatform(new Vector3(-1, 7.4f, -21.5f)));
        AddIsland(new Vector3(-4, 8, -32), "000", "000");
        _geysers.Add(new Geyser(new Vector3(2, 8, -32), 0.4f));
        AddIsland(new Vector3(-4, 14, -42), "000", "000");
        // throws the hero over the long gap, which only a glide crosses
        _geysers.Add(new Geyser(new Vector3(0, 14, -42)));
        AddIsland(new Vector3(-4, 10, -80), "001", "000");
        AddIsland(new Vector3(0, 10, -90), "0");
        _geysers.Add(new Geyser(new Vector3(0, 10, -90), 0.5f));
        AddIsland(new Vector3(5, 15, -99), "0");
        _geysers.Add(new Geyser(new Vector3(5, 15, -99), 0.2f));
        AddIsland(new Vector3(-8, 20, -118), ".000.", "10001", "00000");
        _creatures.AddRange([
            (CreatureKind.Tumbler, new Vector3(4, 0, 4)), (CreatureKind.Tumbler, new Vector3(3, 6, -9)),
            (CreatureKind.Puffcap, new Vector3(-4, 14, -41)), (CreatureKind.Grumble, new Vector3(-3, 10, -78)),
            (CreatureKind.Tumbler, new Vector3(-6, 20, -110.5f)), (CreatureKind.Tumbler, new Vector3(6, 20, -110.5f))]);

        AddProp("space/rocks_B", new Vector3(-4.6f, 0, 0), 1.3f, 1, 1.2f);
        AddProp("space/basemodule_E", new Vector3(4.2f, 0, 8), 1.6f, 1.6f, 2.5f);
        AddProp("space/rocks_B", new Vector3(4.6f, 14, -42.6f), 1.3f, 1, 1.2f);
        AddProp("space/windturbine_low", new Vector3(-4.6f, 10, -80.6f), 2.2f, 0.9f, 1.4f);
        AddProp("space/drill_structure", new Vector3(8.4f, 22, -114.4f), 1.3f, 1.1f, 2.6f);
        AddLights(new Vector3(-3, 0, 2), new Vector3(3, 0, 2), new Vector3(-3, 14, -43.5f), new Vector3(3, 14, -43.5f), new Vector3(-5, 20, -109), new Vector3(5, 20, -109));

        _crates.AddRange([
            new Vector3(-4.8f, 0, 7), new Vector3(-5, 0, 8.4f), new Vector3(-4.6f, 8, -10.4f), new Vector3(5, 8, -27), new Vector3(4.8f, 14, -37),
            new Vector3(4.4f, 12, -80.6f), new Vector3(-8.6f, 22, -114.6f), new Vector3(-7.2f, 22, -114.4f), new Vector3(9, 20, -109)]);

        AddArc(new Vector3(0, 1.5f, 0), new Vector3(0, 7, 0), 0, 5);
        AddArc(new Vector3(3, 6.6f, -16.5f), new Vector3(-1, 7.4f, -21.5f), 1.6f, 4);
        AddArc(new Vector3(2, 9.5f, -32), new Vector3(2, 15, -32), 0, 5);
        AddArc(new Vector3(0, 21, -46), new Vector3(0, 12, -73), 1, 9);
        AddArc(new Vector3(0, 11.5f, -90), new Vector3(0, 17, -90), 0, 4);
        AddArc(new Vector3(5, 16.5f, -99), new Vector3(5, 22, -99), 0, 4);
    }
}
