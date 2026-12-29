using System.Text;
using AwesomeAssertions;
using Xunit;

namespace LanternSky.UnitTests;

public class MusicTest
{
    [Fact]
    public void GetTrack_NamesAnOggFile_ThatIsThere()
    {
        var names = Enum.GetValues<RegionKind>().SelectMany(_ => Enum.GetValues<Mood>(), SkySounds.GetTrack).Distinct().ToList();

        names.Should().BeEquivalentTo("distant-sun.ogg", "undertow.ogg", "aurora.ogg", "snowfall.ogg", "race-the-sun.ogg", "ignis.ogg");
        foreach (var name in names)
        {
            using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Assets", "Music", name));
            var start = new byte[4];
            file.ReadExactly(start);
            Encoding.ASCII.GetString(start).Should().Be("OggS");
        }
    }
}
