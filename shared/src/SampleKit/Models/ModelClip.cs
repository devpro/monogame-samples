using Microsoft.Xna.Framework;

namespace SampleKit.Models;

public enum ChannelTarget
{
    Translation,
    Rotation,
    Scale
}

public sealed record ModelChannel(int Node, ChannelTarget Target, float[] Times, Vector4[] Values);

/// <summary>
/// One animation: each channel moves, turns or scales one node.
/// </summary>
public sealed record ModelClip(string Name, IReadOnlyList<ModelChannel> Channels)
{
    public float Duration { get; } = Channels.Max(channel => channel.Times[^1]);

    public void Apply(float time, NodeTransform[] pose)
    {
        foreach (var channel in Channels)
        {
            var next = Array.BinarySearch(channel.Times, time);
            next = Math.Clamp(next < 0 ? ~next : next, 0, channel.Times.Length - 1);
            var previous = Math.Max(0, next - 1);
            var length = channel.Times[next] - channel.Times[previous];
            var amount = length > 0 ? MathHelper.Clamp((time - channel.Times[previous]) / length, 0, 1) : 0;
            var (from, to) = (channel.Values[previous], channel.Values[next]);
            ref var node = ref pose[channel.Node];
            switch (channel.Target)
            {
                case ChannelTarget.Rotation:
                    node = node with { Rotation = Quaternion.Slerp(new Quaternion(from), new Quaternion(to), amount) };
                    break;
                case ChannelTarget.Translation:
                    node = node with { Translation = ToVector3(Vector4.Lerp(from, to, amount)) };
                    break;
                case ChannelTarget.Scale:
                    node = node with { Scale = ToVector3(Vector4.Lerp(from, to, amount)) };
                    break;
            }
        }
    }

    private static Vector3 ToVector3(Vector4 value)
    {
        return new Vector3(value.X, value.Y, value.Z);
    }
}
