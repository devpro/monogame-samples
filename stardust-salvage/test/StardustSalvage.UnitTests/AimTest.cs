using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace StardustSalvage.UnitTests;

public sealed class AimTest
{
    private const float Elapsed = 1 / 60f;

    [Fact]
    public void FreeAim_TakesOnlyWhatIsInTheMiddleOfTheView()
    {
        var (mission, foe) = CreateFight();
        var eye = GetEye(mission);
        var way = Vector3.Normalize(foe.Center - eye);

        mission.Update(new Orders(Vector2.Zero, IsAiming: true, Look: way, Eye: eye), Elapsed);
        mission.Aimed.Should().Be(foe);
        Vector3.Distance(mission.AimPoint!.Value, foe.Center).Should().BeLessThan(foe.Radius + 0.3f);

        // looks a little to the side, where the help of a plain shot still takes the enemy
        var beside = Vector3.Transform(way, Matrix.CreateRotationY(0.2f));
        mission.Update(new Orders(Vector2.Zero, IsAiming: true, Look: beside, Eye: eye), Elapsed);
        mission.Aimed.Should().NotBe(foe);
        mission.AimPoint.Should().NotBeNull();

        mission.Update(new Orders(Vector2.Zero, Look: beside), Elapsed);
        mission.Aimed.Should().NotBeNull();
        mission.AimPoint.Should().BeNull();
    }

    [Theory]
    [InlineData(0.5f, 0.3f)]
    [InlineData(-0.4f, 0.1f)]
    [InlineData(0.2f, -0.1f)]
    public void FreeShot_GoesToTheMiddleOfTheView(float side, float rise)
    {
        var (mission, _) = CreateFight();
        var eye = GetEye(mission);
        var look = Vector3.Normalize(Vector3.Transform(mission.Hero.Facing, Matrix.CreateRotationY(side)) + new Vector3(0, rise, 0));

        mission.Update(new Orders(Vector2.Zero, IsFiring: true, IsAiming: true, Look: look, Eye: eye), Elapsed);

        var shot = mission.Shots.Find(shot => !shot.IsFoe)!;
        var toPoint = Vector3.Normalize(mission.AimPoint!.Value - shot.Place);
        Vector3.Dot(Vector3.Normalize(shot.Speed), toPoint).Should().BeGreaterThan(0.99f);
    }

    [Fact]
    public void FreeAim_StopsAtTheGround()
    {
        var (mission, _) = CreateFight();
        var look = Vector3.Normalize(mission.Hero.Facing + new Vector3(0, -0.8f, 0));

        mission.Update(new Orders(Vector2.Zero, IsAiming: true, Look: look, Eye: GetEye(mission)), Elapsed);

        var point = mission.AimPoint!.Value;
        MathF.Abs(point.Y - mission.Zone.GetGround(point.X, point.Z)).Should().BeLessThan(0.3f);
    }

    private static Vector3 GetEye(Mission mission)
    {
        return mission.Hero.Center + new Vector3(1.1f, 1, 0) - (mission.Hero.Facing * 4);
    }

    private static (Mission Mission, Foe Foe) CreateFight()
    {
        var profile = new Profile { Chapter = 1, Step = 1 };
        profile.Give(WeaponKind.Sparker);
        var mission = new Mission(1, profile, new Random(1)) { Talk = null };
        var foe = mission.Foes.Where(foe => foe.IsAlive && foe.CanBeAimed).MinBy(foe => Vector3.Distance(foe.Center, mission.Hero.Center))!;
        // stands in front of the enemy, on free ground
        for (var angle = 0f; angle < MathHelper.TwoPi; angle += 0.3f)
        {
            var place = mission.Zone.Drop(foe.Position.X + (MathF.Sin(angle) * 9), foe.Position.Z + (MathF.Cos(angle) * 9), 0.05f);
            if (mission.Zone.IsClear(place + new Vector3(0, 1.8f, 0), foe.Center) && !mission.Zone.IsInside(place + Vector3.Up))
            {
                mission.Hero.Place(place, angle);
                break;
            }
        }

        return (mission, foe);
    }
}
