using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public class RumbleTest
{
    [Fact]
    public void Hit_IsFeltLongEnough_AndEnds()
    {
        var rumble = new Rumble();
        var car = new Car(CarSpec.All[0], Vector2.Zero, 0) { LastHit = 5 };
        rumble.Update(car, 1 / 60f).Heavy.Should().BeGreaterThan(0.3f);
        car.LastHit = 0;
        var strengths = Enumerable.Range(0, 120).Select(_ => rumble.Update(car, 1 / 60f).Heavy).ToArray();
        strengths[8].Should().BeGreaterThanOrEqualTo(0.2f, "a motor needs time to turn");
        strengths[^1].Should().Be(0);
    }

    [Fact]
    public void Slide_AndBraking_AreFelt_ButNotACalmDrive()
    {
        var rumble = new Rumble();
        var car = new Car(CarSpec.All[0], Vector2.Zero, 0) { Handling = Handling.Sport };
        Drive(new Pedals(0.5f, 0, 0), 3).Should().Be((0, 0));
        Drive(new Pedals(0, 1, 0), 0.4f).Heavy.Should().BeGreaterThanOrEqualTo(0.2f);
        Drive(new Pedals(0.6f, 0, 0), 2);
        Drive(new Pedals(0, 0, 1, true), 0.4f).Heavy.Should().BeGreaterThan(0.3f);

        (float Heavy, float Light) Drive(Pedals pedals, float time)
        {
            var felt = (0f, 0f);
            for (var i = 0; i < time * 60; i++)
            {
                car.Update(pedals, 1 / 60f);
                felt = rumble.Update(car, 1 / 60f);
            }

            return felt;
        }
    }
}
