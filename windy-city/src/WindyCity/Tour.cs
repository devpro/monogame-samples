using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// A famous place of the city, with something to know about it.
/// </summary>
/// <param name="Radius">The distance from which a visitor has seen it, in meters.</param>
public sealed record Sight(string Name, string Fact, Vector2 Place, float Radius);

/// <summary>
/// Keeps the famous places that the player has seen in the free drive.
/// </summary>
public sealed class Tour(IReadOnlyList<Sight> sights)
{
    public static readonly Sight[] Chicago =
    [
        new("The Bean", "Its real name is Cloud Gate. Anish Kapoor made it from 168 plates of steel.", new(306, -411), 60),
        new("Art Institute", "Two lions of bronze have stood at its door since 1894.", new(330, -89), 85),
        new("Buckingham Fountain", "It has worked since 1927, and was a gift to the city.", new(665, 356), 75),
        new("Willis Tower", "442 meters high. It was the tallest building in the world for about 25 years.", new(-761, 39), 80),
        new("Board of Trade", "A statue of Ceres, the goddess of grain, stands on its roof.", new(-375, 185), 85),
        new("Washington Library", "Huge owls sit on the corners of its roof.", new(-99, 302), 70),
        new("Chicago Theatre", "It opened in 1921. Its tall red sign is a symbol of the city.", new(-32, -708), 60),
        new("Wrigley Building", "Its white tiles shine at night. It was built in the 1920s for a maker of chewing gum.", new(181, -1169), 75),
        new("Tribune Tower", "Stones from famous places of the whole world are set in its walls.", new(282, -1279), 95),
        new("Marina City", "The two corn cobs. Cars park on their 19 lowest floors.", new(-150, -1010), 85),
        new("Merchandise Mart", "It was the largest building in the world when it opened in 1930.", new(-684, -1059), 110),
        new("Union Station", "Its great stairs are in the film The Untouchables.", new(-1050, 36), 100),
        new("Navy Pier", "It opened in 1916, and goes a kilometer into the lake. Its wheel is 60 meters high.", new(1618, -1396), 85)
    ];

    private readonly HashSet<Sight> _found = [];

    public IReadOnlyList<Sight> Sights => sights;

    public int Count => _found.Count;

    public bool IsFound(Sight sight)
    {
        return _found.Contains(sight);
    }

    /// <summary>
    /// Marks the places near the car.
    /// </summary>
    /// <returns>A place seen for the first time, or null.</returns>
    public Sight? Visit(Vector2 position)
    {
        return sights.FirstOrDefault(sight => Vector2.Distance(sight.Place, position) < sight.Radius && _found.Add(sight));
    }

    /// <summary>
    /// Finds the nearest place that is still to see, or null after the last one.
    /// </summary>
    public Sight? FindNext(Vector2 position)
    {
        return sights.Where(sight => !IsFound(sight)).MinBy(sight => Vector2.DistanceSquared(sight.Place, position));
    }
}
