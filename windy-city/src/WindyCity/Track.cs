using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// One of the races: a lap on the real streets, with its name in the menu.
/// </summary>
/// <param name="Hint">What a player must know before the choice.</param>
/// <param name="Bends">The lap, which starts at the first bend.</param>
public sealed record Track(string Name, string Hint, IReadOnlyList<Bend> Bends)
{
    /// <summary>
    /// Gets the races, from the best known one to the shortest one.
    /// </summary>
    public static IReadOnlyList<Track> All { get; } =
    [
        // goes north on Michigan Avenue, along the river, past the Willis Tower, under the elevated train, and back through Grant Park
        new("The Loop", "A bit of everything",
        [
            new(new(219, -300), 9, "Michigan Avenue"),
            new(new(219, -474), 9, "Michigan Avenue"),
            new(new(210, -611), 9, "Michigan Avenue"),
            new(new(205, -754), 9, "Michigan Avenue"),
            new(new(203, -900), 9, "Michigan Avenue"),
            new(new(203, -1028), 8.5f, "Wacker Drive"),
            new(new(168, -1032), 8.5f, "Wacker Drive"),
            new(new(143, -1028), 8.5f, "Wacker Drive"),
            new(new(118, -1010), 8.5f, "Wacker Drive"),
            new(new(94, -980), 8.5f, "Wacker Drive"),
            new(new(66, -938), 8.5f, "Wacker Drive"),
            new(new(41, -906), 8.5f, "Wacker Drive"),
            new(new(8, -884), 8.5f, "Wacker Drive"),
            new(new(-30, -877), 8.5f, "Wacker Drive"),
            new(new(-200, -878), 8.5f, "Wacker Drive"),
            new(new(-580, -878), 8.5f, "Wacker Drive"),
            new(new(-678, -878), 8.5f, "Wacker Drive"),
            new(new(-712, -865), 8.5f, "Wacker Drive"),
            new(new(-757, -827), 8.5f, "Wacker Drive"),
            new(new(-797, -790), 8.5f, "Wacker Drive"),
            new(new(-815, -758), 8.5f, "Wacker Drive"),
            new(new(-822, -700), 8.5f, "Wacker Drive"),
            new(new(-826, -612), 8.5f, "Wacker Drive"),
            new(new(-822, -345), 8.5f, "Wacker Drive"),
            new(new(-816, -40), 8.5f, "Wacker Drive"),
            new(new(-813, 110), 8.5f, "Wacker Drive"),
            new(new(-807, 243), 6.2f, "Van Buren Street"),
            new(new(-690, 241.5f), 5.8f, "Van Buren Street"),
            new(new(-527, 238.5f), 5.8f, "Van Buren Street"),
            new(new(-310, 235.5f), 5.8f, "Van Buren Street"),
            new(new(-88, 232), 5.8f, "Van Buren Street"),
            new(new(46, 226.5f), 5.8f, "Van Buren Street"),
            new(new(100, 223), 7, "Van Buren Street"),
            new(new(227, 219), 8.5f, "Michigan Avenue"),
            new(new(227, 364), 8, "Congress Plaza"),
            new(new(320, 361), 8, "Congress Plaza"),
            new(new(528, 358), 9, "Columbus Drive"),
            new(new(526, 200), 9, "Columbus Drive"),
            new(new(521, 61), 9, "Columbus Drive"),
            new(new(515, -178), 9, "Columbus Drive"),
            new(new(514, -209), 8.5f, "Monroe Street"),
            new(new(380, -207), 8.5f, "Monroe Street"),
            new(new(219, -205), 9, "Michigan Avenue")
        ]),
        // goes south over the DuSable Bridge, along the river, and back over the bridge of LaSalle Street
        new("Magnificent Mile", "Two bridges over the river",
        [
            new(new(237, -1290), 9, "Michigan Avenue"),
            new(new(237.5f, -1250), 9, "Michigan Avenue"),
            new(new(236, -1200), 9, "Michigan Avenue"),
            new(new(226, -1150), 9, "Michigan Avenue"),
            new(new(217.6f, -1100), 9, "Michigan Avenue"),
            new(new(208.8f, -1050), 9, "Michigan Avenue"),
            new(new(203, -1030), 8.5f, "Wacker Drive"),
            new(new(168, -1032), 8.5f, "Wacker Drive"),
            new(new(143, -1028), 8.5f, "Wacker Drive"),
            new(new(118, -1010), 8.5f, "Wacker Drive"),
            new(new(94, -980), 8.5f, "Wacker Drive"),
            new(new(66, -938), 8.5f, "Wacker Drive"),
            new(new(41, -906), 8.5f, "Wacker Drive"),
            new(new(8, -884), 8.5f, "Wacker Drive"),
            new(new(-30, -877), 8.5f, "Wacker Drive"),
            new(new(-200, -877.5f), 8.5f, "Wacker Drive"),
            new(new(-455, -877.5f), 8, "LaSalle Drive"),
            new(new(-457, -1000), 8, "LaSalle Drive"),
            new(new(-460, -1180), 8.5f, "LaSalle Drive"),
            new(new(-463.8f, -1360), 8.5f, "LaSalle Drive"),
            new(new(-465.5f, -1494), 6, "Ohio Street", 20),
            new(new(-310, -1496.6f), 6, "Ohio Street"),
            new(new(-130, -1499.5f), 6, "Ohio Street"),
            new(new(50, -1503.2f), 6, "Ohio Street"),
            new(new(130, -1505.2f), 6, "Ohio Street"),
            new(new(231.7f, -1507), 9, "Michigan Avenue", 20),
            new(new(232.6f, -1420), 9, "Michigan Avenue"),
            new(new(234, -1350), 9, "Michigan Avenue")
        ]),
        // goes south beside the lake, and back on the long straight of Michigan Avenue
        new("Lakefront", "Wide and very fast",
        [
            new(new(803, 60), 12, "Lake Shore Drive"),
            new(new(804.4f, 100), 12, "Lake Shore Drive"),
            new(new(807.4f, 340), 12, "Lake Shore Drive"),
            new(new(811.6f, 580), 12, "Lake Shore Drive"),
            new(new(815, 740), 12, "Lake Shore Drive"),
            new(new(819, 960), 12, "Lake Shore Drive"),
            new(new(811, 1060), 12, "Lake Shore Drive"),
            new(new(773.4f, 1140), 12, "Lake Shore Drive"),
            new(new(716.6f, 1220), 12, "Lake Shore Drive"),
            new(new(674, 1276), 10, "Roosevelt Road"),
            new(new(550, 1276.6f), 10, "Roosevelt Road"),
            new(new(400, 1280), 10, "Roosevelt Road"),
            new(new(300, 1282.6f), 9.5f, "Roosevelt Road"),
            new(new(237, 1284), 9, "Michigan Avenue"),
            new(new(239, 1150), 9, "Michigan Avenue"),
            new(new(236.9f, 1000), 9, "Michigan Avenue"),
            new(new(234, 850), 9, "Michigan Avenue"),
            new(new(232.7f, 740), 9, "Michigan Avenue"),
            new(new(229.7f, 560), 9, "Michigan Avenue"),
            new(new(226.4f, 400), 9, "Michigan Avenue"),
            new(new(225.5f, 250), 9, "Michigan Avenue"),
            new(new(223.8f, 100), 9, "Michigan Avenue"),
            new(new(219.3f, -50), 9, "Michigan Avenue"),
            new(new(218.5f, -204.5f), 8.5f, "Monroe Street"),
            new(new(410, -208.2f), 8.5f, "Monroe Street"),
            new(new(610, -211.2f), 9, "Monroe Street"),
            new(new(797, -213), 12, "Lake Shore Drive"),
            new(new(800.3f, -100), 12, "Lake Shore Drive")
        ]),
        // turns six times between the towers, with the Board of Trade at the end of LaSalle Street
        new("Skyscraper Sprint", "Short, with tight corners",
        [
            new(new(-62.2f, -150), 7, "State Street"),
            new(new(-64.9f, -310), 7, "State Street"),
            new(new(-70.8f, -430), 7, "State Street"),
            new(new(-75, -609), 6.5f, "Randolph Street", 16),
            new(new(-210, -610.4f), 6.5f, "Randolph Street"),
            new(new(-327.5f, -609.7f), 6.5f, "Clark Street", 16),
            new(new(-326, -472.3f), 6.5f, "Washington Street", 16),
            new(new(-449, -472.5f), 7, "LaSalle Street", 16),
            new(new(-444, -300), 7, "LaSalle Street"),
            new(new(-440.3f, -110), 7, "LaSalle Street"),
            new(new(-436, 94.5f), 6.2f, "Jackson Boulevard", 16),
            new(new(-310, 93.4f), 6.2f, "Jackson Boulevard"),
            new(new(-160, 90.7f), 6.2f, "Jackson Boulevard"),
            new(new(-57.6f, 89), 7, "State Street", 16),
            new(new(-59.3f, -10), 7, "State Street")
        ])
    ];

    public Vector2 Start => Bends[0].Place;

    /// <summary>
    /// Gets the way of the cars over the line.
    /// </summary>
    public Vector2 Forward => Vector2.Normalize(Bends[1].Place - Bends[0].Place);
}
