using AwesomeAssertions;
using Xunit;

namespace PlanetHopper.UnitTests;

public sealed class SaveFileTest : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"planet-hopper-{Guid.NewGuid():N}");

    private string FilePath => Path.Combine(_folder, "game", "save.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    [Fact]
    public void Backpack_ComesBack_WithItsLevels()
    {
        var backpack = new Backpack { Purse = 72 };
        backpack.Buy(OfferKind.Drone);
        backpack.Buy(OfferKind.Heart);
        for (var i = 0; i < 4; i++)
        {
            backpack.Bubble.Use();
            backpack.Drone.Use();
        }

        backpack.AddRecord(new PlanetRecord(PlanetKind.Moon, 81.5f, 40));
        backpack.AddRecord(new PlanetRecord(PlanetKind.Moon, 95, 60));
        var file = new SaveFile(FilePath);
        file.Save(backpack).Should().BeTrue();
        // writes over the first file, as each save does
        file.Save(backpack).Should().BeTrue();
        var loaded = file.Load();

        loaded.GetData().Should().BeEquivalentTo(backpack.GetData());
        loaded.Purse.Should().Be(27);
        loaded.GetRecord(PlanetKind.Moon).Should().Be(new PlanetRecord(PlanetKind.Moon, 81.5f, 60), "the best time and the most coins count");
        loaded.MaxHealth.Should().Be(Backpack.StartHealth + 1);
        loaded.Bubble.Level.Should().Be(2);
        loaded.Drone.Level.Should().Be(2);
        loaded.Magnet.Level.Should().Be(0);
        Directory.GetFiles(Path.GetDirectoryName(FilePath)!).Should().ContainSingle();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{ \"Purse\": ")]
    [InlineData("{ \"Purse\": \"many\" }")]
    public void MissingOrDamagedFile_GivesANewBackpack(string? content)
    {
        if (content is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, content);
        }

        new SaveFile(FilePath).Load().GetData().Should().BeEquivalentTo(new Backpack().GetData());
    }

    [Fact]
    public void FileWithoutRecords_KeepsItsCoins()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "{\"Purse\":3,\"HasHeart\":true,\"BubbleUses\":0,\"MagnetUses\":null,\"DroneUses\":null}");

        var backpack = new SaveFile(FilePath).Load();

        backpack.Purse.Should().Be(3);
        backpack.MaxHealth.Should().Be(Backpack.StartHealth + 1);
        backpack.GetRecord(PlanetKind.Rust).Should().BeNull();
    }

    [Fact]
    public void StrangeNumbers_AreLimited()
    {
        var backpack = new Backpack(new BackpackData(-5, false, int.MaxValue, -3, null, [new PlanetRecord((PlanetKind)99, 1, 1)]));

        backpack.Purse.Should().Be(0);
        backpack.Bubble.Level.Should().Be(Gadget.MaxLevel);
        backpack.Magnet.Level.Should().Be(1);
    }
}
