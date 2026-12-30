using Microsoft.Xna.Framework;

namespace PlanetHopper;

public sealed partial class Course
{
    private void BuildGale()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(0, 7.25f, -109.6f), new Vector3(-3.4f, 8, -18.4f));
        AddIsland(new Vector3(-4, 0, 0), "000", "000", "000");
        AddWind(new Vector3(0, 0, -7), 2.6f, 9.5f);
        AddIsland(new Vector3(-4, 8, -18), "0000", "0000");
        AddWind(new Vector3(0, 0, -29), 2.6f, 11);
        AddWind(new Vector3(0, 0, -41), 2.6f, 11);
        AddIsland(new Vector3(-4, 8, -56), "010", "000");
        AddWind(new Vector3(0, 2, -64), 2.6f, 20.5f);
        AddIsland(new Vector3(-4, 18, -76), "000", "000");
        AddIsland(new Vector3(-8, 6, -112), "00100", "00000", "00000", ".000.");
        _creatures.AddRange([
            (CreatureKind.Grumble, new Vector3(6, 8, -16)), (CreatureKind.Puffcap, new Vector3(0, 10, -56)),
            (CreatureKind.Grumble, new Vector3(-3.5f, 18, -75)), (CreatureKind.Grumble, new Vector3(-6, 6, -104)),
            (CreatureKind.Grumble, new Vector3(6, 6, -104)), (CreatureKind.Puffcap, new Vector3(7, 6, -111))]);

        AddProp("space/windturbine_tall", new Vector3(-4.8f, 0, 0), 2.4f, 0.6f, 4);
        AddProp("space/windturbine_tall", new Vector3(8.8f, 8, -18.8f), 2.4f, 0.6f, 4);
        AddProp("space/windturbine_low", new Vector3(4.4f, 8, -56), 2.2f, 0.9f, 1.4f);
        AddProp("space/windturbine_tall", new Vector3(4.8f, 18, -76.8f), 2.6f, 0.6f, 4);
        AddProp("space/basemodule_E", new Vector3(-7.6f, 6, -111.6f), 1.7f, 1.7f, 2.6f);
        AddProp("space/rocks_B", new Vector3(4.6f, 0, 1), 1.3f, 1, 1.2f);
        _pieces.Add(new Piece("space/lights", new Vector3(-5.2f, 8, -50.8f), 1.6f));
        _pieces.Add(new Piece("space/lights", new Vector3(5.2f, 8, -50.8f), 1.6f));

        _crates.AddRange([
            new Vector3(4.6f, 0, 7), new Vector3(5, 0, 8.4f), new Vector3(-4.8f, 0, 5), new Vector3(8.6f, 8, -13.4f), new Vector3(7.4f, 8, -13),
            new Vector3(-5, 8, -54), new Vector3(4.8f, 18, -71), new Vector3(8.8f, 6, -106), new Vector3(-8.8f, 6, -106)]);

        // shows the way up in the wind, then the glide between two winds
        AddArc(new Vector3(0, 2, -7), new Vector3(0, 8.4f, -7), 0, 6);
        AddArc(new Vector3(0, 9.5f, -21), new Vector3(0, 8, -27), 1.5f, 4);
        AddArc(new Vector3(0, 9.6f, -31), new Vector3(0, 7, -39), 1.2f, 5);
        AddArc(new Vector3(0, 10, -43), new Vector3(0, 8, -50), 1.2f, 4);
        AddArc(new Vector3(0, 9, -64), new Vector3(0, 19.4f, -64), 0, 9);
        AddArc(new Vector3(0, 18.6f, -80), new Vector3(0, 9, -100), 1.5f, 8);
    }

    private void BuildWindRoad()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(16, 13.25f, -135.6f), new Vector3(-4, 6, -62.4f));
        AddIsland(new Vector3(-4, 0, 0), "001", "000", "000");
        AddWind(new Vector3(0, 0, -7), 2.6f, 9.5f);
        AddStream(new Vector3(-5, 3, -52), new Vector3(5, 13, -10), new Vector3(0, 0, -9));
        AddIsland(new Vector3(-4, 6, -62), "0000", "000.");
        // turns to the right, then back to the left
        AddWind(new Vector3(0, 6, -70), 2.6f, 17);
        AddStream(new Vector3(-4, 8, -88), new Vector3(33, 19, -74), new Vector3(9, 0, 0));
        AddIsland(new Vector3(36, 10, -84), "000", "000");
        AddWind(new Vector3(40, 10, -91), 2.6f, 23);
        AddStream(new Vector3(17, 14, -122), new Vector3(44, 26, -94), new Vector3(-6, 0, -7));
        AddIsland(new Vector3(8, 12, -138), ".000.", "10001", "00000");
        _creatures.AddRange([
            (CreatureKind.Flutter, new Vector3(-3, 0, 2)), (CreatureKind.Flutter, new Vector3(3, 6, -58)), (CreatureKind.Grumble, new Vector3(6, 6, -62)),
            (CreatureKind.Flutter, new Vector3(37, 10, -82)), (CreatureKind.Puffcap, new Vector3(44, 10, -84)),
            (CreatureKind.Flutter, new Vector3(10, 12, -130)), (CreatureKind.Flutter, new Vector3(22, 12, -130))]);

        AddProp("space/windturbine_tall", new Vector3(-4.8f, 0, -0.4f), 2.4f, 0.6f, 4);
        AddProp("space/windturbine_tall", new Vector3(8.8f, 6, -63), 2.4f, 0.6f, 4);
        AddProp("space/windturbine_low", new Vector3(36, 10, -85), 2.2f, 0.9f, 1.4f);
        AddProp("space/basemodule_E", new Vector3(8, 14, -134.4f), 1.7f, 1.7f, 2.6f);
        AddLights(new Vector3(-3, 0, -1), new Vector3(3, 0, -1), new Vector3(-3, 6, -63.4f), new Vector3(3, 6, -63.4f), new Vector3(37, 10, -78.6f), new Vector3(43, 10, -78.6f));

        _crates.AddRange([
            new Vector3(4.6f, 2, -0.6f), new Vector3(4.8f, 0, 7.4f), new Vector3(-4.8f, 6, -57), new Vector3(7, 6, -60.8f), new Vector3(45, 10, -79.4f),
            new Vector3(24.4f, 14, -134.6f), new Vector3(23, 14, -134.4f), new Vector3(7, 12, -129)]);

        AddArc(new Vector3(0, 2, -7), new Vector3(0, 8, -7), 0, 5);
        AddArc(new Vector3(0, 8, -12), new Vector3(0, 8.5f, -50), 1.5f, 14);
        AddArc(new Vector3(0, 8, -70), new Vector3(0, 15, -70), 0, 6);
        AddArc(new Vector3(3, 14, -80), new Vector3(32, 13, -82), 1, 10);
        AddArc(new Vector3(40, 12, -91), new Vector3(40, 21, -91), 0, 7);
        AddArc(new Vector3(38, 20, -98), new Vector3(20, 18, -120), 1, 9);
    }

    private void BuildMothNest()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(0, 1.25f, -49.6f), new Vector3(-4, 6, -18.4f));
        AddIsland(new Vector3(-4, 0, 0), "000", "000", "000");
        AddWind(new Vector3(0, 0, -7), 2.6f, 9.5f);
        AddIsland(new Vector3(-4, 6, -18), "000", "000");
        AddIsland(new Vector3(-12, 0, -52), "1000001", "0000000", "0000000", "0000000", "0000000", ".00000.");
        // lifts the hero over the back of the moth
        AddWind(new Vector3(-9.6f, 0, -40), 2.2f, 13);
        AddWind(new Vector3(9.6f, 0, -40), 2.2f, 13);
        BossHome = new Vector3(0, 0, -40);
        _creatures.AddRange([(CreatureKind.Flutter, new Vector3(3, 0, 2)), (CreatureKind.Flutter, new Vector3(3, 6, -16))]);

        AddProp("space/windturbine_tall", new Vector3(-4.8f, 0, -0.4f), 2.4f, 0.6f, 4);
        AddProp("space/windturbine_tall", new Vector3(-12.6f, 2, -52.6f), 2.6f, 0.6f, 4);
        AddProp("space/windturbine_tall", new Vector3(12.6f, 2, -52.6f), 2.6f, 0.6f, 4);
        AddLights(new Vector3(-5, 0, -31.4f), new Vector3(5, 0, -31.4f), new Vector3(-4.6f, 0, -44.6f), new Vector3(4.6f, 0, -44.6f));

        _crates.AddRange([
            new Vector3(4.6f, 0, 7), new Vector3(5, 0, 8.4f), new Vector3(4.8f, 6, -18.8f), new Vector3(-13, 0, -35), new Vector3(13, 0, -35),
            new Vector3(-11.6f, 2, -51), new Vector3(11.6f, 2, -51)]);

        AddArc(new Vector3(0, 2, -7), new Vector3(0, 8, -7), 0, 5);
        AddArc(new Vector3(0, 6.4f, -21), new Vector3(0, 1, -30), 1, 5);
        AddArc(new Vector3(-9.6f, 2, -40), new Vector3(-9.6f, 10, -40), 0, 5);
        AddArc(new Vector3(9.6f, 2, -40), new Vector3(9.6f, 10, -40), 0, 5);
    }
}
