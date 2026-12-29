namespace SampleKit.Drawing;

/// <summary>
/// Reads the files that the library carries inside, so that a sample has nothing to copy.
/// </summary>
internal static class Resources
{
    public static byte[] Read(string name)
    {
        using var stream = typeof(Resources).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException($"Resource {name} is missing");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }
}
