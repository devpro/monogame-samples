using AwesomeAssertions;
using Microsoft.Xna.Framework;
using SampleKit.Models;
using Xunit;

namespace FallenKeep.UnitTests;

public class RuinsTest
{
    private static readonly string s_assets = Path.Combine(AppContext.BaseDirectory, "Assets");
    private static readonly Castle s_castle = new(s_assets);

    [Fact]
    public void PathGoesUnderTheAqueduct()
    {
        for (var z = Ruins.AqueductZ + 8; z > Ruins.AqueductZ - 8; z -= 0.2f)
        {
            s_castle.Obstacles.Contains(new Vector2(Land.GetPath(z), z), Knight.Radius + 0.15f).Should().BeFalse($"the path must be free at {z}");
        }
    }

    [Fact]
    public void KnightWalksThroughTheGateToTheCrypt_AndStopsThere()
    {
        var place = Walk(Ruins.Graveyard - new Vector2(17, 0), Vector2.UnitX, 40);

        place.X.Should().BeInRange(Ruins.Graveyard.X + 5, Ruins.Graveyard.X + 9.5f);
    }

    [Fact]
    public void KnightCannotEnterThePiersOrTheTower()
    {
        s_castle.Obstacles.Contains(Ruins.Watchtower + new Vector2(5, 0), 1.5f).Should().BeTrue();
        s_castle.Obstacles.Contains(new Vector2(Land.GetPath(Ruins.AqueductZ) - 4f, Ruins.AqueductZ), 1.8f).Should().BeTrue();
    }

    [Fact]
    public void EachSiteIsReachedFromThePath()
    {
        foreach (var (middle, radius) in Ruins.Sites)
        {
            var z = middle.Y + 8;
            var start = new Vector2(Land.GetPath(z), z);
            var place = Walk(start, Vector2.Normalize(middle - start), 60);

            Vector2.Distance(place, middle).Should().BeLessThan(radius + 1.5f, $"the ruin at {middle} is not behind a cliff");
        }
    }

    [Theory]
    [InlineData("Stelae/stelae_knight.glb")]
    [InlineData("BlackKnight/black_knight.glb")]
    [InlineData("Hollow/hollow_warrior.glb")]
    [InlineData("Knight/knight.glb")]
    public void FoesKnowTheMovesThatTheyMake(string file)
    {
        var model = GltfModel.Load(Path.Combine(s_assets, file));

        foreach (var clip in new[]
        {
            "Idle", "Ready", "Walk", "WalkCalm", "Run", "Jog", "Sprint", "SprintCalm", "SlashA", "SlashARest", "SlashB", "SlashBRest", "SlashC", "Heavy", "Thrust", "Hurt", "Death",
            "Broken", "Stabbed", "StabbedFall", "Pierced", "PiercedFall"
        })
        {
            model.GetClip(clip).Channels.Should().NotBeEmpty();
        }

        model.Parts[0].Skin!.Joints.Length.Should().BeLessThanOrEqualTo(60, "the shader has room for 60 bones");
    }

    private static Vector2 Walk(Vector2 place, Vector2 way, float length)
    {
        const float step = 0.08f;
        for (var walked = 0f; walked < length; walked += step)
        {
            var next = s_castle.Obstacles.PushOut(place + (way * step), Knight.Radius);
            if (Land.CanStep(place, next))
            {
                place = next;
            }
        }

        return place;
    }
}
