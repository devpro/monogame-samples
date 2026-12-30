using Microsoft.Xna.Framework;

namespace PlanetHopper;

public sealed partial class Course
{
    private void BuildSea()
    {
        // keeps the surface under the grass, and hides the feet of the islands
        Depth = -2.2f;
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(0, 1.25f, -121.6f), new Vector3(-5, 1, -29.4f));
        AddIsland(new Vector3(-4, 0, 0), "001", "000", "000");
        AddJellyfish(new Vector3(0, 0, -9));
        AddJellyfish(new Vector3(0, 0, -17));
        AddIsland(new Vector3(-6, 1, -32), "0012", "0000");
        AddJellyfish(new Vector3(0, 0, -41));
        AddJellyfish(new Vector3(4, 0, -48));
        AddJellyfish(new Vector3(0, 0, -55));
        AddIsland(new Vector3(-4, 3, -68), "000", "000");
        AddWind(new Vector3(0, 0, -77), 2.6f, 11);
        AddIsland(new Vector3(-4, 8, -90), "020", "000");
        AddJellyfish(new Vector3(0, 0, -108));
        AddIsland(new Vector3(-8, 0, -126), "20002", "10001", "00000");
        _creatures.AddRange([
            (CreatureKind.Grumble, new Vector3(-3, 0, 1)), (CreatureKind.Grumble, new Vector3(4, 1, -28)),
            (CreatureKind.Puffcap, new Vector3(6, 5, -32)), (CreatureKind.Grumble, new Vector3(-3.6f, 3, -67)),
            (CreatureKind.Puffcap, new Vector3(0, 12, -90)), (CreatureKind.Grumble, new Vector3(-4.6f, 0, -118)),
            (CreatureKind.Grumble, new Vector3(4.6f, 0, -118))]);

        AddProp("space/basemodule_B", new Vector3(-4, 0, 7.6f), 1.6f, 1.6f, 1.6f);
        AddProp("space/windturbine_tall", new Vector3(4.8f, 3, -68.8f), 2.2f, 0.6f, 3.8f);
        AddProp("space/rocks_B", new Vector3(-6.6f, 1, -32.8f), 1.2f, 0.9f, 1.1f);
        AddProp("space/solarpanel", new Vector3(4.6f, 8, -90), 2, 0.8f, 0.8f);
        _pieces.Add(new Piece("space/lights", new Vector3(-5.2f, 8, -85), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(5.2f, 8, -85), 1.6f));

        _crates.AddRange([
            new Vector3(4.8f, 0, 6), new Vector3(5, 0, 7.4f), new Vector3(4, 2, -0.6f), new Vector3(2, 3, -32.6f), new Vector3(-5, 3, -64),
            new Vector3(-4.6f, 8, -91), new Vector3(-8, 4, -126.6f), new Vector3(8, 4, -126.6f), new Vector3(9, 0, -117.4f)]);

        AddArc(new Vector3(0, 0, -2), new Vector3(0, -1, -9), 2, 3);
        AddArc(new Vector3(0, -1, -9), new Vector3(0, -1, -17), 3.6f, 5);
        AddArc(new Vector3(0, -1, -17), new Vector3(0, 1, -26), 3.6f, 5);
        AddArc(new Vector3(0, -1, -41), new Vector3(4, -1, -48), 3.6f, 5);
        AddArc(new Vector3(4, -1, -48), new Vector3(0, -1, -55), 3.6f, 5);
        AddArc(new Vector3(0, 3.6f, -77), new Vector3(0, 10, -77), 0, 6);
        AddArc(new Vector3(0, 8.6f, -93), new Vector3(0, 2, -114), 1.4f, 7);
    }

    private void BuildSlowTide()
    {
        (Depth, Tide) = (-3, 1.6f);
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(0, 1.25f, -99.6f), new Vector3(-4, 0, -24.4f));
        AddIsland(new Vector3(-4, 0, 0), "001", "000", "000");
        // are under the sea at high tide
        AddPlatform(new Vector3(0, -2.4f, -6));
        AddPlatform(new Vector3(2, -2.4f, -11));
        AddPlatform(new Vector3(0, -2.4f, -15.6f));
        AddIsland(new Vector3(-4, 0, -24), "0000", "000.");
        // is high enough for the next island at high tide only
        AddRaft(0, -30.4f);
        AddIsland(new Vector3(-4, 2, -40), "001", "000");
        AddRaft(3, -47);
        AddRaft(-2, -53);
        AddIsland(new Vector3(-4, 2, -64), "010", "000");
        AddPlatform(new Vector3(0, -2.4f, -70.4f));
        AddPlatform(new Vector3(3.6f, -2.4f, -75));
        AddPlatform(new Vector3(1, -2.4f, -80));
        AddPlatform(new Vector3(-2, -2.4f, -85));
        AddPlatform(new Vector3(0, -2.4f, -89.6f));
        AddIsland(new Vector3(-8, 0, -102), ".000.", "10001", "00000");
        _creatures.AddRange([
            (CreatureKind.Clam, new Vector3(-3, 0, 2)), (CreatureKind.Clam, new Vector3(3, 0, -20)), (CreatureKind.Grumble, new Vector3(6.4f, 0, -24)),
            (CreatureKind.Clam, new Vector3(-3, 2, -39)), (CreatureKind.Puffcap, new Vector3(0, 4, -64)), (CreatureKind.Clam, new Vector3(3.6f, 2, -60.6f)),
            (CreatureKind.Clam, new Vector3(-6, 0, -95)), (CreatureKind.Clam, new Vector3(6, 0, -95))]);

        AddProp("space/basemodule_B", new Vector3(-4, 0, 7.6f), 1.6f, 1.6f, 1.6f);
        AddProp("space/rocks_B", new Vector3(4.6f, 4, -40.6f), 1.2f, 0.9f, 1.1f);
        AddProp("space/windturbine_tall", new Vector3(-4.8f, 2, -64.8f), 2.2f, 0.6f, 3.8f);
        AddLights(new Vector3(-3, 0, -1), new Vector3(3, 0, -1), new Vector3(-3, 0, -25.4f), new Vector3(3, 0, -25.4f), new Vector3(-3, 2, -65.4f), new Vector3(3, 2, -65.4f));

        _crates.AddRange([
            new Vector3(4.6f, 2, -0.6f), new Vector3(5, 0, 7.4f), new Vector3(8.8f, 0, -25), new Vector3(3.4f, 4, -40), new Vector3(5, 2, -35),
            new Vector3(5, 2, -64.6f), new Vector3(-8.4f, 2, -98.6f), new Vector3(8.4f, 2, -98.6f), new Vector3(9, 0, -93)]);

        AddArc(new Vector3(0, -2.4f, -6), new Vector3(2, -2.4f, -11), 1.6f, 3);
        AddArc(new Vector3(2, -2.4f, -11), new Vector3(0, -2.4f, -15.6f), 1.6f, 3);
        AddArc(new Vector3(3, 0.4f, -47), new Vector3(-2, 0.4f, -53), 1.6f, 5);
        AddArc(new Vector3(0, -2.4f, -70.4f), new Vector3(3.6f, -2.4f, -75), 1.6f, 3);
        AddArc(new Vector3(3.6f, -2.4f, -75), new Vector3(1, -2.4f, -80), 1.6f, 3);
        AddArc(new Vector3(1, -2.4f, -80), new Vector3(-2, -2.4f, -85), 1.6f, 3);
    }

    private void BuildCrabThrone()
    {
        Depth = -2.2f;
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(0, 1.25f, -46.6f), new Vector3(-4, 0, -0.4f));
        AddIsland(new Vector3(-4, 0, 0), "000", "000", "000");
        AddJellyfish(new Vector3(0, 0, -9));
        AddJellyfish(new Vector3(0, 0, -17));
        // keeps two rocks out of the sea when the crab calls it
        AddIsland(new Vector3(-12, 0, -48), ".00000.", "0000000", "0000000", "1000001", "0000000", ".00000.");
        BossHome = new Vector3(0, 0, -39.5f);
        _creatures.AddRange([(CreatureKind.Clam, new Vector3(3, 0, 2))]);

        AddProp("space/basemodule_B", new Vector3(-4, 0, 7.6f), 1.6f, 1.6f, 1.6f);
        AddProp("space/windturbine_low", new Vector3(8.4f, 0, -48.6f), 2, 0.8f, 1.3f);
        AddLights(new Vector3(-3, 0, -1), new Vector3(3, 0, -1), new Vector3(-9, 0, -27), new Vector3(9, 0, -27));

        _crates.AddRange([
            new Vector3(4.8f, 0, 7), new Vector3(5, 0, 8.4f), new Vector3(-13, 0, -43.4f), new Vector3(13, 0, -43.4f), new Vector3(-9, 0, -49)]);

        AddArc(new Vector3(0, 0, -2), new Vector3(0, -1, -9), 2, 3);
        AddArc(new Vector3(0, -1, -9), new Vector3(0, -1, -17), 3.6f, 5);
        AddArc(new Vector3(0, -1, -17), new Vector3(0, 0, -26), 3.6f, 5);
    }

    private void AddRaft(float x, float z)
    {
        _rafts.Add(new Raft(new Vector3(x, 0, z), GetSea(0)));
    }
}
