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
        new("Navy Pier", "It opened in 1916, and goes a kilometer into the lake. Its wheel is 60 meters high.", new(1618, -1396), 85),
        new("The Flamingo", "Alexander Calder made it in 1974. It is 16 meters high, and weighs 45 tons.", new(-222, 8), 55),
        new("The Picasso", "A gift of Pablo Picasso to the city in 1967. He never said what it shows.", new(-265, -515), 65),
        new("Route 66", "The old road to Los Angeles begins here, on Adams Street. It was 3900 kilometers long.", new(203, -36), 40),
        new("Crown Fountain", "Its two towers of glass show the faces of a thousand people of Chicago.", new(269, -276), 60),
        new("Pritzker Pavilion", "Frank Gehry made its ribbons of steel. Many concerts are free in summer.", new(423, -450), 125),
        new("Cultural Center", "Once the library of the city. Its dome of Tiffany glass is one of the largest in the world.", new(166, -543), 60),
        new("Marshall Field's Clock", "People of Chicago have met under this clock since 1897. The store is a Macy's today.", new(-61, -482), 45),
        new("The Rookery", "Built in 1888. Frank Lloyd Wright gave it a bright new hall in 1905.", new(-400, -9), 60),
        new("Monadnock Building", "16 floors on walls of brick alone. At the foot, they are nearly two meters thick.", new(-211, 162), 65),
        new("City Hall", "A garden with beehives has grown on its roof since 2001.", new(-410, -539), 80),
        new("Carbide & Carbon", "Its top is covered with real gold. People say that it looks like a bottle of champagne.", new(164, -847), 65),
        new("Aqua", "Its balconies make waves like the lake. Jeanne Gang designed it, and it opened in 2009.", new(588, -815), 105),
        new("St. Regis", "363 meters high. One floor near the top is empty, so that the wind goes through.", new(780, -915), 105),
        new("DuSable Bridge", "It opened in 1920. It is named after Jean Baptiste Point du Sable, the founder of the city.", new(208, -1080), 40),
        new("Lake Point Tower", "Finished in 1968. It is the only skyscraper between the drive and the lake.", new(1217, -1397), 110),
        new("Tower 18", "The lines of the L meet here. It was once the busiest railway crossing in the world.", new(-575, -749), 45),
        new("Opera House", "It opened in 1929, only days after the crash of the stock market.", new(-870, -396), 75),
        new("Old Post Office", "The highway goes right through it. It was once the largest post office in the world.", new(-930, 378), 90),
        new("Auditorium", "It opened in 1889, when it was the tallest building of the city.", new(149, 327), 85),
        new("Field Museum", "The home of Sue, one of the best skeletons of a Tyrannosaurus.", new(837, 1400), 170)
    ];

    private readonly HashSet<Sight> _found = [];

    /// <param name="found">The names of the places that an earlier visit found.</param>
    public Tour(IReadOnlyList<Sight> sights, IEnumerable<string> found)
        : this(sights)
    {
        var names = found.ToHashSet();
        _found.UnionWith(sights.Where(sight => names.Contains(sight.Name)));
    }

    public IEnumerable<string> Found => _found.Select(sight => sight.Name);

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
