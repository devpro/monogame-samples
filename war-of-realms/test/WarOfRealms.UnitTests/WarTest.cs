using AwesomeAssertions;
using Xunit;

namespace WarOfRealms.UnitTests;

public class WarTest(ITestOutputHelper output)
{
    private readonly War _war = new(new Random(1), RealmKind.Aldermark);

    /// <summary>
    /// Plays whole wars, to keep the two ways to win useful: nothing is a defeat, and both together are the best plan.
    /// </summary>
    [Fact]
    public void Wars_RewardAGoodPlan()
    {
        var results = Enum.GetValues<Plan>().ToDictionary(plan => plan, plan => PlayWars(plan, Challenge.Fair));

        results[Plan.Nothing].Should().BeLessThan(0.45f);
        results[Plan.Company].Should().BeGreaterThan(results[Plan.Nothing] + 0.1f);
        results[Plan.Both].Should().BeGreaterThan(0.8f);
    }

    /// <summary>
    /// Plays only what the advisor says, because a player who follows it must never be stuck and should win.
    /// </summary>
    [Fact]
    public void Advice_IsAlwaysPossible_AndWinsTheWar()
    {
        RealmKind[] realms = [RealmKind.Aldermark, RealmKind.Skarholm, RealmKind.Solmere];
        var wars = realms.SelectMany(realm => Enumerable.Range(0, 40).Select(seed => (realm, seed))).AsParallel().Select(entry =>
        {
            var war = new War(new Random(entry.seed), entry.realm);
            for (var orders = 0; war.Status == WarStatus.Playing && war.Turn < 60; orders++)
            {
                orders.Should().BeLessThan(5000);
                var advice = Advisor.Get(war);
                var isDone = advice.Kind switch
                {
                    AdviceKind.Attack or AdviceKind.March => war.Move(advice.From, advice.To, advice.Soldiers),
                    AdviceKind.MoveHeroes => war.MoveCompany(advice.To),
                    AdviceKind.Hire => war.Recruit(advice.To),
                    AdviceKind.Build => war.Build(advice.To, advice.Building),
                    _ => true
                };
                isDone.Should().BeTrue($"{advice} is possible");
                if (advice.Kind == AdviceKind.EndTurn)
                {
                    war.EndTurn();
                    while (war.PlayNext())
                    {
                    }
                }
            }

            return war;
        }).ToList();
        output.WriteLine(string.Join(", ", wars.GroupBy(war => war.Status).Select(group => $"{group.Key} {group.Count()}")));

        wars.Count(war => war.Status is WarStatus.StarReturned or WarStatus.HollowFallen).Should().BeGreaterThan(wars.Count * 8 / 10);
    }

    [Fact]
    public void Challenge_ChangesTheWar()
    {
        var (calm, grim) = (PlayWars(Plan.Company, Challenge.Calm), PlayWars(Plan.Company, Challenge.Grim));

        calm.Should().BeGreaterThan(grim + 0.15f);
        PlayWars(Plan.Both, Challenge.Grim).Should().BeGreaterThan(0.4f);
    }

    [Fact]
    public void Move_LeavesOneSoldier_AndTiresTheOthers()
    {
        var (home, next) = (Find("Highgate"), Find("Oakfield"));

        _war.CanMove(home, next, 7).Should().BeFalse("one soldier must stay");
        _war.Move(home, next, 6).Should().BeTrue();

        _war.Provinces[home].Soldiers.Should().Be(1);
        _war.Provinces[next].Soldiers.Should().Be(8);
        _war.Provinces[next].Ready.Should().Be(2);
    }

    [Fact]
    public void Move_NeverAttacksAnAlly()
    {
        _war.CanMove(Find("Highgate"), Find("Suncourt"), 3).Should().BeFalse();
        _war.CanMove(Find("Millbrook"), Find("Crossing"), 1).Should().BeTrue();
    }

    [Fact]
    public void Allies_NeverBlockTheArmiesOfTheirFriends()
    {
        // gives all the land around the player to an ally
        foreach (var name in new[] { "Crossing", "Greycliff", "Redhill" })
        {
            _war.Provinces[Find(name)].Owner = RealmKind.Skarholm;
        }

        var army = Find("Millbrook");
        _war.Provinces[army].Soldiers = 15;

        _war.CanMove(army, Find("Kingsrest"), 10).Should().BeTrue("the army crosses the land of its ally");
        _war.CanMove(army, Find("Crossing"), 10).Should().BeFalse("an ally keeps its regions");
        _war.CanMove(army, Find("Ashgate"), 10).Should().BeFalse("the free town of Kingsrest closes the way");
        while (_war.GetGold(RealmKind.Aldermark) >= War.SoldierCost)
        {
            _war.Recruit(army);
        }

        Advisor.Get(_war).Kind.Should().Be(AdviceKind.Attack);
    }

    [Fact]
    public void Chance_MatchesTheFights()
    {
        var random = new Random(3);
        var wins = Enumerable.Range(0, 20000).Count(_ => Battle.Fight(6, 4, 0.47f, random).Attackers > 0);

        (wins / 20000f).Should().BeApproximately(Battle.GetChance(6, 4, 0.47f), 0.02f);
    }

    [Fact]
    public void Buildings_CostGold_AndGiveOnce()
    {
        var home = Find("Highgate");
        var income = _war.GetIncome(RealmKind.Aldermark);
        _war.Build(home, Building.Fort).Should().BeTrue();

        _war.GetGold(RealmKind.Aldermark).Should().Be(0);
        _war.CanBuild(home, Building.Mill).Should().BeFalse();
        _war.GetIncome(RealmKind.Aldermark).Should().Be(income);
        _war.GetRoundChance(RealmKind.Hollow, home).Should().BeLessThan(new War(new Random(1), RealmKind.Aldermark).GetRoundChance(RealmKind.Hollow, home));
    }

    [Fact]
    public void Star_ReturnsOnlyWithAllTheShards()
    {
        foreach (var province in _war.Provinces)
        {
            // empties the way of the heroes, to look at the shards only
            province.Owner = RealmKind.Aldermark;
        }

        _war.Company.Region = _war.Board.StarWell.Index;
        EndTurn();
        _war.Company.Vigil.Should().Be(0);

        _war.Company.Shards.UnionWith(_war.Board.ShardPlaces.Select(region => region.Index));
        EndTurn();
        _war.Status.Should().Be(WarStatus.Playing);
        EndTurn();
        _war.Status.Should().Be(WarStatus.StarReturned);
    }

    [Fact]
    public void Company_FindsAShard_AndMovesOnceInATurn()
    {
        _war.Company.Region = Find("Crossing");

        _war.MoveCompany(Find("Kingsrest")).Should().BeTrue();

        _war.Company.Shards.Should().Equal(Find("Kingsrest"));
        _war.MoveCompany(Find("Crossing")).Should().BeFalse();
    }

    [Fact]
    public void Guide_AsksForOneOrderAtATime_AndSkipsTheKnownOnes()
    {
        var guide = new Guide();
        guide.Step.Should().Be(GuideStep.PickArmy);
        guide.NoticePick(false);
        _war.Recruit(Find("Highgate"));
        Notice();
        guide.Step.Should().Be(GuideStep.SendArmy);
        _war.Move(Find("Highgate"), Find("Oakfield"), 2);
        Notice();
        guide.Step.Should().Be(GuideStep.PickCompany, "a soldier is already hired");
        _war.MoveCompany(_war.FindCompanyWay()!.Value);
        Notice();
        guide.Step.Should().Be(GuideStep.EndTurn);
        EndTurn();
        Notice();
        guide.Step.Should().Be(GuideStep.Done);

        void Notice()
        {
            foreach (var item in _war.TakeEvents())
            {
                guide.Notice(item, _war.Player);
            }
        }
    }

    [Fact]
    public void Threat_WarnsOfAWeakRegion_OnlyNextToTheHollow()
    {
        var (gate, home) = (Find("Kingsrest"), Find("Highgate"));
        _war.Provinces[gate].Owner = RealmKind.Aldermark;
        _war.Provinces[Find("Ashgate")].Soldiers = 12;

        _war.GetThreat(gate).Should().BeGreaterThan(0.9f);
        _war.GetThreat(home).Should().Be(0);
        _war.Provinces[gate].Soldiers = 30;
        _war.GetThreat(gate).Should().BeLessThan(0.05f);
    }

    [Fact]
    public void Hollow_SleepsFirst()
    {
        for (var turn = 1; turn < War.AwakeningTurn - 1; turn++)
        {
            EndTurn();
            _war.TakeEvents().Should().NotContain(item => item.Realm == RealmKind.Hollow && item.Kind == WarEventKind.Conquest);
        }
    }

    [Fact]
    public void Save_GivesTheSameWarBack_AndIgnoresADamagedFile()
    {
        var folder = Directory.CreateTempSubdirectory("war-of-realms-");
        try
        {
            var path = Path.Combine(folder.FullName, "war.json");
            var save = new WarSave(path);
            save.Load(new Random(1)).Should().BeNull();
            var war = new War(new Random(5), RealmKind.Skarholm, Challenge.Grim);
            var player = new Player(war, Plan.Both, new Random(5));
            for (var turn = 0; turn < 6; turn++)
            {
                player.PlayTurn();
            }

            save.Store(war);
            save.Load(new Random(1))!.GetData().Should().BeEquivalentTo(war.GetData());

            foreach (var text in new[] { "", "{", "{}", "null", File.ReadAllText(path).Replace("\"Soldiers\":", "\"Soldiers\":-", StringComparison.Ordinal) })
            {
                File.WriteAllText(path, text);
                save.Load(new Random(1)).Should().BeNull();
            }
        }
        finally
        {
            folder.Delete(true);
        }
    }

    private int Find(string name)
    {
        return _war.Board.Regions.Single(region => region.Name == name).Index;
    }

    private void EndTurn()
    {
        _war.EndTurn();
        while (_war.PlayNext())
        {
        }
    }

    private float PlayWars(Plan plan, Challenge challenge)
    {
        RealmKind[] realms = [RealmKind.Aldermark, RealmKind.Skarholm, RealmKind.Solmere];
        var wars = realms.SelectMany(realm => Enumerable.Range(0, 60).Select(seed => (realm, seed))).AsParallel().Select(entry =>
        {
            var random = new Random(entry.seed);
            var war = new War(random, entry.realm, challenge);
            var player = new Player(war, plan, random);
            while (war.Status == WarStatus.Playing && war.Turn < 60)
            {
                player.PlayTurn();
            }

            return war;
        }).ToList();
        foreach (var group in wars.GroupBy(war => war.Player).OrderBy(group => group.Key))
        {
            output.WriteLine($"{challenge} {plan} {group.Key}: " + string.Join(", ", group.GroupBy(war => war.Status).OrderBy(part => part.Key)
                .Select(part => $"{part.Key} {part.Count()} (turn {part.Average(war => war.Turn):0})")) + $", company lost {group.Count(war => !war.Company.IsAlive)}");
        }

        return wars.Count(war => war.Status is WarStatus.StarReturned or WarStatus.HollowFallen) / (float)wars.Count;
    }
}
