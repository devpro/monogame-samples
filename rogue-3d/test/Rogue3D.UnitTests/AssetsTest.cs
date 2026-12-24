using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;
using Xunit;

namespace Rogue3D.UnitTests;

public class AssetsTest
{
    public static TheoryData<string> Characters =>
        ["hero/Knight.glb", "hero/Barbarian.glb", "skeletons/Skeleton_Minion.glb", "skeletons/Skeleton_Rogue.glb", "skeletons/Skeleton_Warrior.glb",
            "skeletons/Skeleton_Mage.glb"];

    [Theory]
    [MemberData(nameof(Characters))]
    public void Character_StandsUpright_WhenItIsIdle(string path)
    {
        var model = Load(path);
        var animator = new Animator(model, "Idle");

        animator.Update(0.5f);

        var positions = model.Parts.Where(part => part.Skin is not null).SelectMany(part => Skin(part, animator.Matrices)).ToList();
        positions.Min(position => position.Y).Should().BeInRange(-0.2f, 0.2f, "the feet are on the ground");
        positions.Max(position => position.Y).Should().BeInRange(1.8f, 3f);
        (positions.Max(position => position.X) - positions.Min(position => position.X)).Should().BeLessThan(1.7f, "the arms are down");
    }

    [Theory]
    [MemberData(nameof(Characters))]
    public void Character_FitsInTheEffect(string path)
    {
        Load(path).Parts.Where(part => part.Skin is not null)
            .Should().OnlyContain(part => part.Skin!.Joints.Length <= SkinnedEffect.MaxBones);
    }

    [Fact]
    public void Animator_StopsAtTheEndOfAnAction()
    {
        var animator = new Animator(Load("hero/Knight.glb"), "Idle");

        animator.Play("Hit_A", false);
        animator.IsFinished.Should().BeFalse();
        animator.Update(10);

        animator.IsFinished.Should().BeTrue();
    }

    private static GltfModel Load(string path)
    {
        return GltfModel.Load(Path.Combine(AppContext.BaseDirectory, "Assets", path));
    }

    private static IEnumerable<Vector3> Skin(ModelPart part, Matrix[] nodes)
    {
        var bones = part.Skin!.Joints.Select((joint, i) => part.Skin.InverseBinds[i] * nodes[joint]).ToArray();
        foreach (var vertex in part.Vertices)
        {
            var joints = vertex.Joints.ToVector4();
            yield return (Vector3.Transform(vertex.Position, bones[(int)joints.X]) * vertex.Weights.X)
                + (Vector3.Transform(vertex.Position, bones[(int)joints.Y]) * vertex.Weights.Y)
                + (Vector3.Transform(vertex.Position, bones[(int)joints.Z]) * vertex.Weights.Z)
                + (Vector3.Transform(vertex.Position, bones[(int)joints.W]) * vertex.Weights.W);
        }
    }
}
