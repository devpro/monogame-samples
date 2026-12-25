using System.Text.Json;
using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace FallenKeep.UnitTests;

public class TalkTest
{
    [Fact]
    public void WandererPaysForTheWolvesOnce()
    {
        var journey = new Journey(4);
        Ask(journey, Friend.Wanderer, "The wolves");
        journey.Has(Deed.HuntAsked).Should().BeTrue();
        Find(journey, Friend.Wanderer, "The wolves").Value.Should().Be("0 of 5");

        journey.Wolves = 7;
        Ask(journey, Friend.Wanderer, "The wolves are dead");

        journey.Souls.Should().Be(Talk.HuntSouls);
        Talk.GetTopics(Friend.Wanderer, journey).Should().NotContain(topic => topic.Label.StartsWith("The wolves"));
    }

    [Fact]
    public void FlaskIsSoldTwice_AndOnlyForEnoughSouls()
    {
        var journey = new Journey(4);
        Find(journey, Friend.Wanderer, "A flask").IsOpen.Should().BeFalse();

        journey.Gain(1700);
        Ask(journey, Friend.Wanderer, "A flask");
        Ask(journey, Friend.Wanderer, "A flask");

        (journey.Flasks, journey.Souls).Should().Be((2, 0));
        journey.Gain(5000);
        Find(journey, Friend.Wanderer, "A flask").IsOpen.Should().BeFalse();
    }

    [Fact]
    public void SmithNeedsHisHammerForTheBestEdge()
    {
        var journey = new Journey(4);
        journey.Gain(20000);
        Ask(journey, Friend.Smith, "Sharpen the sword");
        Ask(journey, Friend.Smith, "Sharpen the sword");
        Find(journey, Friend.Smith, "Sharpen the sword").IsOpen.Should().BeFalse();

        journey.Do(Deed.HammerFound);
        Ask(journey, Friend.Smith, "Your hammer");
        for (var i = Journey.BladeWithoutHammer; i < Journey.MostBlade; i++)
        {
            Ask(journey, Friend.Smith, "Sharpen the sword");
        }

        Find(journey, Friend.Smith, "Sharpen the sword").IsOpen.Should().BeFalse();
        journey.Build.Damage.Should().BeApproximately(Build.Hero.Damage * 1.6f, 0.01f);
    }

    [Fact]
    public void OathMakesTheStabStronger_AndAllIsKeptInTheFile()
    {
        var journey = new Journey(4) { IsBlackKnightBeaten = true, Wolves = 3 };
        journey.Gain(3000);
        Ask(journey, Friend.Vow, "Your brother rests");
        Ask(journey, Friend.Wanderer, "A bitter root");
        Ask(journey, Friend.Smith, "Sharpen the sword");

        var back = new Journey(4, JsonSerializer.Deserialize<JourneyData>(JsonSerializer.Serialize(journey.ToData())));

        back.Build.Should().Be(journey.Build);
        back.Build.Stab.Should().BeGreaterThan(Build.Hero.Stab);
        back.Build.Drink.Should().Be(Journey.RootDrink);
        back.Wolves.Should().Be(3);
    }

    [Fact]
    public void AnswersFitInThePanel()
    {
        foreach (var journey in GetJourneys())
        {
            foreach (var topic in Enum.GetValues<Friend>().SelectMany(friend => Talk.GetTopics(friend, journey)))
            {
                var lines = topic.Answer.Split('\n');
                lines.Should().HaveCountLessThanOrEqualTo(3, topic.Label);
                lines.Should().OnlyContain(line => line.Length <= 52, topic.Label);
            }
        }
    }

    [Fact]
    public void FriendsStandFree_FarFromTheFoes()
    {
        var foes = Garrison.Create((_, _) => 0, false);
        foreach (var person in People.All)
        {
            Land.CanStep(person.Place, person.Place + new Vector2(0.2f, 0)).Should().BeTrue();
            foes.Min(foe => MathF.Min(Vector2.Distance(foe.Home, person.Place), Vector2.Distance(foe.Home + foe.Beat, person.Place))).Should().BeGreaterThan(12, person.Name);
            People.FindNear(person.Place + new Vector2(1, 1)).Should().Be(person);
        }
    }

    [Fact]
    public void FriendTurnsToTheKnight_AndBackAgain()
    {
        foreach (var person in People.All)
        {
            var knight = person.Place - (Knight.ToDirection(person.Heading) * 2);
            // starts beside the exact opposite, where both ways round are as short
            var heading = person.Heading + 0.1f;
            for (var i = 0; i < 300; i++)
            {
                heading = People.Turn(person, heading, knight, 1 / 60f);
            }

            Vector2.Dot(Knight.ToDirection(heading), Vector2.Normalize(knight - person.Place)).Should().BeGreaterThan(0.99f);
            for (var i = 0; i < 300; i++)
            {
                heading = People.Turn(person, heading, person.Place + new Vector2(20, 0), 1 / 60f);
            }

            Vector2.Dot(Knight.ToDirection(heading), Knight.ToDirection(person.Heading)).Should().BeGreaterThan(0.99f);
        }
    }

    private static IEnumerable<Journey> GetJourneys()
    {
        yield return new Journey(4);
        var asked = new Journey(4);
        Array.ForEach([Deed.HuntAsked, Deed.HammerAsked, Deed.VowAsked, Deed.FirstFlask], asked.Do);
        yield return asked;
        var found = new Journey(4) { Wolves = 9, IsBlackKnightBeaten = true };
        Array.ForEach([Deed.HuntAsked, Deed.HammerFound, Deed.VowAsked, Deed.Root], found.Do);
        found.Gain(123456);
        yield return found;
        var done = new Journey(4);
        Array.ForEach(Enum.GetValues<Deed>(), done.Do);
        yield return done;
    }

    private static Topic Find(Journey journey, Friend friend, string label)
    {
        return Talk.GetTopics(friend, journey).Single(topic => topic.Label == label);
    }

    private static void Ask(Journey journey, Friend friend, string label)
    {
        var topic = Find(journey, friend, label);
        topic.IsOpen.Should().BeTrue();
        topic.Act!();
    }
}
