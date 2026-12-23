using Microsoft.Xna.Framework;

namespace TinyCivilization;

public enum UnitKind
{
    Settler,
    Warrior
}

public enum Technology
{
    Agriculture,
    Mining,
    Bronze,
    Masonry
}

public sealed class Unit(UnitKind kind, Nation owner, Point position)
{
    public const int MaxMoves = 2;
    public const int MaxHealth = 10;

    public UnitKind Kind { get; } = kind;

    public Nation Owner { get; } = owner;

    public Point Position { get; set; } = position;

    public int Moves { get; set; } = MaxMoves;

    public int Health { get; set; } = MaxHealth;
}

public sealed class City(string name, Nation owner, Point position)
{
    public string Name { get; } = name;

    public Nation Owner { get; set; } = owner;

    public Point Position { get; } = position;

    public int Population { get; set; } = 1;

    public int Food { get; set; }

    public int Production { get; set; }

    public UnitKind Project { get; set; } = UnitKind.Warrior;

    public int GrowthCost => 6 + (Population * 4);

    public int ProjectCost => GetCost(Project);

    public static int GetCost(UnitKind kind)
    {
        return kind == UnitKind.Settler ? 14 : 9;
    }
}

public sealed class Nation(string name, Color color, string[] cityNames)
{
    private int _foundedCities;

    public string Name { get; } = name;

    public Color Color { get; } = color;

    public List<Unit> Units { get; } = [];

    public List<City> Cities { get; } = [];

    public HashSet<Technology> Technologies { get; } = [];

    public int Science { get; set; }

    public int ScienceCost => 12 + (Technologies.Count * 14);

    public Technology? Research
    {
        get
        {
            foreach (var technology in Enum.GetValues<Technology>())
            {
                if (!Technologies.Contains(technology))
                {
                    return technology;
                }
            }

            return null;
        }
    }

    public bool IsDefeated => Cities.Count == 0 && Units.All(unit => unit.Kind != UnitKind.Settler);

    public int Score => (Cities.Sum(city => city.Population) * 3) + (Cities.Count * 5) + (Technologies.Count * 4);

    public string TakeCityName()
    {
        var name = cityNames[_foundedCities % cityNames.Length];
        _foundedCities++;
        return _foundedCities > cityNames.Length ? $"New {name}" : name;
    }
}
