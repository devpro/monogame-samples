using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace PlanetHopper.UnitTests;

public class HeroTest
{
    private static readonly BoundingBox[] s_ground = [new(new Vector3(-50, -1, -5), new Vector3(50, 0, 50))];

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void Jump_IsAsHigh_AtAnyFrameRate(int frameRate)
    {
        MeasureJump(frameRate, 1).Should().BeInRange(2.1f, 2.5f, "a step of 2 m needs one jump");
    }

    [Fact]
    public void ShortPress_GivesASmallJump()
    {
        MeasureJump(60, 0.06f).Should().BeLessThan(MeasureJump(60, 1) * 0.7f);
    }

    [Theory]
    [InlineData(0.08f, true)]
    [InlineData(0.3f, false)]
    public void Jump_IsAccepted_JustAfterTheEdge(float delay, bool isFirstJump)
    {
        var hero = new Hero(new Vector3(0, 0, -4.6f));
        while (hero.IsGrounded)
        {
            hero.Update(new Orders(new Vector2(0, -1), false, false), s_ground, 1 / 120f);
        }

        for (var time = 0f; time < delay; time += 1 / 120f)
        {
            hero.Update(new Orders(new Vector2(0, -1), false, false), s_ground, 1 / 120f);
        }

        hero.Update(new Orders(new Vector2(0, -1), true, true), s_ground, 1 / 120f);
        hero.Update(new Orders(new Vector2(0, -1), false, true), s_ground, 1 / 120f);
        hero.Update(new Orders(new Vector2(0, -1), true, true), s_ground, 1 / 120f);

        hero.HasJumped.Should().Be(isFirstJump, "a late press uses the second jump");
    }

    [Fact]
    public void Jump_IsAccepted_JustBeforeTheGround()
    {
        var hero = new Hero(new Vector3(0, 0, 10));
        hero.Update(new Orders(default, true, true), s_ground, 1 / 60f);
        hero.Update(new Orders(default, false, true), s_ground, 1 / 60f);
        hero.Update(new Orders(default, true, true), s_ground, 1 / 60f);
        while (hero.Velocity.Y > 0 || hero.Position.Y > 0.5f)
        {
            hero.Update(default, s_ground, 1 / 60f);
        }

        hero.Update(new Orders(default, true, true), s_ground, 1 / 60f);
        var hasJumped = false;
        for (var i = 0; i < 8; i++)
        {
            hero.Update(new Orders(default, false, true), s_ground, 1 / 60f);
            hasJumped |= hero.HasJumped;
        }

        hasJumped.Should().BeTrue();
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    public void Glide_TurnsFast(float x, float y)
    {
        var hero = new Hero(new Vector3(0, 0, 40));
        var ahead = new Vector2(0, -1);
        hero.Update(new Orders(ahead, true, true), s_ground, 1 / 60f);
        hero.Update(new Orders(ahead, false, true), s_ground, 1 / 60f);
        hero.Update(new Orders(ahead, true, true), s_ground, 1 / 60f);
        while (!hero.IsGliding)
        {
            hero.Update(new Orders(ahead, false, true), s_ground, 1 / 60f);
        }

        var side = new Vector2(x, y);
        for (var i = 0; i < 12; i++)
        {
            hero.Update(new Orders(side, false, true), s_ground, 1 / 60f);
        }

        hero.IsGliding.Should().BeTrue();
        var speed = new Vector2(hero.Velocity.X, hero.Velocity.Z);
        Vector2.Dot(speed, side).Should().BeGreaterThan(Hero.Speed * 0.8f, "a glide answers in a fifth of a second");
    }

    [Fact]
    public void Glide_TurnsAgainAndAgain_AsThePlayerSeesIt()
    {
        var hero = new Hero(new Vector3(0, 30, 20));
        var camera = new FollowCamera(hero.Position);
        hero.Update(new Orders(default, true, true), [], 1 / 60f);
        hero.Update(new Orders(default, false, true), [], 1 / 60f);
        hero.Update(new Orders(default, true, true), [], 1 / 60f);
        while (!hero.IsGliding)
        {
            hero.Update(new Orders(default, false, true), [], 1 / 60f);
        }

        Vector2[] keys = [new(-1, 0), new(1, 0), new(-1, 1), new(1, 1), new(0, -1), new(0, 1), new(-1, 0), new(1, 0)];
        foreach (var key in keys)
        {
            var wanted = Vector2.Zero;
            for (var i = 0; i < 30; i++)
            {
                wanted = Vector2.Normalize(camera.ToGround(key));
                hero.Update(new Orders(wanted, false, true), [], 1 / 60f);
                camera.Update(hero, Vector2.Zero, [], 1 / 60f);
            }

            hero.IsGliding.Should().BeTrue();
            var speed = new Vector2(hero.Velocity.X, hero.Velocity.Z);
            Vector2.Dot(speed, wanted).Should().BeGreaterThan(Hero.Speed * 0.9f, $"the hero follows {key}");
        }
    }

    [Fact]
    public void Glide_StopsWhenTheKeyIsReleased_AndStartsAgain()
    {
        var hero = new Hero(new Vector3(0, 30, 20));
        hero.Update(new Orders(default, true, true), [], 1 / 60f);
        hero.Update(new Orders(default, false, true), [], 1 / 60f);
        hero.Update(new Orders(default, true, true), [], 1 / 60f);
        while (!hero.IsGliding)
        {
            hero.Update(new Orders(default, false, true), [], 1 / 60f);
        }

        Repeat(15, false);
        hero.IsGliding.Should().BeFalse();
        hero.Velocity.Y.Should().BeLessThan(-8, "the hero drops at once");

        Repeat(5, true);
        hero.IsGliding.Should().BeTrue();

        void Repeat(int count, bool isHeld)
        {
            for (var i = 0; i < count; i++)
            {
                hero.Update(new Orders(default, false, isHeld), [], 1 / 60f);
            }
        }
    }

    [Theory]
    [InlineData(30)]
    [InlineData(144)]
    public void Wind_LiftsAGlide_AndNothingElse(int frameRate)
    {
        Fly(true).Should().BeInRange(17, 19.5f);
        Fly(false).Should().BeLessThan(5);

        float Fly(bool isHeld)
        {
            var hero = new Hero(new Vector3(0, 0, 10));
            for (var i = 0; i < 3 * frameRate; i++)
            {
                var isPressed = i == 0 || i == frameRate / 5;
                hero.Update(new Orders(default, isPressed, isPressed || isHeld), s_ground, 1f / frameRate, Wind.Speed);
            }

            return hero.Position.Y;
        }
    }

    [Fact]
    public void Snow_MakesTheHeroSlide()
    {
        Slide(1).Should().BeLessThan(0.7f);
        Slide(Planet.Get(PlanetKind.Snow).Grip).Should().BeInRange(1.2f, 2.2f, "a tile of 4 m must stay safe");

        static float Slide(float grip)
        {
            var hero = new Hero(new Vector3(-20, 0, 10), 1, grip);
            for (var i = 0; i < 120; i++)
            {
                hero.Update(new Orders(Vector2.UnitX, false, false), s_ground, 1 / 60f);
            }

            var start = hero.Position.X;
            for (var i = 0; i < 120; i++)
            {
                hero.Update(default, s_ground, 1 / 60f);
            }

            return hero.Position.X - start;
        }
    }

    [Fact]
    public void LowGravity_GivesHighJumps()
    {
        var hero = new Hero(new Vector3(0, 0, 10), Planet.Get(PlanetKind.Moon).Gravity);
        var top = 0f;
        for (var i = 0; i < 120; i++)
        {
            hero.Update(new Orders(default, i == 0, true), s_ground, 1 / 60f);
            top = MathF.Max(top, hero.Position.Y);
        }

        top.Should().BeInRange(4.8f, 5.4f);
    }

    [Fact]
    public void Camera_StaysOutOfTheWalls()
    {
        BoundingBox[] solids = [.. s_ground, new(new Vector3(-9, 0, 13), new Vector3(9, 9, 15))];
        var hero = new Hero(new Vector3(0, 0, 10));
        var camera = new FollowCamera(hero.Position);
        for (var i = 0; i < 600; i++)
        {
            camera.Update(hero, new Vector2(0.02f, MathF.Sin(i * 0.05f) * 0.02f), solids, 1 / 60f);
            solids.Should().OnlyContain(solid => solid.Contains(camera.Position) == ContainmentType.Disjoint);
        }
    }

    private static float MeasureJump(int frameRate, float held)
    {
        var hero = new Hero(new Vector3(0, 0, 10));
        var top = 0f;
        for (var i = 0; i < frameRate * 2; i++)
        {
            hero.Update(new Orders(default, i == 0, i < frameRate * held), s_ground, 1f / frameRate);
            top = MathF.Max(top, hero.Position.Y);
        }

        return top;
    }
}
