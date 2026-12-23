using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace QuietVale.UnitTests;

public class ValleyTest
{
    private static readonly Vector2 s_start = new(0, 61);

    private readonly Valley _valley = new();

    public static TheoryData<string> Marks => [.. Landmarks.OfValley.Select(mark => mark.Name)];

    [Theory]
    [MemberData(nameof(Marks))]
    public void Landmark_CanBeReachedFromTheVillage(string name)
    {
        var mark = Landmarks.Get(name);

        var way = Player.FindPath(_valley, s_start, mark.Position, true);

        way.Should().NotBeNull();
        (way!.Count == 0 ? 0 : Vector2.Distance(way[^1], mark.Position)).Should().BeLessThan(mark.Reach + 0.7f);
    }

    [Fact]
    public void Shrines_StandOnTheSquare_AndBeforeTheBoss()
    {
        var shrines = Landmarks.OfValley.Where(mark => mark.Kind == LandmarkKind.Shrine).ToList();

        shrines.Should().HaveCount(2, "more of them would lose their meaning");
        shrines.Should().ContainSingle(shrine => Vector2.Distance(shrine.Position, Valley.Well) < 9);
        shrines.Should().ContainSingle(shrine => Vector2.Distance(shrine.Position, _valley.Gate) < 9 && shrine.Position.Y > _valley.Gate.Y);
    }

    [Fact]
    public void Shrine_StandsApart()
    {
        foreach (var shrine in Landmarks.OfValley.Where(mark => mark.Kind == LandmarkKind.Shrine))
        {
            _valley.Props.Where(prop => prop.Position != shrine.Position && Vector2.Distance(prop.Position, shrine.Position) < prop.Solid + 1.7f)
                .Select(prop => prop.Model).Should().BeEmpty($"nothing touches the {shrine.Name}");
            Landmarks.OfValley.Where(mark => mark != shrine && Vector2.Distance(mark.Position, shrine.Position) < 4)
                .Select(mark => mark.Name).Should().BeEmpty($"the button does one thing near the {shrine.Name}");
        }
    }

    [Fact]
    public void GraveOfLis_IsOneOfTheTen()
    {
        var graves = _valley.Props.Where(prop => prop.Position.Y < Land.RidgeY && prop.Model.Contains("grave")).ToList();

        graves.Should().HaveCount(10, "the Choirmaster asks to count them");
        graves.Min(grave => Vector2.Distance(grave.Position, Landmarks.Get(Landmarks.LisGrave).Position)).Should().BeLessThan(2);
    }

    [Fact]
    public void Gate_ClosesStillgrave()
    {
        Player.FindPath(_valley, s_start, _valley.Arena, false).Should().BeNull();
        Player.FindPath(_valley, s_start, _valley.Arena, true).Should().NotBeNull();
    }

    [Fact]
    public void Path_IsAlwaysFree()
    {
        foreach (var path in _valley.Paths)
        {
            for (var i = 1; i < path.Length; i++)
            {
                for (var amount = 0f; amount <= 1; amount += 0.05f)
                {
                    var place = Vector2.Lerp(path[i - 1], path[i], amount);
                    if (Vector2.Distance(place, Valley.Well) > 4 && Landmarks.OfValley.All(mark => Vector2.Distance(mark.Position, place) > 3))
                    {
                        _valley.IsFree(place, 0.45f).Should().BeTrue($"nothing stands on the path at {place}");
                    }
                }
            }
        }
    }

    [Fact]
    public void Ground_HasNoStep_WhereOneCanWalk()
    {
        for (var x = -Land.HalfWidth; x < Land.HalfWidth; x += 1.7f)
        {
            for (var y = Land.North; y < Land.South; y += 1.7f)
            {
                var place = new Vector2(x, y);
                if (_valley.IsOpen(place, true) && _valley.IsOpen(place + new Vector2(0.5f, 0), true))
                {
                    var step = MathF.Abs(_valley.GetHeight(place) - _valley.GetHeight(place + new Vector2(0.5f, 0)));
                    step.Should().BeLessThan(0.8f, $"the slope is soft at {place}");
                    _valley.GetHeight(place).Should().BeGreaterThan(Land.WaterLevel - 0.35f, $"nobody walks under water at {place}");
                }
            }
        }
    }
}
