namespace Launcher;

/// <summary>
/// Finds the files of the samples in the repository.
/// </summary>
/// <param name="root">The root of the repository.</param>
/// <param name="configuration">The configuration of the build, such as Debug.</param>
public sealed class SampleFolders(string root, string configuration)
{
    private const string SolutionName = "MonogameSamples.slnx";

    /// <summary>
    /// Reads the root and the configuration from the folder of the launcher, which ends with "bin/(configuration)/(framework)".
    /// </summary>
    public static SampleFolders FromProgram(string programFolder)
    {
        var folder = new DirectoryInfo(Path.TrimEndingDirectorySeparator(programFolder));
        var configuration = folder.Parent?.Name ?? "";
        var root = folder;
        while (root is not null && !File.Exists(Path.Combine(root.FullName, SolutionName)))
        {
            root = root.Parent;
        }

        return root is null
            ? throw new DirectoryNotFoundException($"No {SolutionName} above {programFolder}")
            : new SampleFolders(root.FullName, configuration);
    }

    public string? FindPicture(Sample sample)
    {
        var path = Path.Combine(root, sample.Folder, "screenshot.png");
        return File.Exists(path) ? path : null;
    }

    /// <summary>
    /// Finds the program of a sample, or nothing when it is not built.
    /// </summary>
    public string? FindProgram(Sample sample)
    {
        var folder = new DirectoryInfo(Path.Combine(root, sample.Folder, "src", sample.Project, "bin", configuration));
        if (!folder.Exists)
        {
            return null;
        }

        var name = OperatingSystem.IsWindows() ? $"{sample.Project}.exe" : sample.Project;
        // takes the last build, because the folder of an older framework stays after an upgrade
        return folder.EnumerateDirectories()
            .Select(framework => new FileInfo(Path.Combine(framework.FullName, name)))
            .Where(file => file.Exists)
            .MaxBy(file => file.LastWriteTimeUtc)?.FullName;
    }
}
