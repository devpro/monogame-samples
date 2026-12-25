using AwesomeAssertions;
using Microsoft.Xna.Framework;
using SampleKit.Models;
using Xunit;

namespace FallenKeep.UnitTests;

public class KnightTest
{
    private const float Frame = 1 / 60f;

    private static readonly Vector2 s_court = new(0, -62);
    private static readonly KnightOrder s_nothing = default;
    private static readonly KnightOrder s_strike = new(Vector2.Zero, false, true, false);

    private readonly Obstacles _obstacles = new();
    private readonly Knight _knight = new(s_court, 0, (clip, time) => clip == "SlashA" ? MathF.Min(1, time) : 0);

    [Fact]
    public void KnightStandsCalmlyWithoutAnOrder()
    {
        Step(s_nothing, 1);

        _knight.Place.Should().Be(s_court);
        _knight.Clip.Should().Be("Idle");
        _knight.HasSwordInHand.Should().BeFalse();
    }

    [Fact]
    public void RunIsFasterThanTheCommonPace()
    {
        var other = new Knight(s_court, 0, (_, _) => 0);
        Step(new KnightOrder(Vector2.UnitY, false, false, false), 1);
        for (var i = 0; i < 60; i++)
        {
            other.Step(Frame, new KnightOrder(Vector2.UnitY, true, false, false), _obstacles);
        }

        _knight.Place.Y.Should().BeGreaterThan(s_court.Y + 3);
        other.Place.Y.Should().BeGreaterThan(_knight.Place.Y + 1);
    }

    [Fact]
    public void StrikeCarriesTheKnightAsItsAnimationDoes()
    {
        _knight.Step(Frame, s_strike, _obstacles);
        Step(s_nothing, 0.6f);

        _knight.HasSwordInHand.Should().BeTrue();
        _knight.Place.Y.Should().BeApproximately(s_court.Y + 0.43f, 0.04f);
    }

    [Fact]
    public void ThreePressesGiveThreeDifferentStrikes()
    {
        var clips = new List<string>();
        for (var i = 0; i < 100; i++)
        {
            _knight.Step(Frame, i % 24 == 0 && i < 72 ? s_strike : s_nothing, _obstacles);
            if (clips.Count == 0 || clips[^1] != _knight.Clip)
            {
                clips.Add(_knight.Clip);
            }
        }

        clips.Should().StartWith(["SlashA", "SlashB", "SlashC"]);
    }

    [Fact]
    public void StrikeCannotBeStoppedByAWalk()
    {
        _knight.Step(Frame, s_strike, _obstacles);
        _knight.Step(Frame, new KnightOrder(Vector2.UnitX, true, false, false), _obstacles);

        _knight.IsBusy.Should().BeTrue();
        _knight.Heading.Should().Be(0);
    }

    [Fact]
    public void RollGoesWhereThePlayerAsks()
    {
        _knight.Step(Frame, new KnightOrder(Vector2.UnitX, false, false, true), _obstacles);
        Step(s_nothing, 1.2f);

        _knight.Place.X.Should().BeApproximately(4.6f, 0.1f);
        _knight.Clip.Should().Be("Idle");
    }

    [Fact]
    public void SwordGoesBackAfterSomeCalmSeconds()
    {
        _knight.Step(Frame, s_strike, _obstacles);
        Step(s_nothing, 3);
        _knight.Clip.Should().Be("Ready");

        Step(s_nothing, 6);
        _knight.Clip.Should().Be("Idle");
    }

    [Fact]
    public void WallStopsTheKnight()
    {
        _obstacles.AddWall(-5, -60, 5, -59);

        Step(new KnightOrder(Vector2.UnitY, true, false, false), 2);

        _knight.Place.Y.Should().BeApproximately(-60 - Knight.Radius, 0.01f);
    }

    [Fact]
    public void FileOfTheKnightHoldsEveryMove()
    {
        var model = GltfModel.Load(Path.Combine(AppContext.BaseDirectory, "Assets/Knight/knight.glb"));
        var travels = new Travels(model);

        foreach (var clip in new[]
        {
            "Idle", "Run", "Ready", "Walk", "WalkCalm", "Jog", "Sprint", "SprintCalm", "Roll", "RollCalm", "SlashA", "SlashARest", "SlashB", "SlashBRest", "SlashC",
            "Heavy", "Thrust", "Hurt", "Death", "KneelDown", "Kneel", "Drink"
        })
        {
            model.GetClip(clip).Duration.Should().BePositive();
        }

        travels.Get("SlashA", 0).Should().Be(0);
        travels.Get("SlashC", 5).Should().BeInRange(1, 2.5f);
        travels.Get("Roll", 1).Should().Be(0);
    }

    private void Step(KnightOrder order, float time)
    {
        for (var i = 0; i < MathF.Round(time / Frame); i++)
        {
            _knight.Step(Frame, order, _obstacles);
        }
    }
}
