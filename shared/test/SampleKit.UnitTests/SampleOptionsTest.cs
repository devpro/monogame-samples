using AwesomeAssertions;
using SampleKit.Drawing;
using Xunit;

namespace SampleKit.UnitTests;

public class SampleOptionsTest
{
    [Fact]
    public void Parse_ReadsTheSizeAndTheQuality()
    {
        var options = SampleOptions.Parse(["--size", "3840x2160", "--quality", "light"]);

        options.Size.Should().Be((3840, 2160));
        options.Quality.Should().Be(VideoSettings.Light);
    }

    [Theory]
    [InlineData("--size", "large")]
    [InlineData("--size", "0x720")]
    [InlineData("--quality", "ugly")]
    [InlineData("--other", "1")]
    public void Parse_RefusesWhatItDoesNotKnow(string name, string value)
    {
        var parse = () => SampleOptions.Parse([name, value]);

        parse.Should().Throw<ArgumentException>();
    }
}
