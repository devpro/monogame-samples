using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class CrowdTest
{
    private const float Step = 1 / 60f;

    private static readonly CityMap s_map = CityMap.Load(Path.Combine(AppContext.BaseDirectory, "Assets/City/chicago.json"));
    private static readonly Circuit s_circuit = new(Track.All[0].Bends, CarSpec.All[0]);
    private static readonly CityBuilder s_city = new(s_map, s_circuit, new Random(7));
    private static readonly Pavements s_pavements = new(s_map, s_city, null);

    [Fact]
    public void Walks_StayOnThePavement()
    {
        s_pavements.Walks.Sum(walk => walk.Length * Pavements.Spacing).Should().BeGreaterThan(30_000);
        s_pavements.Walks.SelectMany(walk => walk).Where(s_city.Pavement.IsRoad).Should().BeEmpty();
    }

    [Fact]
    public void Crowd_StandsBehindTheWallsInARace()
    {
        var crowd = new Crowd(new Pavements(s_map, s_city, s_circuit), new Random(2));
        crowd.Start(s_circuit.GetCenter(0));
        for (var i = 0; i < 600; i++)
        {
            crowd.Update(s_circuit.GetCenter(i / 2), null, Step);
        }

        crowd.People.Count.Should().BeGreaterThan(40);
        crowd.People.Should().OnlyContain(person => s_circuit.GetExcess(person.Position) > 0.4f);
        crowd.People.Should().Contain(person => person.Motion == Motion.Clap);
    }

    [Fact]
    public void People_WalkAtACalmPace()
    {
        var crowd = new Crowd(s_pavements, new Random(2));
        crowd.Start(Vector2.Zero);
        var before = crowd.People.ToDictionary(person => person, person => person.Position);
        for (var i = 0; i < 60; i++)
        {
            crowd.Update(Vector2.Zero, null, Step);
        }

        before.Should().OnlyContain(pair => Vector2.Distance(pair.Key.Position, pair.Value) < 1.8f);
        before.Count(pair => Vector2.Distance(pair.Key.Position, pair.Value) > 0.9f).Should().BeGreaterThan(before.Count / 2);
    }

    /// <summary>
    /// Drives a car along the pavement, right through the people.
    /// </summary>
    [Theory]
    [InlineData(8)]
    [InlineData(25)]
    [InlineData(60)]
    public void People_AlwaysMakeRoomForACar(float speed)
    {
        var walk = s_pavements.Walks.MaxBy(walk => walk.Length)!;
        var crowd = new Crowd(s_pavements, new Random(2)) { Count = 150 };
        crowd.Start(walk[0]);
        var car = new Car(CarSpec.All[0], walk[0], 0);
        var ran = 0;
        for (var along = 0f; along < walk.Length - 1; along += speed * Step / Pavements.Spacing)
        {
            var way = walk[(int)along + 1] - walk[(int)along];
            car.Place(walk[(int)along] + (way * (along - (int)along)), Car.GetHeading(way));
            car.Velocity = car.Forward * speed;
            crowd.Update(car.Position, car, Step, s_city.Obstacles);
            ran += crowd.People.Count(person => person.Motion == Motion.Run);
            crowd.People.Min(person => Vector2.Distance(person.Position, car.Position)).Should().BeGreaterThan(Crowd.Clearance - 0.01f);
        }

        ran.Should().BeGreaterThan(0);
    }
}
