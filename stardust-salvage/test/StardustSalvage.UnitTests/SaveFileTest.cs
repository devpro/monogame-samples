using AwesomeAssertions;
using Xunit;

namespace StardustSalvage.UnitTests;

public sealed class SaveFileTest : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"stardust-salvage-{Guid.NewGuid():N}");

    private string FilePath => Path.Combine(_folder, "game", "save.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    [Fact]
    public void Profile_ComesBack_WithItsWeapons()
    {
        var profile = new Profile { Cogs = 2000, Glass = 5, Chapter = 2, Step = 4, HasBoots = true, IsFinished = true };
        profile.Give(WeaponKind.Sparker).Learn(1500);
        profile.BuyUpgrade(profile.Give(WeaponKind.Popper), Upgrade.Pace);
        profile.BuyArmor();
        profile.Found.Add("1-2");
        profile.Treasures.Add(Treasure.Umbrella);
        profile.Travel(1);
        var file = new SaveFile(FilePath);
        file.Save(profile).Should().BeTrue();
        // writes over the first file, as each save does
        file.Save(profile).Should().BeTrue();

        file.Load().GetData().Should().BeEquivalentTo(profile.GetData());
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"Cogs\": ")]
    [InlineData("null")]
    public void DamagedFile_StartsANewTale(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, content);

        new SaveFile(FilePath).Load().Weapons.Should().BeEmpty();
    }
}
