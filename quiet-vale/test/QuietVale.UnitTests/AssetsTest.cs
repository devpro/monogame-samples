using AwesomeAssertions;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;
using Xunit;

namespace QuietVale.UnitTests;

public class AssetsTest
{
    private static readonly string s_folder = Path.Combine(AppContext.BaseDirectory, "Assets");

    public static TheoryData<string> Models => [.. Directory.GetFiles(s_folder, "*.gl*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(s_folder, path))];

    [Theory]
    [MemberData(nameof(Models))]
    public void Model_CanBeDrawn(string path)
    {
        var model = GltfModel.Load(Path.Combine(s_folder, path));

        model.Parts.Should().NotBeEmpty();
        model.Parts.Where(part => part.Skin is not null).Should().OnlyContain(part => part.Skin!.Joints.Length <= SkinnedEffect.MaxBones);
    }

    [Fact]
    public void Lands_UseModelsThatExist()
    {
        new Valley().Props.Concat(new WhiteRoad().Props).Concat(new Galleries().Props).Concat(new Harbour().Props).Concat(new Island().Props).Concat(new Valley(true).Props)
            .Select(prop => prop.Model).Distinct().Where(name => Scenery.FindCrystal(name) is null && !Craft.IsCraft(name))
            .Should().OnlyContain(name => File.Exists(Path.Combine(s_folder, $"{name}.gltf")) || File.Exists(Path.Combine(s_folder, $"{name}.glb")));
    }

    [Theory]
    [InlineData("Skeleton_Minion", "Skeletons_Awaken_Floor", "Skeletons_Inactive_Floor_Pose", "Unarmed_Melee_Attack_Punch_A")]
    [InlineData("Skeleton_Rogue", "Skeletons_Awaken_Standing", "Skeleton_Inactive_Standing_Pose", "1H_Melee_Attack_Slice_Diagonal")]
    [InlineData("Skeleton_Warrior", "Skeletons_Awaken_Standing", "Skeleton_Inactive_Standing_Pose", "1H_Melee_Attack_Chop")]
    [InlineData("Skeleton_Mage", "Skeletons_Awaken_Standing", "Spellcast_Raise", "2H_Melee_Attack_Spin")]
    public void Skeleton_HasItsAnimations(string name, params string[] clips)
    {
        var model = GltfModel.Load(Path.Combine(s_folder, "skeletons", $"{name}.glb"));

        foreach (var clip in clips)
        {
            var animator = new Animator(model, clip);
            animator.Update(0.4f);
            animator.Matrices.Should().OnlyContain(matrix => float.IsFinite(matrix.M11 + matrix.M42), $"{clip} gives a real pose");
            float.IsFinite(animator.Time).Should().BeTrue($"{clip} has a time, even when it is a single pose");
        }
    }
}
