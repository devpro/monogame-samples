using Microsoft.Xna.Framework;

namespace PlanetHopper;

public sealed partial class Course
{
    private void BuildMoon()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 5), new Vector3(0, 15.25f, -148.6f), new Vector3(-6, 12, -60.4f));
        AddIsland(new Vector3(-4, 0, 0), "000", "000");
        AddPlatform(new Vector3(0, 2.4f, -13));
        AddPlatform(new Vector3(6, 5.6f, -27));
        AddPlatform(new Vector3(-2, 9, -41));
        AddIsland(new Vector3(-6, 12, -60), "0130", "0000");
        _platforms.Add(new FallingPlatform(new Vector3(0, 13, -76)));
        _platforms.Add(new FallingPlatform(new Vector3(-6, 16, -90)));
        _platforms.Add(new FallingPlatform(new Vector3(2, 19, -104)));
        AddIsland(new Vector3(-4, 20, -124), "000", "000");
        AddIsland(new Vector3(-8, 14, -152), "30003", "10001", "00000");
        _creatures.AddRange([
            (CreatureKind.Grumble, new Vector3(4, 12, -56)), (CreatureKind.Puffcap, new Vector3(2, 18, -60)),
            (CreatureKind.Grumble, new Vector3(-3, 20, -122)), (CreatureKind.Puffcap, new Vector3(3.6f, 20, -125)),
            (CreatureKind.Grumble, new Vector3(-4.6f, 14, -144)), (CreatureKind.Grumble, new Vector3(4.6f, 14, -144))]);

        AddProp("space/basemodule_E", new Vector3(-3.6f, 0, -0.2f), 1.6f, 1.6f, 2.5f);
        AddProp("space/spacetruck", new Vector3(4.4f, 0, 0), 3, 0.9f, 1.4f, 0.4f);
        AddProp("space/basemodule_B", new Vector3(5.8f, 12, -60), 1.6f, 1.6f, 1.6f);
        AddProp("space/drill_structure", new Vector3(-4, 20, -125), 1.3f, 1.1f, 2.6f);
        AddProp("space/rocks_B", new Vector3(8, 14, -144), 1.3f, 1, 1.2f);
        _pieces.Add(new Piece("space/lights", new Vector3(5, 0, 5), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(-5, 14, -142), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(5, 14, -142), 1.6f));

        // hides some crates on the towers, which only a high jump reaches
        _crates.AddRange([
            new Vector3(-4.8f, 0, 4), new Vector3(-5, 0, 5.4f), new Vector3(3.2f, 18, -61), new Vector3(-7, 12, -55.4f), new Vector3(4.8f, 20, -119.4f),
            new Vector3(-8.6f, 20, -153), new Vector3(-7.2f, 20, -153.2f), new Vector3(8.6f, 20, -153), new Vector3(7.2f, 20, -153.2f)]);

        AddArc(new Vector3(0, 0, -2), new Vector3(0, 2.4f, -13), 3.4f, 5);
        AddArc(new Vector3(0, 2.4f, -13), new Vector3(6, 5.6f, -27), 3.4f, 5);
        AddArc(new Vector3(6, 5.6f, -27), new Vector3(-2, 9, -41), 3.4f, 5);
        AddArc(new Vector3(-2, 9, -41), new Vector3(0, 12, -54), 3.4f, 5);
        AddArc(new Vector3(0, 13, -76), new Vector3(-6, 16, -90), 3.4f, 5);
        AddArc(new Vector3(-6, 16, -90), new Vector3(2, 19, -104), 3.4f, 5);
        AddArc(new Vector3(0, 20.5f, -127), new Vector3(0, 14.5f, -140), 3, 5);
    }

    private void AddStones(params (Vector3 Top, bool IsAmber)[] stones)
    {
        _stones.AddRange(stones.Select(stone => new MoonStone(this, stone.Top, stone.IsAmber)));
    }

    private void BuildTwinMoons()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 5), new Vector3(0, 15.25f, -125.6f), new Vector3(-6, 6, -56.4f));
        AddIsland(new Vector3(-4, 0, 0), "001", "000");
        AddStones(
            (new Vector3(0, 1, -11), true), (new Vector3(5, 2.5f, -21), false), (new Vector3(-1, 4, -31), true), (new Vector3(0, 5, -41), false));
        AddIsland(new Vector3(-6, 6, -56), "0002", "0000");
        AddStones(
            (new Vector3(-4, 7, -67), false), (new Vector3(-6, 8.5f, -77), true), (new Vector3(3, 10, -86), false),
            (new Vector3(4, 12, -96), true), (new Vector3(-2, 13, -107), false),
            // are a second way to more coins
            (new Vector3(6, 8, -68), true), (new Vector3(11, 10, -77), false), (new Vector3(12, 12, -88), true));
        AddIsland(new Vector3(-8, 14, -128), "20002", "10001", "00000");
        _creatures.AddRange([
            (CreatureKind.Shade, new Vector3(-3, 0, 0)), (CreatureKind.Shade, new Vector3(2, 6, -54)), (CreatureKind.Puffcap, new Vector3(6, 10, -56)),
            (CreatureKind.Shade, new Vector3(-6, 14, -121)), (CreatureKind.Shade, new Vector3(6, 14, -121))]);

        AddProp("space/basemodule_E", new Vector3(-4, 0, 4), 1.6f, 1.6f, 2.5f);
        AddProp("space/solarpanel", new Vector3(3.4f, 6, -57), 2, 0.8f, 0.8f);
        AddProp("space/drill_structure", new Vector3(8.4f, 16, -124.4f), 1.3f, 1.1f, 2.6f);
        AddLights(new Vector3(-3, 0, -1), new Vector3(3, 0, -1), new Vector3(-3, 6, -57.4f), new Vector3(-5, 14, -119), new Vector3(5, 14, -119));

        _crates.AddRange([
            new Vector3(4.6f, 2, -0.6f), new Vector3(4.8f, 0, 4.6f), new Vector3(-7, 6, -51), new Vector3(7, 6, -51),
            new Vector3(-8.6f, 18, -128.6f), new Vector3(-7.2f, 18, -128.4f), new Vector3(8.4f, 18, -128.6f)]);

        AddArc(new Vector3(0, 0, -2), new Vector3(0, 1, -11), 3.4f, 4);
        AddArc(new Vector3(0, 1, -11), new Vector3(5, 2.5f, -21), 3.4f, 4);
        AddArc(new Vector3(5, 2.5f, -21), new Vector3(-1, 4, -31), 3.4f, 4);
        AddArc(new Vector3(-4, 7, -67), new Vector3(-6, 8.5f, -77), 3.4f, 4);
        AddArc(new Vector3(6, 8, -68), new Vector3(11, 10, -77), 3.4f, 5);
        AddArc(new Vector3(11, 10, -77), new Vector3(12, 12, -88), 3.4f, 5);
        AddArc(new Vector3(12, 12, -88), new Vector3(4, 12, -96), 3.4f, 5);
        AddArc(new Vector3(-2, 13, -107), new Vector3(0, 14, -118), 3.4f, 4);
    }

    private void BuildSilentQuarry()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 5), new Vector3(0, 3.25f, -63.6f), new Vector3(-4, 0, -0.4f));
        AddIsland(new Vector3(-4, 0, 0), "000", "000");
        AddStones((new Vector3(0, 1, -11), true), (new Vector3(0, 2, -22), false));
        _platforms.Add(new FallingPlatform(new Vector3(0, 3, -32)));
        AddIsland(new Vector3(-16, 2, -66), "..00000..", "000000000", "000000000", "000000000", "000000000", ".0000000.");
        BossHome = new Vector3(0, 2, -55);
        _creatures.AddRange([(CreatureKind.Shade, new Vector3(4, 0, 1))]);

        AddProp("space/drill_structure", new Vector3(-8.4f, 2, -66.4f), 1.3f, 1.1f, 2.6f);
        AddProp("space/basemodule_B", new Vector3(8, 2, -66), 1.6f, 1.6f, 1.6f);
        AddLights(new Vector3(-3, 0, -1), new Vector3(3, 0, -1), new Vector3(-4.6f, 2, -45), new Vector3(4.6f, 2, -45));

        _crates.AddRange([
            new Vector3(4.8f, 0, 4.4f), new Vector3(5, 0, 3), new Vector3(-17, 2, -62), new Vector3(17, 2, -62), new Vector3(-13, 2, -45), new Vector3(13, 2, -45)]);

        AddArc(new Vector3(0, 0, -2), new Vector3(0, 1, -11), 3.4f, 4);
        AddArc(new Vector3(0, 1, -11), new Vector3(0, 2, -22), 3.4f, 4);
        AddArc(new Vector3(0, 3, -32), new Vector3(0, 2, -44), 3.4f, 5);
    }
}
