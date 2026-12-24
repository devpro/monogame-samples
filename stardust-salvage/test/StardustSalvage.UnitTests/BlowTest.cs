using AwesomeAssertions;
using Microsoft.Xna.Framework;
using SampleKit.Models;
using Xunit;

namespace StardustSalvage.UnitTests;

public sealed class BlowTest
{
    private const float Elapsed = 1 / 60f;

    private static string Folder => Path.Combine(AppContext.BaseDirectory, "Assets");

    [Fact]
    public void Combo_PlaysThreeMoves_ThenStartsAgain()
    {
        var blows = Strike(_ => true, 170);

        blows.Take(4).Should().Equal(Blow.All[0], Blow.All[1], Blow.All[2], Blow.All[0]);
    }

    [Fact]
    public void Combo_StartsAgain_AfterAPause()
    {
        var blows = Strike(step => step is 0 or 80, 100);

        blows.Should().Equal(Blow.All[0], Blow.All[0]);
    }

    [Fact]
    public void Press_InTheMiddleOfABlow_IsRemembered()
    {
        var blows = Strike(step => step is 0 or 15, 60);

        blows.Should().Equal(Blow.All[0], Blow.All[1]);
    }

    [Fact]
    public void Blow_DoesNotCarryTheHeroOverAnEdge()
    {
        var mission = new Mission(2, new Profile { Chapter = 2, Step = 3 }, new Random(1)) { Talk = null };
        // removes the enemies, because their hits do throw the hero over an edge
        mission.Foes.Clear();
        var start = mission.Hero.Position;

        for (var i = 0; i < 400; i++)
        {
            mission.Update(new Orders(new Vector2(0, 1), IsStrikePressed: true), Elapsed);
        }

        mission.Hero.Position.Y.Should().BeGreaterThan(start.Y - 1.5f);
        mission.Hero.IsGrounded.Should().BeTrue();
    }

    [Theory]
    [InlineData(60)]
    [InlineData(144)]
    public void Blow_InTheAir_WaitsForTheGround_AndSlamsOnce(int rate)
    {
        var mission = new Mission(0, new Profile(), new Random(1)) { Talk = null };
        var slams = 0;
        for (var i = 0; i < rate * 3; i++)
        {
            mission.Update(new Orders(Vector2.Zero, IsJumpPressed: i == 0 || i == rate * 3 / 10, IsJumpHeld: true, IsStrikePressed: i == rate / 2), 1f / rate);
            if (mission.Hero.StrikeLeft > 0)
            {
                mission.Hero.Blow.Should().Be(Blow.Air);
                mission.Hero.IsGliding.Should().BeFalse();
            }

            slams += mission.Events.Count(happening => happening.Kind == EventKind.HammerSlam);
            mission.ClearEvents();
        }

        slams.Should().Be(1);
        mission.Hero.StrikeLeft.Should().Be(0);
        mission.Hero.IsGrounded.Should().BeTrue();
    }

    [Fact]
    public void Jump_EndsASlam_SoThatTheVoidCanBeAvoided()
    {
        var hero = new Hero(new Vector3(0, 30, 0));
        var zone = new Zone("Void", Chapters.Create(2).Look, 1, 1);
        for (var i = 0; i < 60; i++)
        {
            hero.Update(new Orders(Vector2.Zero, IsStrikePressed: i == 20), zone, false, Elapsed);
        }

        hero.IsSlamming.Should().BeTrue();
        hero.Update(new Orders(Vector2.Zero, IsJumpPressed: true, IsJumpHeld: true), zone, false, Elapsed);

        hero.IsSlamming.Should().BeFalse();
        hero.Velocity.Y.Should().BePositive();
    }

    [Fact]
    public void Pose_KeepsTheBodyWhole_AndTheHandsOnTheHandle()
    {
        var hero = GltfModel.Load(Path.Combine(Folder, "godot", "player.glb"));
        var stand = new Animator(hero, "Idle-cycle").Matrices;
        var blows = new BlowPose(GltfModel.Load(Path.Combine(Folder, "kaykit", "Mage.glb")), hero, stand);
        var (left, right, elbow) = (hero.FindNode("hand.L"), hero.FindNode("hand.R"), hero.FindNode("forearm.R"));
        var arm = Vector3.Distance(stand[right].Translation, stand[elbow].Translation);

        foreach (var blow in Blow.All.Append(Blow.Air))
        {
            for (var age = 0f; age < blow.Length; age += 0.02f)
            {
                var (nodes, handle, face) = blows.Get(blow, age, BlowPose.HandReach);

                Vector3.Distance(nodes[right].Translation, nodes[elbow].Translation).Should().BeApproximately(arm, 0.01f);
                handle.Length().Should().BeApproximately(1, 0.01f);
                MathF.Abs(Vector3.Dot(handle, face)).Should().BeLessThan(0.05f);
            }

            // holds with both hands at the moment of the hit
            var (hit, way, _) = blows.Get(blow, blow.Impact, BlowPose.HandReach);
            var between = hit[left].Translation - hit[right].Translation;
            (between - (way * Vector3.Dot(between, way))).Length().Should().BeLessThan(0.25f);
        }
    }

    private static List<Blow> Strike(Func<int, bool> isPressed, int steps)
    {
        var mission = new Mission(0, new Profile(), new Random(1)) { Talk = null };
        var blows = new List<Blow>();
        for (var i = 0; i < steps; i++)
        {
            mission.Update(new Orders(Vector2.Zero, IsStrikePressed: isPressed(i)), Elapsed);
            if (mission.Hero.HasStruck)
            {
                blows.Add(mission.Hero.Blow);
            }
        }

        return blows;
    }
}
