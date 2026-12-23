using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace CometKarts.UnitTests;

public class KartTest
{
    // is a wide circle without hills, so that a kart can turn or go straight for a while
    private static readonly World s_circle = World.All[0] with
    {
        Corners = [.. Enumerable.Range(0, 12).Select(i => new Vector3(MathF.Cos(i * MathF.PI / 6), 0, -MathF.Sin(i * MathF.PI / 6)) * 300)]
    };

    private readonly Track _track = new(s_circle);
    private readonly Kart _kart;

    public KartTest()
    {
        _kart = new Kart(Driver.All[0], _track[0], Kart.GetHeading(_track.GetDirection(0)));
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void Kart_ReachesItsTopSpeed(int frameRate)
    {
        Drive(new Orders(1, 0), 2.2f, frameRate);

        _kart.Speed.Should().BeInRange(Kart.TopSpeed * 0.98f, Kart.TopSpeed * 1.01f);
    }

    [Fact]
    public void Land_SlowsAKart_ButNotDuringABoost()
    {
        _kart.Position = _track[0] + (_track.GetRight(0) * 15);
        Drive(new Orders(1, 0), 1.5f);
        _kart.Speed.Should().BeLessThan(Kart.LandSpeed + 1);

        _kart.Boost(1);
        Drive(new Orders(1, 0), 0.9f);

        _kart.Speed.Should().BeGreaterThan(Kart.TopSpeed);
    }

    [Theory]
    [InlineData(0.4f, 0)]
    [InlineData(0.9f, 0.6f)]
    [InlineData(1.5f, 1.1f)]
    [InlineData(2.4f, 1.8f)]
    public void Drift_GivesABoost_ThatGrowsWithItsTime(float time, float boost)
    {
        Drive(new Orders(1, 0), 2);
        Drive(new Orders(1, 0.9f, true, true), 0.02f);
        _kart.IsAirborne.Should().BeTrue();
        for (var i = 0; i < (0.36f + time) * 60; i++)
        {
            // brings the kart back on the road, which is too short for a long drift
            _kart.Position = _track[0];
            Drive(new Orders(1, 0.5f, false, true), 0.01f);
        }

        _kart.Drift.Should().Be(1);

        Drive(new Orders(1, 0), 0.01f);

        _kart.Drift.Should().Be(0);
        _kart.BoostTime.Should().BeApproximately(boost, 0.03f);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void Hop_IsAsHigh_AtAnyFrameRate(int frameRate)
    {
        var top = 0f;
        for (var i = 0; i < frameRate; i++)
        {
            _kart.Update(new Orders(0, 0, i == 0), _track, 1f / frameRate);
            top = MathF.Max(top, _kart.Height);
        }

        top.Should().BeInRange(0.2f, 0.3f);
        _kart.IsAirborne.Should().BeFalse();
    }

    [Theory]
    [InlineData(0.2f, 0)]
    [InlineData(0.5f, 0)]
    [InlineData(1, 0)]
    [InlineData(1, 0.3f)]
    public void Drift_IsEasyToStartAndToHold(float stick, float delay)
    {
        // plays a real corner like a person: hops, turns a little later, and keeps both down
        var track = new Track(World.All[0]);
        var kart = new Kart(Driver.All[0], track[0], Kart.GetHeading(track.GetDirection(0)));
        kart.Place(track);
        for (var i = 0; i < 120; i++)
        {
            kart.Update(new Orders(1, 0), track, 1 / 60f);
        }

        var time = 0f;
        for (var i = 0; i < 114; i++)
        {
            kart.Update(new Orders(1, i / 60f >= delay ? -stick : 0, i == 0, true), track, 1 / 60f);
            time += kart.Drift != 0 ? 1 / 60f : 0;
        }

        time.Should().BeGreaterThan(1.2f);
    }

    [Fact]
    public void SecondPress_InADrift_GivesTheBoost_AndTheDriftGoesOn()
    {
        Drive(new Orders(1, 0), 2);
        Drive(new Orders(1, 0.5f, true, true), 0.01f);
        for (var i = 0; i < 80; i++)
        {
            // brings the kart back on the road, which is too short for a long drift
            _kart.Position = _track[0];
            Drive(new Orders(1, 0.5f, false, true), 0.01f);
        }

        _kart.DriftLevel.Should().BeGreaterThan(0);
        Drive(new Orders(1, 0.5f, true, true), 0.01f);

        _kart.BoostTime.Should().BeGreaterThan(0.5f);
        _kart.Drift.Should().Be(1);
        _kart.DriftLevel.Should().Be(0);
        _kart.IsAirborne.Should().BeFalse("the press must not hop");
    }

    [Fact]
    public void Hop_LastsAsLong_OnADescent()
    {
        // goes down by a slope of 13 in 100, as the steepest road does
        var track = new Track(s_circle with { Corners = [.. s_circle.Corners.Select((corner, i) => corner with { Y = -20.4f * Math.Min(i, 12 - i) })] });
        var kart = new Kart(Driver.All[0], track[40], Kart.GetHeading(track.GetDirection(40)));
        kart.Place(track);
        for (var i = 0; i < 90; i++)
        {
            kart.Update(new Orders(1, 0), track, 1 / 60f);
        }

        kart.VerticalSpeed.Should().BeLessThan(-2);
        var time = 0f;
        for (var i = 0; i < 90; i++)
        {
            kart.Update(new Orders(1, 0, i == 0), track, 1 / 60f);
            time += kart.IsAirborne ? 1 / 60f : 0;
        }

        time.Should().BeInRange(0.3f, 0.42f, "the kart must not bounce down the hill");
    }

    [Fact]
    public void Hit_MakesTheKartSpin_UnlessItHasAShield()
    {
        _kart.Shield(5);
        _kart.Hit().Should().BeFalse();
        _kart.ShieldTime.Should().Be(0, "a shield stops one blow");

        Drive(default, 1.1f);
        _kart.Hit().Should().BeTrue();
        _kart.Hit().Should().BeFalse("a kart that spins is safe");
        _kart.SpinTime.Should().BeGreaterThan(1);
    }

    private void Drive(Orders orders, float time, int frameRate = 60)
    {
        for (var i = 0; i < time * frameRate; i++)
        {
            _kart.Update(orders, _track, 1f / frameRate);
        }
    }
}
