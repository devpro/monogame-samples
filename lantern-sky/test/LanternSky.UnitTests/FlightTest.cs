using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace LanternSky.UnitTests;

public class FlightTest
{
    private const float Step = 1 / 60f;

    private readonly Land _land = new(Region.All[0]);

    [Fact]
    public void Step_TurnsRight_WhenThePilotAsksForIt()
    {
        var flight = Fly(new Flight(new Vector3(0, 300, 0), 0), new Controls(1, 0, false, false, false), 1);

        flight.Position.X.Should().BeGreaterThan(5);
        flight.Roll.Should().BeGreaterThan(0.5f);
    }

    [Fact]
    public void Step_ComesBackToALevelFlight_WhenThePilotLetsGo()
    {
        var flight = Fly(new Flight(new Vector3(0, 300, 0), 0), new Controls(1, 1, false, false, false), 1);
        flight.Pitch.Should().BeGreaterThan(0.4f);

        Fly(flight, default, 6);

        flight.Pitch.Should().BeApproximately(0, 0.02f);
        flight.Roll.Should().BeApproximately(0, 0.02f);
    }

    [Theory]
    [InlineData(1 / 30f)]
    [InlineData(1 / 60f)]
    [InlineData(1 / 144f)]
    public void Step_FliesTheSameWay_AtEachFrameRate(float elapsed)
    {
        var flight = new Flight(new Vector3(0, 400, 0), 0);
        for (var i = 0; i < (int)MathF.Round(2 / elapsed); i++)
        {
            flight.Step(new Controls(0.6f, 0.1f, true, false, false), _land, elapsed);
        }

        var wished = Fly(new Flight(new Vector3(0, 400, 0), 0), new Controls(0.6f, 0.1f, true, false, false), 2, 1 / 1000f);
        Vector3.Distance(flight.Position, wished.Position).Should().BeLessThan(8);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void Step_StaysOverTheGroundAndUnderTheCeiling_WhateverThePilotDoes(int region)
    {
        var land = new Land(Region.All[region]);
        var random = new Random(3);
        var flight = new Flight(new Vector3(0, 300, 420), 0);
        var controls = default(Controls);
        for (var i = 0; i < 60 * 120; i++)
        {
            if (i % 40 == 0)
            {
                controls = new Controls((random.NextSingle() * 2) - 1, (random.NextSingle() * 2) - 1.4f, random.Next(2) == 0, false, false);
            }

            flight.Step(controls, land, Step);
            var place = new Vector2(flight.Position.X, flight.Position.Z);
            (flight.Position.Y - land.GetFloor(place)).Should().BeGreaterThan(Flight.Clearance - 0.01f);
            flight.Position.Y.Should().BeLessThan(Flight.Ceiling + 60);
            place.Length().Should().BeLessThan(Land.Border + 500);
        }
    }

    [Fact]
    public void Step_StopsTheFastFlight_WhenTheBoostIsEmpty()
    {
        var flight = Fly(new Flight(new Vector3(0, 400, 0), 0), new Controls(0, 0, true, false, false), 5.2f);

        flight.IsBoosting.Should().BeFalse();
        flight.Refill(1);
        Fly(flight, new Controls(0, 0, true, false, false), 0.1f).IsBoosting.Should().BeTrue();
    }

    [Fact]
    public void StartRoll_TurnsOnce_ThenNeedsAPause()
    {
        var flight = new Flight(new Vector3(0, 400, 0), 0);

        flight.StartRoll(1).Should().BeTrue();
        flight.StartRoll(1).Should().BeFalse();
        Fly(flight, default, 0.7f).IsRolling.Should().BeFalse();
        flight.Position.X.Should().BeApproximately(26, 0.5f);
        flight.StartRoll(1).Should().BeFalse();
        Fly(flight, default, 0.8f).StartRoll(-1).Should().BeTrue();
    }

    private Flight Fly(Flight flight, Controls controls, float time, float elapsed = Step)
    {
        for (var i = 0; i < (int)MathF.Round(time / elapsed); i++)
        {
            flight.Step(controls, _land, elapsed);
        }

        return flight;
    }
}
