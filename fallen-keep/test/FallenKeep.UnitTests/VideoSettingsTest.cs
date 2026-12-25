using AwesomeAssertions;
using Xunit;

namespace FallenKeep.UnitTests;

public sealed class VideoSettingsTest : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"fallen-keep-{Guid.NewGuid():N}.json");

    public void Dispose()
    {
        File.Delete(_path);
    }

    [Fact]
    public void FirstStartIsTheMostBeautiful()
    {
        new VideoSettings().Level.Should().Be("Beautiful");
    }

    [Fact]
    public void LevelsFollowEachOther_AndKeepTheFrameRate()
    {
        var video = VideoSettings.Beautiful with { ShowsRate = true };

        var light = video.TurnLevel(1);

        light.Should().Be(VideoSettings.Light with { ShowsRate = true });
        light.TurnLevel(1).Level.Should().Be("Balanced");
        light.TurnLevel(-1).Should().Be(video);
    }

    [Fact]
    public void OneOtherValueMakesAnOwnChoice_WhichStillLeadsToALevel()
    {
        var video = VideoSettings.Balanced.TurnGrass(1);

        video.Level.Should().Be("Own choice");
        video.TurnLevel(1).Level.Should().Be("Light");
        video.TurnLevel(-1).Level.Should().Be("Beautiful");
    }

    [Fact]
    public void EachValueComesBackAfterAllTheOthers()
    {
        var video = VideoSettings.Light;

        video.TurnPicture(1).TurnPicture(-1).Should().Be(video);
        video.TurnEdges(1).TurnEdges(1).TurnEdges(1).Should().Be(video);
        video.TurnShadows(-1).Shadows.Should().Be(4096);
    }

    [Fact]
    public void ChoicesComeBackFromTheDisk_AndABadValueIsReplaced()
    {
        var file = new SaveFile<VideoSettings>(_path);

        file.Save(VideoSettings.Light).Should().BeTrue();
        file.Load().Should().Be(VideoSettings.Light);

        File.WriteAllText(_path, """{"Picture":9000,"Edges":3,"Shadows":-1,"Grass":40}""");
        file.Load()!.Repair().Should().Be(VideoSettings.Beautiful with { Grass = 40 });
    }
}
