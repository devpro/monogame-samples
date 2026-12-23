using Microsoft.Xna.Framework;

namespace TinyCivilization;

/// <summary>
/// Holds the rules: the player acts, then <see cref="EndTurn"/> plays the rival and grows every city.
/// </summary>
public sealed class CivilizationWorld
{
    public const int LastTurn = 100;
    public const int MinCityDistance = 3;

    private const int MaxMessages = 5;

    private readonly Random _random;
    private readonly List<string> _messages = [];

    public CivilizationWorld(Map map, Random random)
    {
        _random = random;
        Map = map;
        Player = new Nation("Azure", new Color(60, 130, 240), ["Lyon", "Nantes", "Lille", "Nice", "Brest", "Dijon"]);
        Rival = new Nation("Crimson", new Color(220, 60, 60), ["Oslo", "Bergen", "Narvik", "Tromso", "Molde", "Bodo"]);
        foreach (var (nation, start) in new[] { (Player, map.Starts[0]), (Rival, map.Starts[1]) })
        {
            nation.Units.Add(new Unit(UnitKind.Settler, nation, start));
            if (FindFreeTile(start) is { } position)
            {
                nation.Units.Add(new Unit(UnitKind.Warrior, nation, position));
            }
        }

        Log("Found a first city with F");
    }

    public Map Map { get; }

    public Nation Player { get; }

    public Nation Rival { get; }

    public IEnumerable<Unit> Units => Player.Units.Concat(Rival.Units);

    public IEnumerable<City> Cities => Player.Cities.Concat(Rival.Cities);

    public IReadOnlyList<string> Messages => _messages;

    public int Turn { get; private set; } = 1;

    public Nation? Winner { get; private set; }

    public Unit? FindUnit(Point position)
    {
        return Units.FirstOrDefault(unit => unit.Position == position);
    }

    public City? FindCity(Point position)
    {
        return Cities.FirstOrDefault(city => city.Position == position);
    }

    public bool CanFound(Point position)
    {
        return Map.IsPassable(position) && Cities.All(city => Map.GetDistance(city.Position, position) >= MinCityDistance);
    }

    public bool Found(Unit settler)
    {
        if (Winner is not null || settler.Kind != UnitKind.Settler || settler.Moves == 0 || !CanFound(settler.Position))
        {
            return false;
        }

        var nation = settler.Owner;
        var city = new City(nation.TakeCityName(), nation, settler.Position);
        nation.Units.Remove(settler);
        nation.Cities.Add(city);
        Log($"{nation.Name} founds {city.Name}");
        return true;
    }

    /// <summary>
    /// Moves a unit to a tile next to it. A warrior attacks the enemy that stands there, and takes an empty city.
    /// </summary>
    public bool Move(Unit unit, Point target)
    {
        if (Winner is not null || unit.Moves == 0 || !Map.IsPassable(target) || Map.GetDistance(unit.Position, target) != 1)
        {
            return false;
        }

        var other = FindUnit(target);
        var city = FindCity(target);
        var isHostile = (other is not null && other.Owner != unit.Owner) || (city is not null && city.Owner != unit.Owner);
        if (other?.Owner == unit.Owner || (isHostile && unit.Kind != UnitKind.Warrior))
        {
            return false;
        }

        unit.Moves = isHostile ? 0 : unit.Moves - 1;
        if (other is not null && !Fight(unit, other))
        {
            return true;
        }

        unit.Position = target;
        if (city is not null && city.Owner != unit.Owner)
        {
            Capture(city, unit.Owner);
        }

        CheckVictory();
        return true;
    }

    public Yield GetYield(City city)
    {
        var technologies = city.Owner.Technologies;
        var tiles = Map.GetAround(city.Position).Select(Map.GetYield)
            .OrderByDescending(tile => (tile.Food * 1.1f) + tile.Production).Take(city.Population).ToList();
        return new Yield(
            2 + tiles.Sum(tile => tile.Food) + (technologies.Contains(Technology.Agriculture) ? 2 : 0),
            1 + tiles.Sum(tile => tile.Production) + (technologies.Contains(Technology.Mining) ? 2 : 0));
    }

    public float GetStrength(Unit unit, bool isDefending)
    {
        if (unit.Kind == UnitKind.Settler)
        {
            return 0.5f;
        }

        var technologies = unit.Owner.Technologies;
        var strength = technologies.Contains(Technology.Bronze) ? 6f : 4f;
        if (isDefending)
        {
            var isInCity = FindCity(unit.Position) is not null;
            strength *= Map[unit.Position] is Terrain.Forest or Terrain.Hills ? 1.25f : 1;
            strength *= !isInCity ? 1 : technologies.Contains(Technology.Masonry) ? 2 : 1.5f;
        }

        return strength;
    }

    public void EndTurn()
    {
        if (Winner is not null)
        {
            return;
        }

        RivalPlayer.Play(this, Rival);
        foreach (var nation in new[] { Player, Rival })
        {
            foreach (var city in nation.Cities)
            {
                Grow(city);
            }

            Learn(nation);
            foreach (var unit in nation.Units)
            {
                // heals the units that did not move
                unit.Health = Math.Min(Unit.MaxHealth, unit.Health + (unit.Moves == Unit.MaxMoves ? 2 : 0));
                unit.Moves = Unit.MaxMoves;
            }
        }

        CheckVictory();
        if (Turn == LastTurn)
        {
            Winner ??= Player.Score >= Rival.Score ? Player : Rival;
        }
        else
        {
            Turn++;
        }
    }

    private void Grow(City city)
    {
        var yield = GetYield(city);
        city.Food = Math.Max(0, city.Food + yield.Food - (city.Population * 2));
        if (city.Food >= city.GrowthCost)
        {
            city.Food = 0;
            city.Population++;
        }

        // keeps the cost of the project at most, so that a blocked city does not store many units
        city.Production = Math.Min(city.ProjectCost, city.Production + yield.Production);
        if (city.Production < city.ProjectCost || (city.Project == UnitKind.Settler && city.Population < 2)
            || FindFreeTile(city.Position) is not { } position)
        {
            return;
        }

        city.Production = 0;
        city.Population -= city.Project == UnitKind.Settler ? 1 : 0;
        city.Owner.Units.Add(new Unit(city.Project, city.Owner, position));
        if (city.Owner == Player)
        {
            Log($"{city.Name} trains a {city.Project}");
        }
    }

    private void Learn(Nation nation)
    {
        nation.Science += nation.Cities.Sum(city => city.Population);
        if (nation.Research is not { } technology || nation.Science < nation.ScienceCost)
        {
            return;
        }

        nation.Science -= nation.ScienceCost;
        nation.Technologies.Add(technology);
        Log($"{nation.Name} discovers {technology}");
    }

    private bool Fight(Unit attacker, Unit defender)
    {
        var attack = GetStrength(attacker, false);
        var defense = GetStrength(defender, true);
        while (attacker.Health > 0 && defender.Health > 0)
        {
            var loser = _random.NextSingle() * (attack + defense) < attack ? defender : attacker;
            loser.Health -= 2;
        }

        var (winner, dead) = attacker.Health > 0 ? (attacker, defender) : (defender, attacker);
        dead.Owner.Units.Remove(dead);
        Log($"A {winner.Owner.Name} {winner.Kind} defeats a {dead.Kind}");
        CheckVictory();
        return winner == attacker;
    }

    private void Capture(City city, Nation nation)
    {
        city.Owner.Cities.Remove(city);
        city.Owner = nation;
        city.Population = Math.Max(1, city.Population - 1);
        city.Production = 0;
        city.Project = UnitKind.Warrior;
        nation.Cities.Add(city);
        Log($"{nation.Name} captures {city.Name}");
    }

    private void CheckVictory()
    {
        Winner ??= Rival.IsDefeated ? Player : Player.IsDefeated ? Rival : null;
    }

    private Point? FindFreeTile(Point center)
    {
        // skips the cities around, because a unit must not appear in the city of an enemy
        foreach (var position in Map.GetAround(center).Where(around => FindCity(around) is null).Prepend(center))
        {
            if (Map.IsPassable(position) && FindUnit(position) is null)
            {
                return position;
            }
        }

        return null;
    }

    private void Log(string message)
    {
        _messages.Add(message);
        if (_messages.Count > MaxMessages)
        {
            _messages.RemoveAt(0);
        }
    }
}
