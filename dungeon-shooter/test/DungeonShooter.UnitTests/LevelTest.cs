using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace DungeonShooter.UnitTests;

public class LevelTest
{
    public static TheoryData<int> Seeds => [.. Enumerable.Range(1, 20)];

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Generate_JoinsEveryRoom_TheKeyAndTheDoor(int seed)
    {
        var level = Level.Generate(new Random(seed));

        var distances = level.MeasureDistances(level.Rooms[0].Center);
        level.Rooms.Should().OnlyContain(room => distances[room.Center.X, room.Center.Y] >= 0);
        level.IsWall(level.Door.First).Should().BeTrue();
        level.IsWall(level.Door.Second).Should().BeTrue();
        var threshold = level.Door.First + level.Door.Side;
        distances[threshold.X, threshold.Y].Should().BePositive("the player walks to the door");
    }

    [Fact]
    public void KeepOut_StopsABodyAtTheWalls()
    {
        var level = Level.Generate(new Random(1));
        var random = new Random(2);
        var position = level.Start;
        for (var i = 0; i < 5000; i++)
        {
            var angle = random.NextSingle() * MathHelper.TwoPi;
            position = level.KeepOut(position + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 0.4f), 0.45f);
            level.IsWall(Level.GetTile(position)).Should().BeFalse();
        }
    }

    [Fact]
    public void CastRay_StopsAtTheWallOfTheRoom()
    {
        var level = Level.Generate(new Random(1));
        var room = level.Rooms[0];
        var tile = Enumerable.Range(room.Top, room.Height).Select(y => new Point(room.Left, y))
            .First(tile => level.IsWall(tile - new Point(1, 0)));

        level.CastRay(Level.GetCenter(tile), new Vector2(-1, 0), 50).Should().BeApproximately(1, 0.001f);
    }
}
