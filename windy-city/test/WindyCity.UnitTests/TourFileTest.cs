using AwesomeAssertions;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class TourFileTest : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    [Fact]
    public void Visit_GoesOnAnotherDay()
    {
        var file = new TourFile(Path.Combine(_folder, "windy-city.json"));
        file.Load().Should().BeEmpty();
        var tour = new Tour(Tour.Chicago);
        tour.Visit(Tour.Chicago[0].Place);

        file.Save(tour.Found).Should().BeTrue();
        var next = new Tour(Tour.Chicago, file.Load().Append("a place that is gone"));

        next.Count.Should().Be(1);
        next.Visit(Tour.Chicago[0].Place).Should().NotBe(Tour.Chicago[0]);
    }

    [Fact]
    public void Load_GivesNothing_FromADamagedFile()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "windy-city.json");
        File.WriteAllText(path, "{ no");
        new TourFile(path).Load().Should().BeEmpty();
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }
}
