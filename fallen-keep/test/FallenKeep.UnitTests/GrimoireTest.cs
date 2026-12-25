using System.Text.Json;
using AwesomeAssertions;
using Xunit;

namespace FallenKeep.UnitTests;

public class GrimoireTest
{
    [Fact]
    public void AdviceStopsAfterSomeSeconds()
    {
        var grimoire = new Grimoire();

        var time = 0;
        while (grimoire.Offer(Lesson.Crouch) && time < 100)
        {
            grimoire.Step(1);
            time++;
        }

        time.Should().BeInRange(5, 12);
        grimoire.Offer(Lesson.Parry).Should().BeTrue();
    }

    [Fact]
    public void AdviceThatIsNotOnTheScreenIsNotForgotten()
    {
        var grimoire = new Grimoire();
        grimoire.Offer(Lesson.Crouch);
        grimoire.Step(1);

        grimoire.Step(100);

        grimoire.Offer(Lesson.Crouch).Should().BeTrue();
    }

    [Fact]
    public void WhatIsDoneOnceIsKnown_AlsoInTheNextJourney()
    {
        var journey = new Journey(4);
        journey.Grimoire.Learn(Lesson.Stab);

        var data = JsonSerializer.Deserialize<JourneyData>(JsonSerializer.Serialize(journey.ToData()));

        new Journey(4, data).Grimoire.Offer(Lesson.Stab).Should().BeFalse();
        new Journey(4, data).StartAgain().Grimoire.Offer(Lesson.Stab).Should().BeFalse();
        new Journey(4, data).Grimoire.Offer(Lesson.Lock).Should().BeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EachLessonHasAShortPage(bool hasPad)
    {
        var pages = Grimoire.GetPages(hasPad);

        pages.Select(page => page.Lesson).Should().BeEquivalentTo(Enum.GetValues<Lesson>());
        pages.Should().OnlyContain(page => page.Text.Split('\n').Length <= Grimoire.PageLines && page.Text.Split('\n').All(line => line.Length <= 52));
    }
}
