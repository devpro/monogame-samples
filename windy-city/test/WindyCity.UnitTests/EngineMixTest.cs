using AwesomeAssertions;
using Xunit;

namespace WindyCity.UnitTests;

public class EngineMixTest
{
    [Theory]
    [InlineData(900)]
    [InlineData(1500)]
    [InlineData(4000)]
    [InlineData(7999)]
    [InlineData(8300)]
    public void GetLayers_PlaysBothRecordings_AtTheSpeedOfTheEngine(float speed)
    {
        var (low, high) = EngineMix.GetLayers(speed);
        foreach (var layer in new[] { low, high }.Where(layer => layer.Volume > 0.001f))
        {
            ((layer.Index + 1) * 1000 * MathF.Pow(2, layer.Pitch)).Should().BeApproximately(speed, 1);
        }
    }

    [Fact]
    public void GetLayers_KeepsAnEvenVolume_AndNeverJumps()
    {
        var last = GetVolumes(700);
        for (var speed = 700f; speed < 8600; speed += 10)
        {
            var volumes = GetVolumes(speed);
            volumes.Sum(volume => volume * volume).Should().BeApproximately(1, 0.001f);
            volumes.Should().OnlyContain(volume => volume >= 0 && volume <= 1, "the sound card takes nothing else");
            volumes.Zip(last, (now, before) => MathF.Abs(now - before)).Max().Should().BeLessThan(0.03f);
            last = volumes;
        }
    }

    private static float[] GetVolumes(float speed)
    {
        var volumes = new float[EngineMix.Count];
        var (low, high) = EngineMix.GetLayers(speed);
        (volumes[low.Index], volumes[high.Index]) = (low.Volume, high.Volume);
        return volumes;
    }
}
