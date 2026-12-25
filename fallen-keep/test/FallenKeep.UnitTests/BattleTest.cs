using AwesomeAssertions;
using Microsoft.Xna.Framework;
using SampleKit.Models;
using Xunit;

namespace FallenKeep.UnitTests;

public class BattleTest
{
    private const float Frame = 1 / 60f;

    private static readonly Vector2 s_court = new(0, -62);
    private static readonly KnightOrder s_nothing = default;
    private static readonly KnightOrder s_strike = new(Vector2.Zero, false, true, false);
    private static readonly KnightOrder s_heavy = new KnightOrder(Vector2.Zero, false, false, false) { IsHeavy = true };
    private static readonly Travels s_travels = new(GltfModel.Load(Path.Combine(AppContext.BaseDirectory, "Assets/Knight/knight.glb")));

    private readonly Battle _battle = new(new Obstacles(), new Random(3));

    [Fact]
    public void QuickStrikeHurtsOnceAndHeavyStrikeHurtsMore()
    {
        var quick = StrikeADummy(s_strike);
        var heavy = StrikeADummy(s_heavy);

        quick.Should().Be(24);
        heavy.Should().BeApproximately(24 * 2.3f, 0.01f);
    }

    [Fact]
    public void FoeBehindTheKnightIsNotHit()
    {
        var foe = Start(new Vector2(0, -1.4f), sight: 0);

        // turns away first, because a strike without a direction helps itself to a foe ahead
        Step(new KnightOrder(Vector2.UnitY, false, true, false), 1);

        foe.Body.HealthShare.Should().Be(1);
    }

    [Fact]
    public void FoeComesAndHurtsAKnightWhoDoesNothing()
    {
        Start(new Vector2(0, 8));

        Step(s_nothing, 8);

        _battle.Player.HealthShare.Should().BeLessThan(1);
    }

    [Fact]
    public void KnightWhoStandsStillFalls_AndTheFoeGoesHome()
    {
        var foe = Start(new Vector2(0, 8));

        Step(s_nothing, 60);

        _battle.Player.IsDead.Should().BeTrue();
        _battle.IsFighting.Should().BeFalse();
        Vector2.Distance(foe.Body.Place, foe.Home).Should().BeLessThan(1.5f);
    }

    [Fact]
    public void KnightWhoStrikesBeatsASoldier_ButNotTheGuardianWithoutCare()
    {
        Fight(Build.Soldier).Should().BeTrue();
        Fight(Build.Guardian).Should().BeFalse();
        Fight(Build.Queen).Should().BeFalse();

        bool Fight(Build build)
        {
            var foe = new Foe("Test", build, s_court + new Vector2(0, 6), MathHelper.Pi, 13, 24, s_travels.Get);
            var player = new Knight(s_court, 0, s_travels.Get);
            _battle.Start(player, [foe]);
            for (var i = 0; i < 60 * 90 && !player.IsDead && !foe.Body.IsDead; i++)
            {
                // walks to the foe and strikes all the time, as a player does who does not know the game
                var way = foe.Body.Place - player.Place;
                _battle.Step(Frame, new KnightOrder(way.Length() > 1.8f ? Vector2.Normalize(way) : Vector2.Zero, false, way.Length() < 2.2f && i % 20 == 0, false));
            }

            return !player.IsDead;
        }
    }

    [Fact]
    public void QueenCallsHerKnightsAtHalfOfHerLife_AndTheyFallWithHer()
    {
        var queen = Start(new Vector2(0, 9), build: Build.Queen, heading: MathHelper.Pi);
        var sentinel = CreateFoe(new Vector2(12, 9), 0, Build.Sentinel);
        _battle.Foes.Add(sentinel);
        Step(s_nothing, 0.5f);
        sentinel.IsAwake.Should().BeFalse("she has not called yet");

        queen.Body.TakeBlow(new Blow(-1, Build.Queen.Health * 0.6f, 2, false));
        Step(s_nothing, 3);
        sentinel.IsAwake.Should().BeTrue();

        queen.Body.TakeBlow(new Blow(-2, Build.Queen.Health, 2, false));
        Step(s_nothing, 0.2f);
        sentinel.Body.IsDead.Should().BeTrue();
    }

    [Fact]
    public void QueenStrikesWithEachOfHerMoves()
    {
        var clips = new HashSet<string>();
        for (var seed = 1; seed < 7; seed++)
        {
            var battle = new Battle(new Obstacles(), new Random(seed));
            var queen = CreateFoe(new Vector2(0, 7), 13, Build.Queen, MathHelper.Pi);
            battle.Start(new Knight(s_court, 0, s_travels.Get), [queen]);
            for (var i = 0; i < 60 * 20 && !battle.Player.IsDead; i++)
            {
                battle.Step(Frame, s_nothing);
                if (queen.Body.Blow is not null)
                {
                    clips.Add(queen.Body.Clip);
                }
            }
        }

        clips.Should().BeEquivalentTo("SweepA", "SweepB", "Spin", "Thrust");
    }

    [Fact]
    public void RollPassesThroughABlow()
    {
        var knight = new Knight(s_court, 0, s_travels.Get);
        knight.Step(Frame, new KnightOrder(Vector2.UnitY, false, false, true), new Obstacles());
        for (var i = 0; i < 12; i++)
        {
            knight.Step(Frame, s_nothing, new Obstacles());
        }

        knight.TakeBlow(new Blow(1, 30, 2, false)).Should().BeFalse();
        knight.HealthShare.Should().Be(1);
    }

    [Fact]
    public void FoeGivesTimeToRollAwayFromEachFirstStrike()
    {
        var foe = Start(new Vector2(0, 1.6f));
        var warnings = new List<float>();
        var (raised, isCounted) = (0f, false);
        for (var i = 0; i < 60 * 12 && !_battle.Player.IsDead; i++)
        {
            _battle.Step(Frame, s_nothing);
            (raised, isCounted) = foe.Body.IsStriking ? (raised + Frame, isCounted) : (0, false);
            if (foe.Body.Blow is not null && !isCounted)
            {
                warnings.Add(raised);
                isCounted = true;
            }
        }

        warnings.Should().NotBeEmpty();
        warnings.Min().Should().BeGreaterThan(0.35f, "a player needs about a third of a second to answer");
    }

    [Fact]
    public void OnlyOneFoeStrikesAtATime()
    {
        Start(new Vector2(0, 1.8f));
        _battle.Foes.Add(CreateFoe(new Vector2(1.8f, 0), 13));
        _battle.Foes.Add(CreateFoe(new Vector2(-1.8f, 0), 13));
        for (var i = 0; i < 60 * 20 && !_battle.Player.IsDead; i++)
        {
            _battle.Step(Frame, s_nothing);
            _battle.Foes.Count(foe => foe.Body.Blow is not null).Should().BeLessThanOrEqualTo(1);
        }
    }

    [Fact]
    public void StaminaRunsOutAndComesBack()
    {
        var knight = new Knight(s_court, 0, s_travels.Get);
        for (var i = 0; i < 60 * 6; i++)
        {
            knight.Step(Frame, s_heavy, new Obstacles());
        }

        knight.StaminaShare.Should().BeLessThan(0.6f);
        for (var i = 0; i < 60 * 4; i++)
        {
            knight.Step(Frame, s_nothing, new Obstacles());
        }

        knight.StaminaShare.Should().Be(1);
    }

    [Fact]
    public void RunCostsNothingWithoutAFoe()
    {
        var knight = new Knight(s_court, 0, s_travels.Get);
        for (var i = 0; i < 120; i++)
        {
            knight.Step(Frame, new KnightOrder(i < 60 ? Vector2.UnitX : -Vector2.UnitX, true, false, false), new Obstacles());
        }

        knight.StaminaShare.Should().Be(1);
    }

    [Fact]
    public void DrinkHealsAndIsCounted()
    {
        var knight = new Knight(s_court, 0, s_travels.Get);
        knight.TakeBlow(new Blow(1, 60, 2, false));
        for (var i = 0; i < 60; i++)
        {
            knight.Step(Frame, s_nothing, new Obstacles());
        }

        knight.Step(Frame, new KnightOrder(Vector2.Zero, false, false, false) { IsDrinking = true }, new Obstacles());
        for (var i = 0; i < 90; i++)
        {
            knight.Step(Frame, s_nothing, new Obstacles());
        }

        knight.HealthShare.Should().BeApproximately(0.95f, 0.001f);
        knight.Drinks.Should().Be(Knight.MostDrinks - 1);
    }

    [Fact]
    public void LockFindsTheFoeInTheMiddleOfTheView()
    {
        Start(new Vector2(0, 9), sight: 0);
        var side = CreateFoe(new Vector2(7, 5), 0);
        _battle.Foes.Add(side);

        _battle.SwitchLock(Vector2.Normalize(new Vector2(7, 5)));
        _battle.Target.Should().Be(side);

        _battle.SwitchLock(Vector2.UnitY);
        _battle.Target.Should().BeNull();
    }

    [Fact]
    public void PostsOfTheGarrisonAreFree()
    {
        var assets = Path.Combine(AppContext.BaseDirectory, "Assets");
        var castle = new Castle(assets);
        _ = new Scenery(castle, assets, new Random(11));

        foreach (var foe in Garrison.Create(s_travels.Get, false))
        {
            castle.Obstacles.Contains(foe.Home, Knight.Radius * foe.Body.Size).Should().BeFalse($"{foe.Name} at {foe.Home} needs a free place");
            castle.Rests.Min(rest => Vector2.Distance(rest.Place, foe.Home)).Should().BeGreaterThan(14, "a rest must be safe");
        }

        Garrison.Create(s_travels.Get, true, true).Should().NotContain(foe => foe.IsGuardian || foe.IsBlackKnight);
    }

    [Fact]
    public void ParryInTimeOpensTheFoe_AndTheStabBeatsHim()
    {
        var foe = Start(new Vector2(0, 1.6f));
        var isStabSent = false;
        for (var i = 0; i < 60 * 15 && !foe.Body.IsDead; i++)
        {
            // answers a little before the blade comes, as a player learns to do
            var isComing = foe.Body is { IsStriking: true, Blow: null, Rate: < 0.5f } && IsAboutToHit(foe.Body);
            var isOpen = foe.Body.IsOpen && _battle.Opening == foe;
            _battle.Step(Frame, new KnightOrder(Vector2.Zero, false, isOpen && !isStabSent, false) { IsParrying = isComing && !_battle.Player.IsBusy });
            isStabSent |= isOpen;
        }

        foe.Body.IsDead.Should().BeTrue();
        _battle.Souls.Should().Be(Build.Soldier.Souls);
        _battle.Player.HealthShare.Should().Be(1);
    }

    [Fact]
    public void ParryTooEarlyDoesNotHelp()
    {
        var knight = new Knight(s_court, 0, s_travels.Get);
        knight.Step(Frame, new KnightOrder(Vector2.Zero, false, false, false) { IsParrying = true }, new Obstacles());
        for (var i = 0; i < 6; i++)
        {
            knight.Step(Frame, s_nothing, new Obstacles());
        }

        knight.IsParrying.Should().BeTrue();
        for (var i = 0; i < 18; i++)
        {
            knight.Step(Frame, s_nothing, new Obstacles());
        }

        knight.IsParrying.Should().BeFalse();
        knight.IsBusy.Should().BeTrue("a miss has its price");
        knight.TakeBlow(new Blow(1, 16, 2, false)).Should().BeTrue();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StrikeFromBehindBeatsASoldier_ButNotTheGuardian(bool isGuardian)
    {
        var foe = new Foe("Test", isGuardian ? Build.Guardian : Build.Soldier, s_court + new Vector2(0, 1.4f), 0, 0, 24, s_travels.Get);
        _battle.Start(new Knight(s_court, 0, s_travels.Get), [foe]);

        Step(s_strike, 0.8f);

        foe.Body.IsDead.Should().Be(!isGuardian);
    }

    [Theory]
    [InlineData(0.4f, false, true)]
    [InlineData(1, false, true)]
    [InlineData(1, true, false)]
    public void KnightComesCloseFromBehind_UnlessHeRuns(float strength, bool isRunning, bool isStabbed)
    {
        var foe = new Foe("Test", Build.Soldier, s_court + new Vector2(0, 7), 0, 13, 24, s_travels.Get);
        _battle.Start(new Knight(s_court, 0, s_travels.Get), [foe]);
        for (var i = 0; i < 60 * 8 && !foe.Body.IsDead && !_battle.Player.IsStriking; i++)
        {
            // strikes when the help on the screen says so, or when it is too late
            var isClose = _battle.Opening == foe || Vector2.Distance(foe.Body.Place, _battle.Player.Place) < 1.2f;
            _battle.Step(Frame, new KnightOrder(new Vector2(0, strength), isRunning, isClose, false));
        }

        _battle.Player.IsStabbing.Should().Be(isStabbed);
    }

    [Fact]
    public void FarFoeWhoKnowsNothingIsLocked()
    {
        var foe = Start(new Vector2(0, 45));

        _battle.SwitchLock(Vector2.UnitY);
        Step(s_nothing, 1);

        _battle.Target.Should().Be(foe);
        foe.IsAwake.Should().BeFalse();
    }

    [Fact]
    public void LockGoesToTheNextFoeOnTheSideOfThePlayer()
    {
        var middle = Start(new Vector2(0, 8));
        // the view looks to the south, so its right side is the west
        var (right, farRight, left) = (CreateFoe(new Vector2(-4, 8), 13), CreateFoe(new Vector2(-9, 7), 13), CreateFoe(new Vector2(4, 8), 13));
        _battle.Foes.AddRange([right, farRight, left]);
        _battle.SwitchLock(Vector2.UnitY);
        _battle.Target.Should().Be(middle);

        _battle.MoveLock(1);
        _battle.Target.Should().Be(right);
        _battle.MoveLock(1);
        _battle.Target.Should().Be(farRight);
        _battle.MoveLock(1);
        _battle.Target.Should().Be(farRight, "nobody stands farther on that side");
        _battle.MoveLock(-1);
        _battle.MoveLock(-1);
        _battle.MoveLock(-1);
        _battle.Target.Should().Be(left);
    }

    [Fact]
    public void MostFoesFaceTheOneWhoComes()
    {
        // comes down the path and the corridor of the crypt, but goes another way in the cave and in the graveyard
        var foes = Garrison.Create(s_travels.Get, false).Where(foe => !foe.IsBlackKnight && !foe.IsBeast && !Depths.IsCave(foe.Home)).ToList();

        var backs = foes.Count(foe => Vector2.Dot(Knight.ToDirection(foe.Body.Heading), Vector2.UnitY) < 0.2f);

        backs.Should().BeInRange(1, foes.Count / 5, "a few backs are left for a knight who crouches");
    }

    [Fact]
    public void GuardWalksHisBeatAndComesBack()
    {
        var beat = new Vector2(0, -6);
        var foe = new Foe("Guard", Build.Soldier, s_court + new Vector2(0, 30), 0, 13, 24, s_travels.Get) { Beat = beat };
        _battle.Start(new Knight(s_court - new Vector2(0, 20), 0, s_travels.Get), [foe]);

        var farthest = 0f;
        for (var i = 0; i < 60 * 20; i++)
        {
            Step(s_nothing, 1);
            farthest = MathF.Max(farthest, Vector2.Distance(foe.Body.Place, foe.Home));
        }

        farthest.Should().BeInRange(4.5f, 6.5f);
        foe.IsAwake.Should().BeFalse();
    }

    [Fact]
    public void WolfThatWakesCallsThePack()
    {
        var near = Start(new Vector2(0, 6), build: Build.Wolf);
        // looks away, and is too far to see
        var far = new Foe("Wolf", Build.Wolf, s_court + new Vector2(0, 17), 0, 13, 24, (_, _) => 0);
        _battle.Foes.Add(far);

        Step(s_nothing, 0.2f);

        near.IsAwake.Should().BeTrue();
        far.IsAwake.Should().BeTrue();
        _battle.Foes.Should().OnlyContain(foe => foe.IsBeast);
    }

    [Theory]
    [InlineData(Beast.Wolf)]
    [InlineData(Beast.Spider)]
    public void AnimalBitesAndLeaps_ButIsNeverStabbed(Beast beast)
    {
        var foe = Start(new Vector2(0, 7), build: beast == Beast.Wolf ? Build.Wolf : Build.Spider);
        var clips = new HashSet<string>();
        for (var i = 0; i < 60 * 25 && !_battle.Player.IsDead; i++)
        {
            Step(s_nothing, 1);
            clips.Add(foe.Body.Clip);
            _battle.Opening.Should().BeNull();
        }

        _battle.Player.Health.Should().BeLessThan(100);
        clips.Should().Contain("Bite").And.Contain("Pounce").And.NotContain(["SlashA", "Heavy", "Thrust"]);
    }

    [Fact]
    public void ShieldStopsAQuickStrike_ButAHeavyOneOpensTheFoe()
    {
        var foe = Start(new Vector2(0, 1.6f), sight: 0, Build.Northman);

        Step(new KnightOrder(Vector2.Zero, false, true, false), 0.3f);
        foe.Body.Health.Should().Be(foe.Body.MostHealth);
        _battle.Player.IsStriking.Should().BeTrue();

        foe = Start(new Vector2(0, 1.6f), sight: 0, Build.Northman);
        Step(new KnightOrder(Vector2.Zero, false, false, false) { IsHeavy = true }, 0.7f);
        foe.Body.IsOpen.Should().BeTrue();
        foe.Body.Health.Should().BeLessThan(foe.Body.MostHealth);
    }

    [Fact]
    public void ShieldDoesNotHelpFromBehind()
    {
        // stands a little too far for a stab
        var foe = Start(new Vector2(0, 2.1f), sight: 0, Build.Northman, 0);

        Step(new KnightOrder(Vector2.Zero, false, true, false), 0.4f);

        foe.Body.Health.Should().BeLessThan(foe.Body.MostHealth);
    }

    [Fact]
    public void WerewolfRoars_ThenUsesHisClawsAndLeaps()
    {
        var foe = Start(new Vector2(0, 9), build: Build.Werewolf);
        var clips = new HashSet<string>();
        for (var i = 0; i < 60 * 60; i++)
        {
            Step(s_nothing, Frame);
            clips.Add(foe.Body.Clip);
            _battle.Opening.Should().BeNull();
            if (_battle.Player.IsDead)
            {
                foe = Start(new Vector2(0, 5.8f), build: Build.Werewolf);
            }
        }

        clips.Should().Contain(["Roar", "ClawA", "ClawB", "Slam", "Pounce"]).And.NotContain(["SlashA", "Heavy", "Thrust", "Bite"]);
    }

    [Fact]
    public void FallenFoeIsReportedOnce()
    {
        var foe = Start(new Vector2(0, 1.5f), sight: 0, Build.Spider with { Health = 20 });
        var count = 0;
        for (var i = 0; i < 60 * 8; i++)
        {
            Step(new KnightOrder(Vector2.Zero, false, i % 40 == 0, false), Frame);
            count += _battle.Fallen.Count(fallen => fallen == foe);
        }

        count.Should().Be(1);
    }

    [Fact]
    public void SquireStepsBackAfterHisStrike()
    {
        var foe = Start(new Vector2(0, 1.8f), build: Build.Squire);
        var farthest = 0f;
        for (var i = 0; i < 60 * 8; i++)
        {
            Step(s_nothing, 1);
            farthest = foe.Body.IsBusy ? farthest : MathF.Max(farthest, Vector2.Distance(foe.Body.Place, _battle.Player.Place));
        }

        _battle.Player.Health.Should().BeLessThan(100);
        farthest.Should().BeGreaterThan(2.6f);
    }

    [Fact]
    public void FoeBehindAWallIsNotLockedAndDoesNotSee()
    {
        var obstacles = new Obstacles();
        obstacles.AddWall(-6, s_court.Y + 3, 6, s_court.Y + 4);
        var battle = new Battle(obstacles, new Random(3));
        var foe = CreateFoe(new Vector2(0, 8), 13);
        battle.Start(new Knight(s_court, 0, s_travels.Get), [foe]);

        battle.SwitchLock(Vector2.UnitY);
        battle.Step(Frame, s_nothing);

        battle.Target.Should().BeNull();
        foe.IsAwake.Should().BeFalse();
    }

    [Fact]
    public void StabFromBehindHoldsBothBodies_AndNobodyElseStrikes()
    {
        var foe = new Foe("Test", Build.Soldier, s_court + new Vector2(0.4f, 1.3f), 0, 13, 24, s_travels.Get);
        var other = new Foe("Other", Build.Soldier, s_court + new Vector2(-1.4f, 0), MathHelper.PiOver2, 13, 24, s_travels.Get);
        _battle.Start(new Knight(s_court, 0, s_travels.Get), [foe, other]);
        _battle.Step(Frame, s_nothing);

        _battle.Step(Frame, s_strike);
        Step(s_nothing, 0.35f);

        _battle.Player.IsStabbing.Should().BeTrue();
        foe.Body.IsDead.Should().BeFalse("the blade is not there yet");
        Step(s_nothing, 0.3f);
        foe.Body.IsDead.Should().BeTrue();
        foe.Body.Clip.Should().Be("StabbedFall");
        Vector2.Distance(_battle.Player.Place, foe.Body.Place).Should().BeApproximately(1.19f, 0.05f);
        for (var i = 0; i < 60 && _battle.Player.IsStabbing; i++)
        {
            _battle.Step(Frame, s_nothing);
            other.Body.IsStriking.Should().BeFalse();
        }

        _battle.Player.HealthShare.Should().Be(1);
    }

    [Fact]
    public void CrouchedKnightIsNotHeard_ButSeenFromTheFront()
    {
        Sneak(0, false).Should().BeFalse();
        Sneak(0, true).Should().BeFalse("speed costs stamina, not silence");
        Sneak(MathHelper.Pi, false).Should().BeTrue();

        bool Sneak(float heading, bool isRunning)
        {
            var foe = new Foe("Test", Build.Soldier, s_court + new Vector2(0, 5), heading, 13, 24, s_travels.Get);
            _battle.Start(new Knight(s_court, 0, s_travels.Get), [foe]);
            _battle.Step(Frame, new KnightOrder(Vector2.Zero, false, false, false) { IsCrouching = true });
            for (var i = 0; i < 60 * 6; i++)
            {
                // stops at the length of an arm, because a push would wake anyone
                var isClose = Vector2.Distance(foe.Body.Place, _battle.Player.Place) < 1.3f;
                _battle.Step(Frame, new KnightOrder(isClose ? Vector2.Zero : Vector2.UnitY, isRunning, false, false));
            }

            return foe.IsAwake;
        }
    }

    [Fact]
    public void FastCrouchCostsStaminaOnlyNearAFoe()
    {
        Rush(new Vector2(0, 10)).Should().BeLessThan(1);
        Rush(new Vector2(0, 40)).Should().Be(1);

        float Rush(Vector2 way)
        {
            Start(way, sight: 0);
            _battle.Step(Frame, new KnightOrder(Vector2.Zero, false, false, false) { IsCrouching = true });
            for (var i = 0; i < 60; i++)
            {
                _battle.Step(Frame, new KnightOrder(Vector2.UnitY, true, false, false));
            }

            _battle.Player.IsCrouched.Should().BeTrue();
            Vector2.Distance(_battle.Player.Place, s_court).Should().BeGreaterThan(3);
            return _battle.Player.StaminaShare;
        }
    }

    [Fact]
    public void KnightStandsUpForAStrikeOrARoll()
    {
        IsCrouchedAfter(s_nothing).Should().BeTrue();
        IsCrouchedAfter(new KnightOrder(Vector2.UnitY, false, false, false)).Should().BeTrue();
        IsCrouchedAfter(new KnightOrder(Vector2.UnitY, false, false, true)).Should().BeFalse();
        IsCrouchedAfter(s_strike).Should().BeFalse();
        IsCrouchedAfter(new KnightOrder(Vector2.Zero, false, false, false) { IsCrouching = true }).Should().BeFalse();

        static bool IsCrouchedAfter(KnightOrder order)
        {
            var knight = new Knight(s_court, 0, s_travels.Get);
            knight.Step(Frame, new KnightOrder(Vector2.Zero, false, false, false) { IsCrouching = true }, new Obstacles());
            knight.Step(Frame, order, new Obstacles());
            return knight.IsCrouched;
        }
    }

    // tells that the foe has raised his sword for almost as long as he does
    private static bool IsAboutToHit(Knight foe)
    {
        var (from, length) = foe.Clip switch { "SlashA" => (0.17f, 0.43f), "SlashB" => (0.16f, 0.53f), "SlashC" => (0.10f, 1.5f), "Heavy" => (0.38f, 1.4f), _ => (0.23f, 1.25f) };
        return foe.ActShare * length > from - 0.07f;
    }

    private static Foe CreateFoe(Vector2 way, float sight, Build? build = null, float? heading = null)
    {
        return new Foe("Test", build ?? Build.Soldier, s_court + way, heading ?? MathF.Atan2(-way.X, -way.Y), sight, 24, s_travels.Get);
    }

    private float StrikeADummy(KnightOrder order)
    {
        var foe = Start(new Vector2(0, 1.7f), sight: 0);
        var before = foe.Body.Health;
        _battle.Step(Frame, order);
        Step(s_nothing, 0.75f);
        return before - foe.Body.Health;
    }

    private Foe Start(Vector2 way, float sight = 13, Build? build = null, float? heading = null)
    {
        var foe = CreateFoe(way, sight, build, heading);
        _battle.Start(new Knight(s_court, 0, s_travels.Get), [foe]);
        return foe;
    }

    private void Step(KnightOrder order, float time)
    {
        for (var i = 0; i < MathF.Round(time / Frame); i++)
        {
            _battle.Step(Frame, i == 0 ? order : s_nothing);
        }
    }
}
