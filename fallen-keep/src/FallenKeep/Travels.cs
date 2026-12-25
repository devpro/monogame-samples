using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace FallenKeep;

/// <summary>
/// Reads how far the steps of a strike carry the knight, which his file keeps in a node beside the skeleton.
/// </summary>
public sealed class Travels(GltfModel model)
{
    private readonly int _node = model.FindNode("Travel");
    private readonly Dictionary<string, ModelChannel?> _channels = [];

    /// <summary>
    /// Gets the distance from the start of the animation, in meters. It is zero for a move that the game itself carries.
    /// </summary>
    public float Get(string clip, float time)
    {
        if (!_channels.TryGetValue(clip, out var channel))
        {
            channel = _channels[clip] = model.GetClip(clip).Channels.FirstOrDefault(item => item.Node == _node);
        }

        if (channel is null)
        {
            return 0;
        }

        var next = Array.FindIndex(channel.Times, value => value >= time);
        if (next <= 0)
        {
            return next == 0 ? 0 : channel.Values[^1].Z - channel.Values[0].Z;
        }

        var amount = (time - channel.Times[next - 1]) / (channel.Times[next] - channel.Times[next - 1]);
        return MathHelper.Lerp(channel.Values[next - 1].Z, channel.Values[next].Z, amount) - channel.Values[0].Z;
    }
}
