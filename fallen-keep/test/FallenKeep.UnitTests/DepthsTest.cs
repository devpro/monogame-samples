using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace FallenKeep.UnitTests;

public class DepthsTest
{
    private const float Middle = Depths.Middle;

    private static readonly Castle s_castle = new(Path.Combine(AppContext.BaseDirectory, "Assets"));

    [Fact]
    public void KnightWalksFromTheDoorToTheKeeper()
    {
        var knight = Walk(Depths.Passages[0].Inside.Place, new(Middle, 90), new(Middle, 66), new(Middle, 50), new(Middle, 28), new(Middle, 10), new(Middle, -5));

        knight.Place.Y.Should().BeLessThan(-4);
        Land.GetFloor(knight.Place.X, knight.Place.Y).Should().Be(Depths.Deep);
    }

    [Fact]
    public void KnightWalksFromTheMouthOfTheCaveToTheBroodmother()
    {
        var knight = Walk(
            Depths.Passages[1].Inside.Place, new(Middle - 24, 91), new(Middle - 35, 80), new(Middle - 40, 62), new(Middle - 33, 50), new(Middle - 47, 42), new(Middle - 63, 36),
            new(Middle - 76, 28), new(Middle - 88, 12));

        Vector2.Distance(knight.Place, new(Middle - 88, 12)).Should().BeLessThan(1);
    }

    [Fact]
    public void CryptAndCaveAreTwoPlaces()
    {
        for (var z = 26f; z < 53; z += 0.5f)
        {
            Depths.GetDistance(new(Middle - 11, z)).Should().BePositive($"the wall of the great hall is closed at {z}");
        }

        Depths.IsCave(new(Middle - 40, 62)).Should().BeTrue();
        Depths.IsCave(new(Middle - 12, 0)).Should().BeFalse();
    }

    [Fact]
    public void KnightReachesTheStairBehindTheKeeper()
    {
        var stair = Depths.Passages[2].Inside.Place;

        Vector2.Distance(Walk(new(Middle, -5), new(Middle + 6, -11), stair).Place, stair).Should().BeLessThan(1);
    }

    [Fact]
    public void OnlySpidersLiveInTheCave_AndNoneInTheCrypt()
    {
        var foes = Garrison.Create((_, _) => 0, false).Where(foe => Depths.Contains(foe.Home)).ToList();

        foes.Should().AllSatisfy(foe => (foe.Body.Beast == Beast.Spider).Should().Be(Depths.IsCave(foe.Home), foe.Name));
    }

    [Fact]
    public void KnightReachesTheRoomsBesideTheCorridorAndTheirTreasure()
    {
        var chest = Depths.Chests[0].Place;
        var fire = s_castle.Rests.Single(rest => rest.Name == "The Silent Crypt").Place;

        Vector2.Distance(Walk(new(Middle, 66), new(Middle + 4, 66), chest).Place, chest).Should().BeLessThan(1.4f);
        Vector2.Distance(Walk(new(Middle, 60.8f), new(Middle - 3, 60.8f), fire).Place, fire).Should().BeLessThan(0.6f);
    }

    [Fact]
    public void KnightReachesTheTreasureOfTheCave()
    {
        var chest = Depths.Chests[1].Place;

        Vector2.Distance(Walk(new(Middle - 88, 12), chest).Place, chest).Should().BeLessThan(1.4f);
    }

    [Fact]
    public void KnightReachesTheTwoHiddenTreasures()
    {
        var (ossuary, hollow) = (Depths.Chests[2].Place, Depths.Chests[3].Place);

        Vector2.Distance(Walk(new(Middle, 40), new(Middle + 14, 40), new(Middle + 22.5f, 40), new(Middle + 29, 41.7f), new(Middle + 30, 45), ossuary).Place, ossuary)
            .Should().BeLessThan(1.6f);
        Vector2.Distance(Walk(new(Middle - 42, 64), new(Middle - 58, 71), new(Middle - 74, 72), new(Middle - 84, 85), new(Middle - 80, 96), hollow).Place, hollow)
            .Should().BeLessThan(1.6f);
    }

    [Fact]
    public void KnightWalksFromTheCourtDoorToTheThrone()
    {
        const float throne = Depths.Throne;
        var knight = Walk(Depths.Passages[3].Inside.Place, new(throne, 36), new(throne, 0), new(throne, -15), new(throne, -24));

        knight.Place.Y.Should().BeLessThan(-23);
        Land.GetFloor(knight.Place.X, knight.Place.Y).Should().BeApproximately(Depths.Deep + Depths.DaisHeight, 0.001f);
        Depths.IsThrone(knight.Place).Should().BeTrue();
    }

    [Fact]
    public void NobodyLeavesTheRoomsThroughAWall()
    {
        for (var i = 0; i < 16; i++)
        {
            var way = Knight.ToDirection(i * MathHelper.PiOver4 / 2);
            var knight = Walk(new(Middle - 40, 62), new Vector2(Middle - 40, 62) + (way * 60));

            Depths.GetDistance(knight.Place).Should().BeLessThan(-Knight.Radius + 0.1f);
        }
    }

    [Fact]
    public void EachFoeStandsFreeInTheDepths()
    {
        var foes = Garrison.Create((_, _) => 0, false).Where(foe => Depths.Contains(foe.Home)).ToList();

        foes.Should().HaveCountGreaterThan(5);
        foes.Should().AllSatisfy(foe => s_castle.Obstacles.Contains(foe.Home, Knight.Radius * foe.Body.Size).Should().BeFalse($"{foe.Name} stands at {foe.Home}"));
    }

    [Fact]
    public void DoorsAreFreeOnBothSides()
    {
        foreach (var (name, _, outside, inside) in Depths.Passages)
        {
            s_castle.Obstacles.Contains(outside.Place, Knight.Radius).Should().BeFalse($"the way out of {name}");
            s_castle.Obstacles.Contains(inside.Place, Knight.Radius).Should().BeFalse($"the way into {name}");
            foreach (var (place, heading) in new[] { outside, inside })
            {
                s_castle.Obstacles.Contains(place + (Knight.ToDirection(heading) * Depths.Entry), Knight.Radius).Should().BeFalse($"the first step out of the door of {name}");
            }
        }
    }

    [Fact]
    public void WallsHideWhatIsBesideTheCorridor()
    {
        s_castle.Obstacles.IsHidden(new(Middle + 1, 60), new(Middle - 9, 45)).Should().BeTrue();
        s_castle.Obstacles.IsHidden(new(Middle, 60), new(Middle, 45)).Should().BeFalse();
    }

    [Fact]
    public void CameraStaysUnderTheVault()
    {
        var camera = new FollowCamera(0);
        camera.Turn(0, 1);

        camera.Step(1 / 60f, new Vector3(Middle, Depths.Deep, 66), s_castle.Obstacles);

        camera.Eye.Y.Should().BeLessThan(Depths.GetCeiling(camera.Eye.X, camera.Eye.Z));
    }

    [Fact]
    public void HeadsFitUnderTheRockOfTheCave()
    {
        var random = new Random(2);
        for (var i = 0; i < 12000; i++)
        {
            var place = new Vector2(Middle - 14 - (random.NextSingle() * 87), -6 + (random.NextSingle() * 122));
            if (Depths.GetCaveDistance(place) < -Knight.Radius)
            {
                Depths.GetCaveHeight(place).Should().BeGreaterThan(1.7f, $"at {place}");
            }
        }
    }

    private static Knight Walk(params Vector2[] way)
    {
        var knight = new Knight(way[0], 0, (_, _) => 0);
        foreach (var goal in way.Skip(1))
        {
            for (var i = 0; i < 60 * 15 && Vector2.Distance(goal, knight.Place) > 0.5f; i++)
            {
                knight.Step(1 / 60f, new KnightOrder(Vector2.Normalize(goal - knight.Place), false, false, false), s_castle.Obstacles);
            }
        }

        return knight;
    }
}
