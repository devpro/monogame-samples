using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class SoundFieldTest
{
    [Fact]
    public void Volume_FallsWithTheDistance_DownToNothing()
    {
        var last = float.MaxValue;
        for (var distance = 0f; distance < 60; distance++)
        {
            var volume = SoundField.GetVolume(distance, 10);
            volume.Should().BeInRange(0, 1).And.BeLessThanOrEqualTo(last);
            last = volume;
        }

        SoundField.GetVolume(50, 10).Should().BeLessThan(0.001f);
    }

    [Fact]
    public void Pan_FollowsTheSide()
    {
        SoundField.GetPan(new Vector2(20, 0), Vector2.UnitX).Should().BeGreaterThan(0.5f);
        SoundField.GetPan(new Vector2(-20, 0), Vector2.UnitX).Should().BeLessThan(-0.5f);
        SoundField.GetPan(Vector2.Zero, Vector2.UnitX).Should().Be(0);
    }

    [Fact]
    public void Pitch_IsHigherForACarThatComes()
    {
        var offset = new Vector2(0, -30);
        SoundField.GetPitch(offset, new Vector2(0, 30)).Should().BeInRange(0.05f, 0.3f);
        SoundField.GetPitch(offset, new Vector2(0, -30)).Should().BeInRange(-0.3f, -0.05f);
        SoundField.GetPitch(Vector2.Zero, new Vector2(0, 30)).Should().Be(0);
    }

    [Fact]
    public void EngineSpeed_NeverJumps_AndStaysLow()
    {
        var last = SoundField.GetEngineSpeed(0);
        for (var speed = 0f; speed < 30; speed += 0.02f)
        {
            var turns = SoundField.GetEngineSpeed(speed);
            turns.Should().BeInRange(800, 2100);
            MathF.Abs(turns - last).Should().BeLessThan(20);
            last = turns;
        }
    }

    [Fact]
    public void Voices_StayWithTheirCar()
    {
        string[] cars = ["a", "b", "c", "d", "e", "f"];
        var chooser = new VoiceChooser<string>(2);
        chooser.Update(cars);
        chooser.Owners.Should().Equal("a", "b");

        chooser.Update(["c", "b", "a"]);
        chooser.Owners.Should().Equal("a", "b");

        chooser.Update(["c", "b", "d", "e", "a"]);
        chooser.Owners.Should().Equal("c", "b");

        chooser.Update([]);
        chooser.Owners.Should().Equal(null, null);
    }
}
