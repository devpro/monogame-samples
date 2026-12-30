using Microsoft.Xna.Framework;

namespace PlanetHopper;

public sealed partial class Course
{
    // is the ground of the gorge under the water
    private const float SeaBed = -16;

    /// <summary>
    /// Gets the sides of the ground under the water, if there is one: the lowest and the highest place.
    /// </summary>
    public BoundingBox? Gorge { get; private set; }

    private void BuildFirstDive()
    {
        (Start, Goal, Stall) = (new Vector3(0, 0, 9), new Vector3(0, -14.75f, -104.6f), new Vector3(-4, 0, -0.4f));
        AddGorge(-116);
        AddIsland(new Vector3(-4, 0, 0), "000", "000", "000");
        AddWall(-20, "######", "######", "######", "##..##");
        // lifts the hero to the next hole
        AddStream(new Vector3(-8, SeaBed, -40), new Vector3(0, -4, -32), new Vector3(0, 3.5f, 0));
        AddWall(-46, "######", "#..###", "######", "######");
        AddWall(-72, "######", "######", "###..#", "######");
        AddStream(new Vector3(0, -13, -88), new Vector3(8, -7, -52), new Vector3(0, 0, -4));
        AddWall(-92, "######", "######", "######", "##..##");
        _creatures.AddRange([
            (CreatureKind.Puffling, new Vector3(5, -12, -28)), (CreatureKind.Puffling, new Vector3(6, -8, -38)), (CreatureKind.Puffling, new Vector3(-6, -12, -58)),
            (CreatureKind.Puffling, new Vector3(-6, -9, -80)), (CreatureKind.Puffling, new Vector3(7, -13, -97))]);

        AddProp("space/basemodule_B", new Vector3(4, 0, 7.6f), 1.6f, 1.6f, 1.6f);
        AddProp("space/spacetruck", new Vector3(7, SeaBed, -14), 3, 0.9f, 1.4f, 0.8f);
        AddProp("space/basemodule_E", new Vector3(-8, SeaBed, -62), 1.7f, 1.7f, 2.6f);
        AddProp("space/rocks_B", new Vector3(9, SeaBed, -34), 1.6f, 1.2f, 1.5f);
        AddProp("space/rocks_B", new Vector3(-9, SeaBed, -84), 1.6f, 1.2f, 1.5f);
        AddLights(
            new Vector3(-3, 0, -1), new Vector3(3, 0, -1), new Vector3(-5, SeaBed, -16), new Vector3(5, SeaBed, -16), new Vector3(-9, SeaBed, -42),
            new Vector3(9, SeaBed, -68), new Vector3(-5, SeaBed, -88), new Vector3(5, SeaBed, -88), new Vector3(-5, SeaBed, -108), new Vector3(5, SeaBed, -108));

        _crates.AddRange([
            new Vector3(-4.8f, 0, 6), new Vector3(-9, SeaBed, -12), new Vector3(-10, SeaBed, -28), new Vector3(10, SeaBed, -42), new Vector3(9, SeaBed, -56),
            new Vector3(-10, SeaBed, -68), new Vector3(10, SeaBed, -86), new Vector3(-10, SeaBed, -108), new Vector3(10, SeaBed, -108)]);

        AddArc(new Vector3(0, -3, -6), new Vector3(0, -14, -19), 0, 7);
        AddArc(new Vector3(-4, -14, -36), new Vector3(-4, -6, -36), 0, 5);
        AddArc(new Vector3(4, -10, -54), new Vector3(4, -10, -84), 0, 9);
        AddArc(new Vector3(0, -14, -90), new Vector3(0, -14, -96), 0, 3);
    }

    private void BuildBellGates()
    {
        (Start, Goal, Stall) = (new Vector3(0, SeaBed, 9), new Vector3(0, -14.75f, -104.6f), new Vector3(-6, SeaBed, 1));
        AddGorge(-116);
        AddWall(-16, "######", "######", "######", "##.###");
        AddGate(new Vector3(-2, SeaBed, -16), new Vector3(6, -9, -6));
        AddWall(-44, "######", "######", "###.##", "######");
        AddGate(new Vector3(2, -12, -44), new Vector3(-8, -5, -30), new Vector3(8, -14, -36));
        AddWall(-76, "######", "######", "######", "##.###");
        AddGate(new Vector3(-2, SeaBed, -76), new Vector3(-9, -13, -56), new Vector3(9, -4, -60), new Vector3(8, -13, -71));
        AddStream(new Vector3(4, SeaBed, -64), new Vector3(12, -4, -54), new Vector3(0, 3.5f, 0));
        AddStream(new Vector3(-6, SeaBed, -98), new Vector3(2, -10, -78), new Vector3(0, 0, -4));
        _creatures.AddRange([
            (CreatureKind.Puffling, new Vector3(-6, -11, -24)), (CreatureKind.Puffling, new Vector3(6, -9, -26)), (CreatureKind.Puffling, new Vector3(0, -7, -54)),
            (CreatureKind.Puffling, new Vector3(-5, -10, -66)), (CreatureKind.Puffling, new Vector3(6, -12, -90)), (CreatureKind.Puffling, new Vector3(-7, -9, -96))]);

        AddProp("space/basemodule_E", new Vector3(7, SeaBed, 6), 1.7f, 1.7f, 2.6f);
        AddProp("space/rocks_B", new Vector3(-9, SeaBed, -38), 1.6f, 1.2f, 1.5f);
        AddProp("space/spacetruck", new Vector3(4, SeaBed, -50), 3, 0.9f, 1.4f, 2.1f);
        AddProp("space/rocks_B", new Vector3(9, SeaBed, -84), 1.6f, 1.2f, 1.5f);
        AddLights(
            new Vector3(-6, SeaBed, -13), new Vector3(2, SeaBed, -13), new Vector3(-2, SeaBed, -40), new Vector3(6, SeaBed, -40), new Vector3(-6, SeaBed, -73),
            new Vector3(2, SeaBed, -73), new Vector3(-5, SeaBed, -108), new Vector3(5, SeaBed, -108));

        _crates.AddRange([
            new Vector3(9, SeaBed, -11), new Vector3(-10, SeaBed, -11), new Vector3(10, SeaBed, -28), new Vector3(-10, SeaBed, -26), new Vector3(-10, SeaBed, -50),
            new Vector3(10, SeaBed, -50), new Vector3(-10, SeaBed, -88), new Vector3(10, SeaBed, -108)]);

        AddArc(new Vector3(0, -14, 2), new Vector3(5, -10, -5), 0, 5);
        AddArc(new Vector3(-2, -14, -20), new Vector3(-8, -6, -28), 0, 6);
        AddArc(new Vector3(8, -13, -59), new Vector3(8, -5, -59), 0, 5);
        AddArc(new Vector3(-2, -14, -80), new Vector3(-2, -14, -96), 0, 6);
    }

    private void BuildDarkLantern()
    {
        (Start, Goal, Stall) = (new Vector3(0, SeaBed, 9), new Vector3(0, -14.75f, -66.6f), new Vector3(-6, SeaBed, 1));
        AddGorge(-80);
        AddWall(-14, "######", "##..##", "######", "######");
        BossHome = new Vector3(0, -10, -46);
        _creatures.AddRange([(CreatureKind.Puffling, new Vector3(4, -11, -4))]);

        AddProp("space/basemodule_B", new Vector3(7, SeaBed, 5), 1.6f, 1.6f, 1.6f);
        AddProp("space/rocks_B", new Vector3(-9, SeaBed, -32), 1.6f, 1.2f, 1.5f);
        AddProp("space/rocks_B", new Vector3(9, SeaBed, -54), 1.6f, 1.2f, 1.5f);
        AddLights(new Vector3(-4, SeaBed, -11), new Vector3(4, SeaBed, -11), new Vector3(-10, SeaBed, -22), new Vector3(10, SeaBed, -22), new Vector3(-10, SeaBed, -70), new Vector3(10, SeaBed, -70));

        _crates.AddRange([
            new Vector3(-10, SeaBed, -8), new Vector3(10, SeaBed, -8), new Vector3(-10, SeaBed, -40), new Vector3(10, SeaBed, -40), new Vector3(-10, SeaBed, -62),
            new Vector3(10, SeaBed, -62)]);

        AddArc(new Vector3(0, -14, 4), new Vector3(0, -6, -13), 0, 6);
        AddArc(new Vector3(0, -6, -17), new Vector3(0, -12, -28), 0, 5);
    }

    /// <summary>
    /// Digs the gorge between two cliffs, from behind the start to a place, and fills it with water. No jump from the water reaches the top.
    /// </summary>
    private void AddGorge(float end)
    {
        const float width = 12;
        const float start = 24;
        (Depth, Surface) = (SeaBed - 10, -1.2f);
        Gorge = new BoundingBox(new Vector3(-width, SeaBed, end + 4), new Vector3(width, 8, start - 4));
        _solids.Add(new BoundingBox(new Vector3(-width, SeaBed - 4, end), new Vector3(width, SeaBed, start)));
        for (var z = start; z >= end; z -= 8)
        {
            AddCliff(-width - 4, z);
            AddCliff(width + 4, z);
        }

        for (var x = -8; x <= 8; x += 8)
        {
            AddCliff(x, start);
            AddCliff(x, end);
        }
    }

    private void AddCliff(float x, float z)
    {
        for (var y = -12; y <= 4; y += 8)
        {
            _pieces.Add(new Piece("space/terrain_tall", new Vector3(x, y, z), 4));
        }

        _solids.Add(new BoundingBox(new Vector3(x - 4, SeaBed, z - 4), new Vector3(x + 4, 8, z + 4)));
    }

    /// <summary>
    /// Closes the gorge with a wall. Each text is a row of blocks from the surface to the ground, where a dot is a hole.
    /// </summary>
    private void AddWall(float z, params string[] rows)
    {
        for (var x = -8; x <= 8; x += 8)
        {
            _pieces.Add(new Piece("space/terrain_tall", new Vector3(x, 4, z), 4));
        }

        _solids.Add(new BoundingBox(new Vector3(-12, 0, z - 4), new Vector3(12, 8, z + 4)));
        for (var row = 0; row < rows.Length; row++)
        {
            for (var column = 0; column < rows[row].Length; column++)
            {
                if (rows[row][column] == '#')
                {
                    var center = new Vector3((column * TileSize) - 10, -2 - (row * TileSize), z);
                    _pieces.Add(new Piece("space/terrain_tall", center, 2));
                    _solids.Add(new BoundingBox(center - new Vector3(TileSize / 2), center + new Vector3(TileSize / 2)));
                }
            }
        }
    }

    private void AddGate(Vector3 foot, params Vector3[] bells)
    {
        var gate = new Gate(foot, [.. bells.Select(place => new Bell(place))]);
        _gates.Add(gate);
        _bells.AddRange(gate.Bells);
    }
}
