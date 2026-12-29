using AwesomeAssertions;
using Xunit;

namespace LanternSky.UnitTests;

public sealed class SaveFileTest : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"lantern-sky-{Guid.NewGuid():N}");
    private readonly string _path;

    public SaveFileTest()
    {
        _path = Path.Combine(_folder, "save.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    [Fact]
    public void Load_GivesBackWhatWasSaved()
    {
        var progress = (Progress.Start with { Region = 1, Open = 2, IsInverted = true }).WithMotes(1, 12).WithMotes(1, 5);

        new SaveFile(_path).Save(progress).Should().BeTrue();

        new SaveFile(_path).Load().Should().BeEquivalentTo(progress);
        progress.Motes.Should().Equal(0, 12, 0, 0, 0, 0, 0, 0);
    }

    [Theory]
    [InlineData("nothing")]
    [InlineData("""{"Region":3,"Open":1,"Motes":[0,0,0,0,0,0,0,0]}""")]
    [InlineData("""{"Region":0,"Open":9,"Motes":[0,0,0,0,0,0,0,0]}""")]
    [InlineData("""{"Region":0,"Open":0}""")]
    public void Load_StartsAgain_WhenTheFileIsDamaged(string text)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(_path, text);

        new SaveFile(_path).Load().Should().Be(Progress.Start);
    }
}
