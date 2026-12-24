using System.Collections.Concurrent;
using SampleKit.Models;

namespace WindyCity;

/// <summary>
/// Reads the models of the cars. It reads each file once, because the player, the traffic and the parked cars share them.
/// </summary>
public static class Garage
{
    private static readonly ConcurrentDictionary<string, Lazy<GltfModel>> s_models = [];

    /// <param name="folder">The folder of the cars.</param>
    /// <param name="file">The start of the name of the model.</param>
    public static GltfModel Load(string folder, string file)
    {
        return s_models.GetOrAdd(Path.Combine(folder, $"{file}_-_low_poly_model.glb"), path => new Lazy<GltfModel>(() => GltfModel.Load(path))).Value;
    }

    /// <summary>
    /// Reads all the cars at the same time, which makes the start shorter.
    /// </summary>
    public static void Prepare(string folder)
    {
        CarSpec.All.Select(spec => spec.File).Concat(VehicleKind.All.Select(kind => kind.File).OfType<string>()).Distinct().AsParallel().ForAll(file => Load(folder, file));
    }
}
