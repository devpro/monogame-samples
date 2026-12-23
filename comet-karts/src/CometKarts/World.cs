using Microsoft.Xna.Framework;

namespace CometKarts;

public enum Scenery
{
    Forest,
    Canyon,
    Snow
}

/// <summary>
/// One world to race in: its road, its grip and its colors. The corners hold the height of the road in Y.
/// </summary>
public sealed record World(string Name, string Description, Scenery Scenery, float Grip, WorldColors Colors, Vector3[] Corners)
{
    // are the lights of an evening, because a bright sky is hard on the eyes
    public static IReadOnlyList<World> All { get; } =
    [
        new("Fern Valley", "Gentle hills between the pines", Scenery.Forest, 1,
            new WorldColors(
                new Color(36, 52, 84), new Color(146, 132, 134), new Color(66, 104, 74), new Color(74, 72, 80),
                new Color(150, 92, 74), new Color(168, 162, 156), new Color(62, 80, 92)),
            [
                new(90, 0, 30), new(95, 3, -40), new(60, 9, -95), new(0, 10, -85), new(-20, 5, -40), new(-60, 2, -30), new(-90, 0, -80),
                new(-140, 3, -60), new(-135, 8, 10), new(-85, 4, 35), new(-90, 0, 90), new(-30, 0, 105), new(10, 3, 82), new(55, 1, 88)
            ]),
        new("Rust Canyon", "Long climbs, and jumps on the way down", Scenery.Canyon, 0.95f,
            new WorldColors(
                new Color(52, 40, 74), new Color(172, 116, 100), new Color(150, 88, 58), new Color(92, 74, 72),
                new Color(188, 140, 92), new Color(112, 66, 56), new Color(116, 66, 62)),
            [
                new(110, 0, 20), new(110, 1, -60), new(70, 8, -110), new(10, 15, -92), new(-8, 15, -38), new(-60, 10, -48), new(-85, 5, -100),
                new(-135, 0, -95), new(-150, 6, -25), new(-100, 11, 15), new(-130, 16, 70), new(-78, 13, 108), new(-24, 6, 90), new(28, 1, 112),
                new(85, 0, 95)
            ]),
        new("Frost Ridge", "A road of snow, where the karts slide", Scenery.Snow, 0.62f,
            new WorldColors(
                new Color(30, 40, 72), new Color(112, 124, 150), new Color(134, 144, 162), new Color(84, 90, 108),
                new Color(96, 124, 158), new Color(170, 176, 186), new Color(74, 88, 116)),
            [
                new(70, 0, 60), new(85, 5, 0), new(54, 10, -42), new(80, 15, -92), new(24, 17, -124), new(-32, 14, -88), new(-30, 10, -30),
                new(-70, 8, -8), new(-110, 12, -55), new(-160, 8, -30), new(-145, 2, 40), new(-85, 0, 58), new(-65, -2, 110), new(5, -2, 118)
            ])
    ];
}

public sealed record WorldColors(Color SkyTop, Color SkyLow, Color Ground, Color Road, Color CurbDark, Color CurbLight, Color Mountains);
