using System.Xml.Linq;
using AwesomeAssertions;
using Xunit;

namespace Launcher.UnitTests;

public class SampleFoldersTest
{
    private readonly SampleFolders _folders = SampleFolders.FromProgram(AppContext.BaseDirectory);

    [Fact]
    public void All_HoldsEveryGameOfTheSolution()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root!.FullName, "MonogameSamples.slnx")))
        {
            root = root.Parent;
        }

        var games = XDocument.Load(Path.Combine(root.FullName, "MonogameSamples.slnx")).Descendants("Project")
            .Select(project => project.Attribute("Path")!.Value)
            .Where(path => !path.StartsWith("launcher/") && File.ReadAllText(Path.Combine(root.FullName, path)).Contains("<OutputType>WinExe<"));

        Sample.All.Select(sample => $"{sample.Folder}/src/{sample.Project}/{sample.Project}.csproj").Should().BeEquivalentTo(games);
    }

    [Fact]
    public void FindProgram_FindsEverySample_BecauseTheLauncherBuildsThem()
    {
        Sample.All.Where(sample => _folders.FindProgram(sample) is null).Should().BeEmpty();
    }

    [Fact]
    public void FindProgram_FindsNothing_WhenTheSampleIsNotBuilt()
    {
        _folders.FindProgram(new Sample("None", "none", "None", "")).Should().BeNull();
    }
}
