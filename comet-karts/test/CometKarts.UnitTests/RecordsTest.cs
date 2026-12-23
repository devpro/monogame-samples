using AwesomeAssertions;
using Xunit;

namespace CometKarts.UnitTests;

public sealed class RecordsTest : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"comet-karts-{Guid.NewGuid():N}");

    private string FilePath => Path.Combine(_folder, "game", "records.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    [Fact]
    public void BestTimes_ComeBack()
    {
        var records = new Records(FilePath);
        records.Add(World.All[1], 95, 31).Should().BeTrue();
        records.Add(World.All[1], 99, 30).Should().BeFalse();
        records.Add(World.All[1], 92, 32).Should().BeTrue();

        var loaded = new Records(FilePath);

        loaded.Get(World.All[1]).Should().Be(new WorldRecord(92, 30));
        loaded.Get(World.All[0]).Should().BeNull();
        Directory.GetFiles(Path.GetDirectoryName(FilePath)!).Should().ContainSingle();
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[1]")]
    [InlineData("{\"Fern Valley\":null}")]
    [InlineData("{\"Fern Valley\":{\"RaceTime\":0,\"LapTime\":0}}")]
    public void DamagedFile_GivesNoTime(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, content);

        new Records(FilePath).Get(World.All[0]).Should().BeNull();
    }
}
