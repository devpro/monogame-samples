using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace TinyCivilization.UnitTests;

public class CivilizationWorldTest
{
    private static readonly Point s_right = new(1, 0);

    private readonly CivilizationWorld _world = new(Map.CreateFlat(Terrain.Plains), new Random(1));

    private Unit Settler => _world.Player.Units.First(unit => unit.Kind == UnitKind.Settler);

    private Unit Warrior => _world.Player.Units.First(unit => unit.Kind == UnitKind.Warrior);

    [Fact]
    public void Found_TurnsTheSettlerIntoACity()
    {
        var position = Settler.Position;

        _world.Found(Settler).Should().BeTrue();

        _world.Player.Cities.Should().ContainSingle().Which.Position.Should().Be(position);
        _world.Player.Units.Should().NotContain(unit => unit.Kind == UnitKind.Settler);
    }

    [Fact]
    public void Found_TooCloseToACity_IsRefused()
    {
        _world.Found(Settler);
        var second = new Unit(UnitKind.Settler, _world.Player, _world.Player.Cities[0].Position + s_right);
        _world.Player.Units.Add(second);

        _world.Found(second).Should().BeFalse();
    }

    [Fact]
    public void Move_StopsWhenTheUnitHasNoMoveLeft()
    {
        var settler = Settler;

        _world.Move(settler, settler.Position + s_right).Should().BeTrue();
        _world.Move(settler, settler.Position + s_right).Should().BeTrue();
        _world.Move(settler, settler.Position + s_right).Should().BeFalse();
    }

    [Fact]
    public void EndTurn_GrowsTheCityAndTrainsUnits()
    {
        _world.Found(Settler);
        var units = _world.Player.Units.Count;

        for (var i = 0; i < 12; i++)
        {
            _world.EndTurn();
        }

        _world.Player.Cities[0].Population.Should().BeGreaterThan(1);
        _world.Player.Units.Count.Should().BeGreaterThan(units);
        _world.Player.Technologies.Should().Contain(Technology.Agriculture);
    }

    [Fact]
    public void Settler_CostsOnePopulation()
    {
        _world.Found(Settler);
        var city = _world.Player.Cities[0];
        city.Project = UnitKind.Settler;
        city.Population = 3;
        city.Production = city.ProjectCost;

        _world.EndTurn();

        city.Population.Should().Be(2);
        Settler.Should().NotBeNull();
    }

    [Fact]
    public void Move_IntoAnEmptyEnemyCity_CapturesItAndWins()
    {
        _world.Rival.Units.Clear();
        var position = Warrior.Position + s_right + s_right;
        _world.Rival.Cities.Add(new City("Target", _world.Rival, position));

        _world.Move(Warrior, Warrior.Position + s_right);
        _world.Move(Warrior, position).Should().BeTrue();

        _world.Player.Cities.Should().ContainSingle();
        _world.Winner.Should().Be(_world.Player);
    }

    [Fact]
    public void Move_IntoAnEnemy_LeavesOneAlive()
    {
        var warrior = Warrior;
        var enemy = new Unit(UnitKind.Warrior, _world.Rival, warrior.Position + s_right);
        _world.Rival.Units.Add(enemy);

        _world.Move(warrior, enemy.Position).Should().BeTrue();

        (warrior.Health > 0).Should().NotBe(enemy.Health > 0);
        _world.Units.Should().NotContain(unit => unit.Health <= 0);
    }

    [Fact]
    public void Rival_SettlesThenBeatsAPlayerThatDoesNothing()
    {
        var results = new List<Nation?>();
        for (var seed = 0; seed < 10; seed++)
        {
            var random = new Random(seed);
            var world = new CivilizationWorld(Map.Generate(random), random);
            world.Found(world.Player.Units[0]);
            var cities = 0;
            for (var i = 0; i < CivilizationWorld.LastTurn; i++)
            {
                world.EndTurn();
                cities = Math.Max(cities, world.Rival.Cities.Count);
                world.Units.Select(unit => unit.Position).Should().OnlyHaveUniqueItems();
            }

            cities.Should().BeGreaterThan(1, $"the rival must expand with seed {seed}");
            results.Add(world.Winner);
        }

        results.Should().NotContainNulls();
        results.Count(winner => winner?.Name == "Crimson").Should().BeGreaterThan(5);
    }
}
