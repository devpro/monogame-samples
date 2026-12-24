using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class PolygonTest
{
    // is an L, whose inner corner breaks a simple fan of triangles
    private static readonly Vector2[] s_corner = [new(0, 0), new(4, 0), new(4, 1), new(1, 1), new(1, 4), new(0, 4)];

    [Fact]
    public void Triangulate_CoversTheOutline_AndNothingElse()
    {
        SumTriangles(s_corner).Should().BeApproximately(7, 0.001f);
    }

    [Fact]
    public void Triangulate_AcceptsBothDirections()
    {
        SumTriangles([.. s_corner.Reverse()]).Should().BeApproximately(7, 0.001f);
    }

    [Theory]
    [InlineData(0.5f, 3, true)]
    [InlineData(3, 3, false)]
    public void Contains_KnowsTheInnerCorner(float x, float y, bool expected)
    {
        Polygon.Contains(s_corner, new Vector2(x, y)).Should().Be(expected);
    }

    private static float SumTriangles(Vector2[] points)
    {
        return Polygon.Triangulate(points).Chunk(3).Sum(corners => MathF.Abs(Polygon.GetArea([.. corners.Select(i => points[i])])));
    }
}
