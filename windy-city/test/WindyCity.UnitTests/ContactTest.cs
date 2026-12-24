using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public class ContactTest
{
    [Theory]
    [InlineData(0.3f)]
    [InlineData(0.8f)]
    [InlineData(1.5f)]
    public void Corner_DoesNotSinkIntoAWall(float angle)
    {
        var circuit = new Circuit(Track.All[0].Bends, CarSpec.All[0]);
        var deepest = 0f;
        foreach (var (start, side) in Enumerable.Range(0, circuit.Count / 40).SelectMany(i => new[] { (i * 40, -1), (i * 40, 1) }))
        {
            var car = new Car(CarSpec.All[0], circuit.GetCenter(start), Car.GetHeading(circuit.GetForward(start)) - (side * angle)) { Handling = Handling.Sport };
            car.Velocity = car.Forward * 35;
            var progress = (float)start;
            for (var i = 0; i < 90; i++)
            {
                Contact.Move(car, new Pedals(1, 0, side * 0.5f), circuit, progress, 1 / 60f);
                progress = circuit.FindProgress(car.Position, progress);
                foreach (var corner in new Vector2[] { new(2.2f, 0.9f), new(2.2f, -0.9f), new(-2.2f, 0.9f), new(-2.2f, -0.9f) })
                {
                    var place = car.Position + (car.Forward * corner.X) + (car.Right * corner.Y);
                    var at = circuit.FindProgress(place, progress);
                    deepest = MathF.Max(deepest, MathF.Abs(circuit.GetSide(place, at)) - circuit.GetHalfWidth((int)MathF.Round(at)));
                }
            }
        }

        deepest.Should().BeLessThan(0.25f);
    }
}
