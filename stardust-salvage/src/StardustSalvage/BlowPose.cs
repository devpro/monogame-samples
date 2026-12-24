using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace StardustSalvage;

/// <summary>
/// Puts the moves of another character on the body of the hero, whose own animations have no blow.
/// The two skeletons differ, so it copies the turn of the trunk and the direction of each limb, and never the places.
/// </summary>
public sealed class BlowPose
{
    // is where the right hand holds the handle, from its middle: near the end, which gives the longest reach
    public const float Grip = 0.56f;

    // is the room between the two hands
    public const float HandReach = 0.22f;

    private static readonly string[] s_trunk = ["hips", "spine", "chest", "head"];
    private static readonly string[] s_heroTrunk = ["hips", "spine1", "chest", "neck"];

    private readonly GltfModel _source;
    private readonly GltfModel _hero;
    private readonly Matrix[] _stand;
    private readonly Matrix[] _sourceRest;
    private readonly Dictionary<int, int[]> _branches = [];
    private readonly (int From, int To, int HeroFrom, int HeroTo)[] _limbs;
    private readonly (int Source, int Hero)[] _trunk;
    private readonly (int Source, int Hero)[] _feet;
    private readonly int _slot;
    private readonly int _leftSlot;
    private readonly int _shoulder;
    private readonly int _elbow;
    private readonly int _hand;
    private readonly int _rightHand;

    public BlowPose(GltfModel source, GltfModel hero, Matrix[] stand)
    {
        (_source, _hero, _stand) = (source, hero, (Matrix[])stand.Clone());
        _sourceRest = source.RestMatrices;
        _trunk = [.. s_trunk.Zip(s_heroTrunk, (from, to) => (source.FindNode(from), hero.FindNode(to)))];
        _feet = [(source.FindNode("foot.l"), hero.FindNode("foot.L")), (source.FindNode("foot.r"), hero.FindNode("foot.R"))];
        _limbs =
        [
            .. new[] { "l", "r" }.SelectMany(side => new[]
            {
                Join($"upperarm.{side}", $"lowerarm.{side}", $"upper_arm.{side.ToUpperInvariant()}", $"forearm.{side.ToUpperInvariant()}"),
                Join($"lowerarm.{side}", $"wrist.{side}", $"forearm.{side.ToUpperInvariant()}", $"hand.{side.ToUpperInvariant()}"),
                Join($"upperleg.{side}", $"lowerleg.{side}", $"thigh.{side.ToUpperInvariant()}", $"shin.{side.ToUpperInvariant()}"),
                Join($"lowerleg.{side}", $"foot.{side}", $"shin.{side.ToUpperInvariant()}", $"foot.{side.ToUpperInvariant()}")
            })
        ];
        (_slot, _leftSlot) = (source.FindNode("handslot.r"), source.FindNode("handslot.l"));
        (_shoulder, _elbow, _hand, _rightHand) = (hero.FindNode("upper_arm.L"), hero.FindNode("forearm.L"), hero.FindNode("hand.L"), hero.FindNode("hand.R"));

        (int, int, int, int) Join(string from, string to, string heroFrom, string heroTo)
        {
            return (source.FindNode(from), source.FindNode(to), hero.FindNode(heroFrom), hero.FindNode(heroTo));
        }
    }

    /// <summary>
    /// Gets the joints of the hero at a time of a blow, with the direction of the handle and of the face of the hammer.
    /// </summary>
    public (Matrix[] Nodes, Vector3 Handle, Vector3 Face) Get(Blow blow, float age, float handReach)
    {
        var pose = _source.Nodes.Select(node => node.Rest).ToArray();
        _source.GetClip(blow.Clip).Apply(blow.GetClipTime(age), pose);
        var from = _source.ComputeMatrices(pose);
        var nodes = (Matrix[])_stand.Clone();
        foreach (var (source, hero) in _trunk)
        {
            SetTurn(nodes, hero, GetTurn(source, from));
        }

        foreach (var limb in _limbs)
        {
            Point(nodes, limb.HeroFrom, limb.HeroTo, from[limb.To].Translation - from[limb.From].Translation);
        }

        foreach (var (source, hero) in _feet)
        {
            SetTurn(nodes, hero, GetTurn(source, from));
        }

        // puts the lower foot on the ground, because the legs are longer than those of the other character
        var drop = _feet.Min(foot => _stand[foot.Hero].Translation.Y) - _feet.Min(foot => nodes[foot.Hero].Translation.Y);
        foreach (var node in GetBranch(_trunk[0].Hero))
        {
            nodes[node] *= Matrix.CreateTranslation(0, drop, 0);
        }

        var handle = Vector3.Normalize(Vector3.TransformNormal(Vector3.Up, from[_slot]));
        var face = Vector3.Normalize(Vector3.TransformNormal(Vector3.Right, from[_slot]));
        HoldWithLeft(nodes, handle, from[_leftSlot].Translation - from[_slot].Translation, handReach);
        if (blow.GetFlip(age) is > 0 and < MathHelper.TwoPi and var flip)
        {
            var turn = Matrix.CreateFromAxisAngle(Vector3.Right, flip);
            foreach (var node in GetBranch(_trunk[0].Hero))
            {
                nodes[node] *= Around(_stand[_trunk[0].Hero].Translation, turn);
            }

            (handle, face) = (Vector3.TransformNormal(handle, turn), Vector3.TransformNormal(face, turn));
        }

        return (nodes, handle, face);
    }

    private static Quaternion GetRotation(Matrix matrix)
    {
        matrix.Decompose(out _, out var rotation, out _);
        return rotation;
    }

    private static Matrix Around(Vector3 place, Matrix turn)
    {
        return Matrix.CreateTranslation(-place) * turn * Matrix.CreateTranslation(place);
    }

    /// <summary>
    /// Gets how far a joint of the other character has turned since its rest.
    /// </summary>
    private Matrix GetTurn(int node, Matrix[] now)
    {
        return Matrix.Invert(Matrix.CreateFromQuaternion(GetRotation(_sourceRest[node]))) * Matrix.CreateFromQuaternion(GetRotation(now[node]));
    }

    private void SetTurn(Matrix[] nodes, int node, Matrix turn)
    {
        var wanted = Matrix.CreateFromQuaternion(GetRotation(_stand[node])) * turn;
        var missing = Matrix.Invert(Matrix.CreateFromQuaternion(GetRotation(nodes[node]))) * wanted;
        Move(nodes, node, Around(nodes[node].Translation, missing));
    }

    private void Point(Matrix[] nodes, int from, int to, Vector3 way)
    {
        var now = Vector3.Normalize(nodes[to].Translation - nodes[from].Translation);
        way = Vector3.Normalize(way);
        var axis = Vector3.Cross(now, way);
        if (axis.LengthSquared() > 0.000001f)
        {
            var angle = MathF.Acos(MathHelper.Clamp(Vector3.Dot(now, way), -1, 1));
            Move(nodes, from, Around(nodes[from].Translation, Matrix.CreateFromAxisAngle(Vector3.Normalize(axis), angle)));
        }
    }

    /// <summary>
    /// Bends the left arm until its hand is on the handle, unless the move lets the handle go.
    /// </summary>
    private void HoldWithLeft(Matrix[] nodes, Vector3 handle, Vector3 between, float reach)
    {
        var hold = 1 - MathHelper.SmoothStep(0, 1, MathHelper.Clamp((between.Length() - 0.6f) / 0.25f, 0, 1));
        if (hold <= 0)
        {
            return;
        }

        var side = MathF.Sign(Vector3.Dot(between, handle)) is var sign && sign == 0 ? 1 : sign;
        var goal = Vector3.Lerp(nodes[_hand].Translation, nodes[_rightHand].Translation + (handle * side * reach), hold);
        var shoulder = nodes[_shoulder].Translation;
        var (upper, lower) = (Vector3.Distance(shoulder, nodes[_elbow].Translation), Vector3.Distance(nodes[_elbow].Translation, nodes[_hand].Translation));
        var way = goal - shoulder;
        var length = MathHelper.Clamp(way.Length(), MathF.Abs(upper - lower) + 0.001f, upper + lower - 0.001f);
        way.Normalize();
        // keeps the elbow on the side where the animation has it
        var bend = nodes[_elbow].Translation - shoulder;
        bend -= way * Vector3.Dot(bend, way);
        bend = bend.LengthSquared() < 0.00001f ? Vector3.Down : Vector3.Normalize(bend);
        var along = ((upper * upper) - (lower * lower) + (length * length)) / (2 * length);
        var elbow = shoulder + (way * along) + (bend * MathF.Sqrt(MathF.Max(0, (upper * upper) - (along * along))));
        Point(nodes, _shoulder, _elbow, elbow - shoulder);
        Point(nodes, _elbow, _hand, shoulder + (way * length) - nodes[_elbow].Translation);
    }

    private void Move(Matrix[] nodes, int root, Matrix move)
    {
        foreach (var node in GetBranch(root))
        {
            nodes[node] *= move;
        }
    }

    private int[] GetBranch(int root)
    {
        if (!_branches.TryGetValue(root, out var branch))
        {
            branch = [.. Enumerable.Range(0, _hero.Nodes.Count).Where(IsInside)];
            _branches[root] = branch;
        }

        return branch;

        bool IsInside(int node)
        {
            for (var parent = node; parent >= 0; parent = _hero.Nodes[parent].Parent)
            {
                if (parent == root)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
