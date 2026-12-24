using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class CoachworkTest
{
    /// <summary>
    /// Looks through the side of the bus and of the van, and measures the gap between each panel and the one behind it.
    /// </summary>
    [Theory]
    [InlineData(true, 6)]
    [InlineData(false, 3.1f)]
    public void Panels_StandClearOfEachOther(bool isBus, float half)
    {
        var mesh = isBus ? Coachwork.CreateBus() : Coachwork.CreateVan(Color.White);
        for (var height = 0.5f; height < 2.9f; height += 0.13f)
        {
            // keeps the faces that lie along the side, as pairs of X with their Z
            var lines = mesh.GetOutline(height).Select(line => (From: line.From - new Vector2(Coachwork.Origin.X, Coachwork.Origin.Z), To: line.To - new Vector2(Coachwork.Origin.X, Coachwork.Origin.Z)))
                .Where(line => MathF.Abs(line.From.Y - line.To.Y) < 0.0001f && MathF.Abs(line.From.X - line.To.X) > 0.001f).ToList();
            for (var x = -half + 0.017f; x < half; x += 0.083f)
            {
                var sides = lines.Where(line => MathF.Min(line.From.X, line.To.X) < x && MathF.Max(line.From.X, line.To.X) > x).Select(line => line.From.Y).Where(z => z > 0).Order().ToArray();
                // counts two triangles of the same face once
                sides.Zip(sides.Skip(1), (one, two) => two - one).Should().OnlyContain(gap => gap < 0.0001f || gap > 0.0095f, $"two faces flicker at {x} and {height}");
            }
        }
    }
}
