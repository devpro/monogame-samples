using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class GarageTest
{
    private static readonly string s_folder = Path.Combine(AppContext.BaseDirectory, "Assets/Car");

    public static TheoryData<string, float> Cars =>
        [.. CarSpec.All.Select(spec => (spec.File, spec.HalfLength)).Concat(VehicleKind.All.Where(kind => kind.File is not null).Select(kind => (kind.File!, kind.HalfLength)))];

    [Theory]
    [MemberData(nameof(Cars))]
    public void Model_HasFourWheelsAndTheLengthOfItsCar(string file, float halfLength)
    {
        var model = Garage.Load(s_folder, file);
        var wheels = model.Parts.Where(part => part.Name.Contains("_Wheel", StringComparison.Ordinal)).Select(part => PropBuilder.FindWheel(part, model)).OfType<string>();
        wheels.Should().BeEquivalentTo("FL", "FR", "RL", "RR");

        var boxes = model.Parts.Select(part => PropBuilder.GetBox(part, model)).ToArray();
        ((boxes.Max(box => box.Max.X) - boxes.Min(box => box.Min.X)) / 2).Should().BeApproximately(halfLength, 0.2f, "a wall must stop the car where it is drawn");
        boxes.Min(box => box.Min.Y).Should().BeInRange(-0.03f, 0.08f, "the car stands on the road");
    }

    [Fact]
    public void ShortCar_GoesNearerToAWall()
    {
        var obstacles = new Obstacles();
        obstacles.AddWall(new(-20, -10), new(20, -10));
        GetStop("lasley_67").Should().BeApproximately(-8.4f, 0.15f);
        GetStop("phoenix_455_71").Should().BeApproximately(-7.65f, 0.15f);

        float GetStop(string file)
        {
            var car = new Car(CarSpec.All.Single(spec => spec.File == file), Vector2.Zero, 0);
            var last = 0f;
            for (var i = 0; i < 240; i++)
            {
                Contact.Move(car, new Pedals(0.3f, 0, 0), obstacles, 1 / 60f);
                last = MathF.Min(last, car.Position.Y);
            }

            return last;
        }
    }
}
