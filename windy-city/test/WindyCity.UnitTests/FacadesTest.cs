using AwesomeAssertions;
using Xunit;

namespace WindyCity.UnitTests;

public class FacadesTest
{
    [Fact]
    public void EveryFamousName_IsOnTheMap()
    {
        // a name with a mistake would silently leave a famous building without its look
        var map = CityMap.Load(Path.Combine(AppContext.BaseDirectory, "Assets/City/chicago.json"));
        Facades.FamousNames.Should().OnlyContain(name => map.Buildings.Any(building => building.Name != null && building.Name.Contains(name)));
    }
}
