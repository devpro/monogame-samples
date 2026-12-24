using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace StardustSalvage.UnitTests;

public sealed class BarrelTest
{
    private const float Elapsed = 1 / 60f;

    public static TheoryData<int> Worlds => [.. Enumerable.Range(0, Chapters.Count)];

    [Theory]
    [MemberData(nameof(Worlds))]
    public void Barrel_IsNeverOnlyScenery(int chapter)
    {
        var zone = Chapters.Create(chapter);

        zone.Props.Should().NotContain(prop => prop.Model.StartsWith("barrel", StringComparison.Ordinal));
        zone.Barrels.Should().NotContain(barrel => zone.Stalls.Exists(stall => Vector3.Distance(stall, barrel) < 6));
    }

    [Theory]
    [MemberData(nameof(Worlds))]
    public void Barrel_Bursts_ByTheHammer_AndHurtsTheHero(int chapter)
    {
        CheckBarrels(chapter, 1.6f, new Orders(Vector2.Zero, IsStrikePressed: true), true);
    }

    [Theory]
    [MemberData(nameof(Worlds))]
    public void Barrel_Bursts_ByAShot_AndSparesAHeroFarAway(int chapter)
    {
        CheckBarrels(chapter, 6.5f, new Orders(Vector2.Zero, IsFiring: true), false);
    }

    private static void CheckBarrels(int chapter, float distance, Orders orders, bool isHurt)
    {
        var count = Chapters.Create(chapter).Barrels.Count;
        for (var i = 0; i < count; i++)
        {
            var profile = new Profile { Chapter = chapter };
            profile.Give(WeaponKind.Sparker);
            profile.Current = profile.Weapons[0];
            var mission = new Mission(chapter, profile, new Random(1)) { Talk = null };
            mission.Foes.Clear();
            // removes what the help of the aim could prefer
            mission.Crates.Clear();
            var barrel = mission.Barrels[i];
            // removes the others, because one barrel sets off the next
            mission.Barrels.RemoveAll(other => other != barrel);
            if (mission.Zone.Water?.Gate is { } gate)
            {
                // lets the water leave, which covers a part of the world before
                mission.Zone.OpenGates.Add(gate);
                mission.Zone.Update(0, []);
            }

            // stands on a free side of the barrel, at about the same height
            var place = Enumerable.Range(0, 16).Select(side => Vector3.Transform(new Vector3(0, 0, distance), Matrix.CreateRotationY(side * MathHelper.PiOver4 / 2)) + barrel.Position)
                .Select(point => point with { Y = mission.Zone.GetFloor(point, 1) })
                .Where(point => MathF.Abs(point.Y - barrel.Position.Y) < 0.8f && mission.Zone.IsClear(point + Vector3.Up, barrel.Center)
                    && !mission.Zone.IsInside(point + new Vector3(0, 0.8f, 0)))
                .Cast<Vector3?>().FirstOrDefault();
            place.Should().NotBeNull($"the barrel at {barrel.Position} can be reached");
            var way = barrel.Position - place!.Value;
            mission.Hero.Place(place.Value, MathF.Atan2(-way.X, -way.Z));
            var isBurst = false;

            for (var step = 0; step < 90 && barrel.IsAlive; step++)
            {
                mission.ClearEvents();
                mission.Update(orders with { Look = Vector3.Normalize(way with { Y = 0 }) }, Elapsed);
                isBurst |= mission.Events.Any(happening => happening.Kind == EventKind.Burst);
            }

            barrel.IsAlive.Should().BeFalse($"the barrel at {barrel.Position} must burst");
            isBurst.Should().BeTrue();
            (mission.Health < profile.MaxHealth).Should().Be(isHurt);
            mission.Health.Should().BeGreaterThan(profile.MaxHealth * 0.6f);
        }
    }
}
