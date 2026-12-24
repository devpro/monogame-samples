using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace StardustSalvage;

/// <summary>
/// Moves the bones of a guardian. Its model has a skeleton but no animation, so the code bends the legs, the wings and the head.
/// </summary>
public sealed class Creature
{
    private readonly Rig _rig;
    private readonly Dictionary<string, int[]> _families = [];

    public Creature(Rig rig)
    {
        _rig = rig;
        var nodes = rig.Model.Nodes;
        for (var i = 0; i < nodes.Count; i++)
        {
            var first = i;
            _families[nodes[i].Name] = [i, .. Enumerable.Range(0, nodes.Count).Where(node => node != first && IsUnder(node, first))];
        }

        bool IsUnder(int node, int family)
        {
            for (var parent = nodes[node].Parent; parent >= 0; parent = nodes[parent].Parent)
            {
                if (parent == family)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public Rig Rig => _rig;

    /// <summary>
    /// Gets the bones for this moment of a fight.
    /// </summary>
    public Matrix[] GetPose(Guardian guardian, float time)
    {
        var pose = (Matrix[])_rig.Model.RestMatrices.Clone();
        var step = guardian.IsMoving ? MathF.Sin(time * 9) : 0;
        switch (guardian)
        {
            case ClawKing crab:
                PoseCrab(pose, crab, time);
                break;
            case ShellRoller snail:
                // stretches the neck, and pulls it in before a roll
                Bend(pose, "spine.003", Vector3.Right, snail.State is ShellRoller.Mode.Hide or ShellRoller.Mode.Roll ? 0.9f : 0.08f * MathF.Sin(time * 2.4f));
                Bend(pose, "tail.001", Vector3.Up, 0.2f * MathF.Sin(time * 3));
                break;
            case SnowBear bear:
                PoseBear(pose, bear, step, time);
                break;
            case StormDragon dragon:
                var beat = dragon.State switch { StormDragon.Mode.Fallen => -0.5f, StormDragon.Mode.Dive => 0.15f, StormDragon.Mode.Drink => 0.5f + (0.1f * MathF.Sin(time * 3)), _ => 0.55f * MathF.Sin(time * 6) };
                Flap(pose, beat);
                Bend(pose, "tail.001", Vector3.Up, 0.25f * MathF.Sin(time * 2.2f));
                Bend(pose, "head", Vector3.Right, dragon.State == StormDragon.Mode.Drink ? -0.4f : 0.08f * MathF.Sin(time * 2));
                Tuck(pose, dragon.State is StormDragon.Mode.Drink or StormDragon.Mode.Fallen ? 0 : 0.8f, "frontleg.001", "backleg.001");
                break;
            case MoonFrog frog:
                PoseFrog(pose, frog, time);
                break;
            case CircusElephant elephant:
                PoseElephant(pose, elephant, step, time);
                break;
            case LavaSalamander salamander:
                PoseSalamander(pose, salamander, time);
                break;
            case NightOwl owl:
                Flap(pose, owl.State switch { NightOwl.Mode.Dazzled => -0.4f, NightOwl.Mode.Dive => 0.2f, _ => 0.6f * MathF.Sin(time * 5) });
                Bend(pose, "head", Vector3.Forward, owl.State == NightOwl.Mode.Stare ? 0.5f : owl.IsOpen ? 0.35f * MathF.Sin(time * 4) : 0.1f * MathF.Sin(time * 1.4f));
                Tuck(pose, owl.IsOpen ? 0 : 0.8f, "frontleg.001", "backleg.001");
                break;
        }

        return pose;
    }

    /// <summary>
    /// Gets the bones of a friend who stands and waits. The arms go down, because the models hold them out.
    /// </summary>
    public Matrix[] GetIdlePose(string? arm, float time)
    {
        var pose = (Matrix[])_rig.Model.RestMatrices.Clone();
        if (arm is not null)
        {
            var swing = 0.06f * MathF.Sin(time * 1.7f);
            Bend(pose, $"{arm}.L", Vector3.Forward, 1.05f + swing);
            Bend(pose, $"{arm}.R", Vector3.Forward, -1.05f - swing);
        }

        if (Array.Find(["Head.001", "head", "Head"], _families.ContainsKey) is { } head)
        {
            Bend(pose, head, Vector3.Right, 0.05f * MathF.Sin(time * 2.1f));
            Bend(pose, head, Vector3.Forward, 0.05f * MathF.Sin(time * 1.3f));
        }

        return pose;
    }

    private void PoseFrog(Matrix[] pose, MoonFrog frog, float time)
    {
        // stretches the legs in the air, and folds them on the ground
        var stretch = frog.State == MoonFrog.Mode.Hop ? 0.9f : 0;
        foreach (var side in new[] { "L", "R" })
        {
            Bend(pose, $"thigh.{side}", Vector3.Right, stretch);
            Bend(pose, $"front_thigh.{side}", Vector3.Right, -0.5f * stretch);
        }

        // opens and closes the body like a breath, which is fast after the last jump
        var breath = frog.IsOpen ? 0.16f * MathF.Sin(time * 7) : 0.05f * MathF.Sin(time * 2);
        Bend(pose, "Head.001", Vector3.Right, frog.State == MoonFrog.Mode.Croak ? -0.35f : breath);
    }

    private void PoseElephant(Matrix[] pose, CircusElephant elephant, float step, float time)
    {
        var walk = elephant.State == CircusElephant.Mode.Charge ? 0.65f * MathF.Sin(time * 16) : step * 0.4f;
        Bend(pose, "front_thigh.L", Vector3.Right, walk);
        Bend(pose, "front_thigh.R", Vector3.Right, -walk);
        Bend(pose, "thigh.L", Vector3.Right, -walk);
        Bend(pose, "thigh.R", Vector3.Right, walk);
        // lifts the trunk to spray and to greet the public
        var isUp = elephant.State is CircusElephant.Mode.March or CircusElephant.Mode.Bow;
        Bend(pose, "Trunk.001", Vector3.Right, isUp ? -0.9f + (0.15f * MathF.Sin(time * 3)) : 0.1f * MathF.Sin(time * 2));
        var ears = 0.25f * MathF.Sin(time * (elephant.IsOpen ? 5 : 2.4f));
        Bend(pose, "ear.L", Vector3.Up, ears);
        Bend(pose, "ear.R", Vector3.Up, -ears);
    }

    private void PoseSalamander(Matrix[] pose, LavaSalamander salamander, float time)
    {
        var (size, pace) = salamander.State switch { LavaSalamander.Mode.Swim => (0.2f, 6f), LavaSalamander.Mode.Cool => (0.05f, 2f), _ => (0.1f, 8f) };
        var bones = new[] { "spine.003", "spine.004", "spine.005", "tail.001", "tail.002", "tail.003" };
        for (var i = 0; i < bones.Length; i++)
        {
            Bend(pose, bones[i], Vector3.Up, size * MathF.Sin((time * pace) - (i * 0.9f)));
        }

        foreach (var (leg, phase) in new[] { ("frontleg", 0f), ("middleleg", 2f), ("backleg", 4f) })
        {
            Bend(pose, $"{leg}.L", Vector3.Right, size * 1.5f * MathF.Sin((time * pace) + phase));
            Bend(pose, $"{leg}.R", Vector3.Right, -size * 1.5f * MathF.Sin((time * pace) + phase));
        }
    }

    private void PoseCrab(Matrix[] pose, ClawKing crab, float time)
    {
        for (var i = 1; i <= 3; i++)
        {
            foreach (var (name, side) in new[] { ("R", -1), ("L", 1) })
            {
                var phase = (time * 13) + (i * 2.1f) + (side * 1.5f);
                Bend(pose, $"leg{i}.001.{name}", Vector3.Forward, crab.IsMoving ? side * 0.3f * MathF.Max(0, MathF.Sin(phase)) : 0);
                Bend(pose, $"leg{i}.001.{name}", Vector3.Up, crab.IsMoving ? 0.25f * MathF.Cos(phase) : 0);
            }
        }

        // lifts the claws before a charge, and pushes them into the sand after it
        var lift = crab.State switch
        {
            ClawKing.Mode.Raise => 0.75f * MathF.Min(1, crab.Since * 4),
            ClawKing.Mode.Rush => 0.2f,
            ClawKing.Mode.Stuck => -0.5f,
            ClawKing.Mode.Spray => 0.4f,
            _ => 0.12f * MathF.Sin(time * 3)
        };
        foreach (var (name, side) in new[] { ("R", -1), ("L", 1) })
        {
            Bend(pose, $"frontarm.001.{name}", Vector3.Up, -side * 0.75f);
            Bend(pose, $"frontarm.001.{name}", Vector3.Backward, side * lift);
            Bend(pose, $"claw.001.{name}", Vector3.Backward, side * (0.12f + (0.12f * MathF.Sin(time * 5))));
        }
    }

    private void PoseBear(Matrix[] pose, SnowBear bear, float step, float time)
    {
        Bend(pose, "front_thigh.L", Vector3.Right, step * 0.45f);
        Bend(pose, "front_thigh.R", Vector3.Right, -step * 0.45f);
        Bend(pose, "thigh.L", Vector3.Right, -step * 0.45f);
        Bend(pose, "thigh.R", Vector3.Right, step * 0.45f);
        if (bear.State == SnowBear.Mode.Throw)
        {
            // swings one paw, which reaches the front when the ball leaves
            Bend(pose, "front_thigh.R", Vector3.Right, -1.1f * MathF.Max(0, MathF.Sin(bear.Since * 4)));
        }

        Bend(pose, "Head.001", bear.IsOpen ? Vector3.Forward : Vector3.Right, bear.IsOpen ? 0.3f * MathF.Sin(time * 4) : 0.07f * MathF.Sin(time * 2));
    }

    private void Flap(Matrix[] pose, float angle)
    {
        foreach (var (name, side) in new[] { ("R", -1), ("L", 1) })
        {
            Bend(pose, $"wing.001.{name}", Vector3.Backward, side * angle);
            Bend(pose, $"wing.002.{name}", Vector3.Backward, side * angle * 0.6f);
        }
    }

    /// <summary>
    /// Pulls the legs back under the body for a flight.
    /// </summary>
    private void Tuck(Matrix[] pose, float angle, params string[] legs)
    {
        foreach (var leg in legs)
        {
            Bend(pose, $"{leg}.R", Vector3.Right, angle);
            Bend(pose, $"{leg}.L", Vector3.Right, angle);
        }
    }

    /// <summary>
    /// Turns a bone, and all that hangs on it, around its own place. The axis is the one of the model, which looks at +Z.
    /// </summary>
    private void Bend(Matrix[] pose, string bone, Vector3 axis, float angle)
    {
        var family = _families[bone];
        var place = pose[family[0]].Translation;
        var turn = Matrix.CreateTranslation(-place) * Matrix.CreateFromAxisAngle(axis, angle) * Matrix.CreateTranslation(place);
        foreach (var node in family)
        {
            pose[node] *= turn;
        }
    }
}
