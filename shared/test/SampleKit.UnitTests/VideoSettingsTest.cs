using AwesomeAssertions;
using SampleKit.Drawing;
using Xunit;

namespace SampleKit.UnitTests;

public sealed class VideoSettingsTest : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"sample-kit-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    [Fact]
    public void TurnLevel_GoesThroughTheLevels_AndKeepsTheScreen()
    {
        var video = VideoSettings.Beautiful with { IsFullScreen = true };

        video = video.TurnLevel(1);
        video.GetLevel().Should().Be("Light");
        video.IsFullScreen.Should().BeTrue();
        video.TurnLevel(1).GetLevel().Should().Be("Balanced");
        video.TurnShadows(1).GetLevel().Should().Be("Own choice");
    }

    [Theory]
    [InlineData(1920, 1080, 2880, 1620)]
    [InlineData(3840, 2160, 3840, 2160)]
    public void GetSize_DrawsMorePixels_OnlyOnAScreenThatIsNotFineEnough(int width, int height, int wishedWidth, int wishedHeight)
    {
        VideoSettings.Beautiful.GetSize(width, height).Should().Be((wishedWidth, wishedHeight));
    }

    [Fact]
    public void Load_GivesBackWhatWasSaved()
    {
        var file = new VideoFile(Path.Combine(_folder, "video.json"));
        file.Load().Should().Be(VideoSettings.Beautiful);

        file.Save(VideoSettings.Light with { ShowsRate = true });

        file.Load().Should().Be(VideoSettings.Light with { ShowsRate = true });
    }

    [Theory]
    [InlineData("nothing")]
    [InlineData("null")]
    [InlineData("""{"Picture":9000,"Edges":-3,"Shadows":123456}""")]
    public void Load_RepairsADamagedFile(string text)
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "video.json");
        File.WriteAllText(path, text);

        new VideoFile(path).Load().Should().Be(VideoSettings.Beautiful);
    }
}
