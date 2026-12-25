using System.Collections.Concurrent;
using Microsoft.Xna.Framework;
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
        return s_models.GetOrAdd(Path.Combine(folder, $"{file}_-_low_poly_model.glb"), path => new Lazy<GltfModel>(() => Read(path))).Value;
    }

    private static GltfModel Read(string path)
    {
        var model = GltfModel.Load(path);
        // brings the car to the middle, because some files hold it beside others of its maker
        var boxes = model.Parts.Select(part => PropBuilder.GetBox(part, model)).ToArray();
        var move = Matrix.CreateTranslation(0, 0, -(boxes.Min(box => box.Min.Z) + boxes.Max(box => box.Max.Z)) / 2);
        for (var i = 0; i < model.RestMatrices.Length; i++)
        {
            model.RestMatrices[i] *= move;
        }

        return model;
    }

    /// <summary>
    /// Reads all the cars at the same time, which makes the start shorter.
    /// </summary>
    public static void Prepare(string folder)
    {
        CarSpec.All.Select(spec => spec.File).Concat(VehicleKind.All.Select(kind => kind.File).OfType<string>()).Distinct().AsParallel().ForAll(file => Load(folder, file));
    }
}
