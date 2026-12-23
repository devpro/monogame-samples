namespace WarOfRealms;

public enum WarStatus
{
    Playing,
    StarReturned,
    HollowFallen,
    Lost
}

public enum WarEventKind
{
    March,
    Conquest,
    Defence,
    Recruit,
    Build,
    CompanyMove,
    CompanyHurt,
    CompanyLost,
    CompanyHealed,
    Shard,
    Awakening,
    Turn
}

/// <summary>
/// How much gold the Hollow gets.
/// </summary>
public enum Challenge
{
    Calm,
    Fair,
    Grim
}

/// <summary>
/// Something to show or to play. The numbers are the soldiers who moved or fought, and the ones who fell.
/// </summary>
public readonly record struct WarEvent(WarEventKind Kind, RealmKind Realm, int From, int To, int Soldiers = 0, int Fallen = 0, RealmKind Other = RealmKind.Free);

/// <summary>
/// What happens in a region during the war.
/// </summary>
public sealed class Province
{
    public RealmKind Owner { get; set; }

    public int Soldiers { get; set; }

    /// <summary>
    /// Gets or sets the soldiers who already moved in this turn.
    /// </summary>
    public int Tired { get; set; }

    public Building Building { get; set; }

    public int Ready => Soldiers - Tired;
}

/// <summary>
/// The heroes who bring the star back, hidden from the armies.
/// </summary>
public sealed class Company
{
    public const int MaxHearts = 5;

    public int Region { get; set; }

    public int Hearts { get; set; } = MaxHearts;

    public bool HasMoved { get; set; }

    /// <summary>
    /// Gets the regions where the heroes already took a shard of the star.
    /// </summary>
    public HashSet<int> Shards { get; } = [];

    /// <summary>
    /// Gets or sets the turns spent at the Star Well.
    /// </summary>
    public int Vigil { get; set; }

    public bool IsAlive => Hearts > 0;
}

/// <summary>
/// Holds the rules. The player leads one realm, two others are allies, and the Hollow is against all.
/// </summary>
public sealed class War
{
    public const int SoldierCost = 2;
    public const int LandBonus = 3;
    public const int VigilTurns = 2;
    public const int ShardCount = 3;

    /// <summary>
    /// Is the first turn when the Hollow attacks, which leaves time to learn and to prepare.
    /// </summary>
    public const int AwakeningTurn = 5;

    private const float FortDefence = 0.1f;
    private const float CastleDefence = 0.12f;
    private const float KeepDefence = 0.2f;
    private const float HillDefence = 0.03f;

    private readonly Random _random;
    private readonly Dictionary<RealmKind, int> _gold = [];
    private readonly List<WarEvent> _events = [];
    private readonly Queue<RealmKind> _waiting = [];

    public War(Random random, RealmKind player, Challenge challenge = Challenge.Fair)
    {
        Challenge = challenge;
        _random = random;
        Player = player;
        Provinces = [.. Board.Regions.Select(CreateProvince)];
        foreach (var kind in Enum.GetValues<RealmKind>())
        {
            _gold[kind] = kind == RealmKind.Free ? 0 : 6;
        }

        Company = new Company { Region = GetCapital(player).Index };
    }

    internal War(Random random, WarData data)
        : this(random, data.Player, data.Challenge)
    {
        Turn = data.Turn;
        foreach (var (province, saved) in Provinces.Zip(data.Provinces))
        {
            (province.Owner, province.Soldiers, province.Building) = (saved.Owner, saved.Soldiers, saved.Building);
        }

        foreach (var (kind, gold) in data.Gold)
        {
            _gold[kind] = gold;
        }

        (Company.Region, Company.Hearts, Company.Vigil) = (data.CompanyRegion, data.CompanyHearts, data.CompanyVigil);
        Company.Shards.UnionWith(data.Shards);
    }

    public Board Board { get; } = new();

    public RealmKind Player { get; }

    public Challenge Challenge { get; }

    public IReadOnlyList<Province> Provinces { get; }

    public Company Company { get; }

    public int Turn { get; private set; } = 1;

    public WarStatus Status { get; private set; }

    /// <summary>
    /// Gets the realm that plays now.
    /// </summary>
    public RealmKind Active { get; private set; }

    public bool IsPlayerTurn => _waiting.Count == 0 && Status == WarStatus.Playing;

    public int GetGold(RealmKind realm)
    {
        return _gold[realm];
    }

    public Region GetCapital(RealmKind realm)
    {
        return Board.Regions.Single(region => region.Home == realm && region.IsCapital);
    }

    public static bool AreEnemies(RealmKind first, RealmKind second)
    {
        return first != second && (first is RealmKind.Hollow or RealmKind.Free || second is RealmKind.Hollow or RealmKind.Free);
    }

    /// <summary>
    /// Gives the events since the last call, for the effects and the sounds.
    /// </summary>
    public IReadOnlyList<WarEvent> TakeEvents()
    {
        WarEvent[] events = [.. _events];
        _events.Clear();
        return events;
    }

    public int GetIncome(RealmKind realm)
    {
        var income = RealmStyle.Get(realm).Income;
        foreach (var region in Board.Regions.Where(region => Provinces[region.Index].Owner == realm))
        {
            income += (region.IsCapital ? 3 : 1) + (Provinces[region.Index].Building == Building.Mill ? 2 : 0);
        }

        income += GetLands(realm).Count() * LandBonus;
        // grows for ever, so that waiting is never safe
        return realm == RealmKind.Hollow ? income + (Challenge switch { Challenge.Calm => 2, Challenge.Fair => 8, _ => 14 }) + (Turn * 7 / 10) : income;
    }

    /// <summary>
    /// Gets the lands that a realm holds as a whole.
    /// </summary>
    public IEnumerable<RealmKind> GetLands(RealmKind realm)
    {
        return Board.Regions.GroupBy(region => region.Home).Where(land => land.All(region => Provinces[region.Index].Owner == realm)).Select(land => land.Key);
    }

    /// <summary>
    /// Gets the chance of the attacker in one round of a fight.
    /// </summary>
    public float GetRoundChance(RealmKind attacker, int target)
    {
        var province = Provinces[target];
        var region = Board.Regions[target];
        return 0.47f + RealmStyle.Get(attacker).Attack - RealmStyle.Get(province.Owner).Defence - (province.Building == Building.Fort ? FortDefence : 0)
            - (!region.IsCapital ? 0 : region.Home == RealmKind.Hollow ? KeepDefence : CastleDefence) - (region.Ground is Ground.Hill or Ground.Mountain ? HillDefence : 0);
    }

    public float GetChance(int from, int to, int soldiers)
    {
        return Battle.GetChance(soldiers, Provinces[to].Soldiers, GetRoundChance(Provinces[from].Owner, to));
    }

    /// <summary>
    /// Gets the regions where an army can go: the next ones, and the ones behind the land of its allies.
    /// Without this way, the allies could take everything around a realm and lock it in.
    /// </summary>
    public IReadOnlyList<int> GetReach(int from)
    {
        var owner = Provinces[from].Owner;
        var distances = Board.MeasureDistances(from, region => Provinces[region].Owner != owner && !AreEnemies(owner, Provinces[region].Owner));
        return [.. Enumerable.Range(0, distances.Length).Where(region => distances[region] > 0)];
    }

    public bool CanMove(int from, int to, int soldiers)
    {
        var (start, end) = (Provinces[from], Provinces[to]);
        return start.Owner == Active && Status == WarStatus.Playing && soldiers > 0 && soldiers <= start.Ready && GetReach(from).Contains(to)
            // does not leave a region empty, and never attacks an ally
            && soldiers < start.Soldiers && (end.Owner == Active || AreEnemies(Active, end.Owner));
    }

    /// <summary>
    /// Moves soldiers to a region in their reach, and fights when an enemy holds it.
    /// </summary>
    public bool Move(int from, int to, int soldiers)
    {
        if (!CanMove(from, to, soldiers))
        {
            return false;
        }

        var (start, end) = (Provinces[from], Provinces[to]);
        start.Soldiers -= soldiers;
        if (end.Owner == Active)
        {
            end.Soldiers += soldiers;
            end.Tired += soldiers;
            _events.Add(new WarEvent(WarEventKind.March, Active, from, to, soldiers));
            return true;
        }

        var owner = end.Owner;
        var (attackers, defenders) = Battle.Fight(soldiers, end.Soldiers, GetRoundChance(Active, to), _random);
        if (attackers == 0)
        {
            _events.Add(new WarEvent(WarEventKind.Defence, Active, from, to, soldiers, end.Soldiers - defenders, owner));
            end.Soldiers = defenders;
            return true;
        }

        _events.Add(new WarEvent(WarEventKind.Conquest, Active, from, to, soldiers, soldiers - attackers, owner));
        (end.Owner, end.Soldiers, end.Tired) = (Active, attackers, attackers);
        // breaks a fort in the attack, but leaves what feeds the land
        end.Building = end.Building == Building.Fort ? Building.None : end.Building;
        FinishIfCapitalFell(to);
        return true;
    }

    public bool CanRecruit(int region)
    {
        return Provinces[region].Owner == Active && _gold[Active] >= SoldierCost && Status == WarStatus.Playing;
    }

    public bool Recruit(int region)
    {
        if (!CanRecruit(region))
        {
            return false;
        }

        _gold[Active] -= SoldierCost;
        Provinces[region].Soldiers++;
        // rests until the next turn, so that gold never becomes an attack at once
        Provinces[region].Tired++;
        _events.Add(new WarEvent(WarEventKind.Recruit, Active, region, region, 1));
        return true;
    }

    public bool CanBuild(int region, Building building)
    {
        return Provinces[region] is { Building: Building.None } province && province.Owner == Active && _gold[Active] >= BuildingRules.GetCost(building)
            && Status == WarStatus.Playing;
    }

    public bool Build(int region, Building building)
    {
        if (!CanBuild(region, building))
        {
            return false;
        }

        _gold[Active] -= BuildingRules.GetCost(building);
        Provinces[region].Building = building;
        _events.Add(new WarEvent(WarEventKind.Build, Active, region, region));
        return true;
    }

    public bool CanMoveCompany(int to)
    {
        return IsPlayerTurn && Company is { IsAlive: true, HasMoved: false } && Board.GetNeighbors(Company.Region).Contains(to);
    }

    public bool MoveCompany(int to)
    {
        if (!CanMoveCompany(to))
        {
            return false;
        }

        _events.Add(new WarEvent(WarEventKind.CompanyMove, Player, Company.Region, to));
        (Company.Region, Company.HasMoved, Company.Vigil) = (to, true, 0);
        if (Board.ShardPlaces.Any(region => region.Index == to) && Company.Shards.Add(to))
        {
            _events.Add(new WarEvent(WarEventKind.Shard, Player, to, to, Company.Shards.Count));
        }

        return true;
    }

    /// <summary>
    /// Gets the chance that the Hollow finds the company in a region. Fewer soldiers see less, so a war elsewhere helps the heroes.
    /// </summary>
    public float GetDanger(int region, bool isMoving)
    {
        var province = Provinces[region];
        var danger = province.Owner switch
        {
            RealmKind.Hollow => 0.1f + (0.045f * province.Soldiers),
            RealmKind.Free => 0.05f,
            _ => 0
        };
        return MathF.Min(0.75f, danger) * (isMoving ? 1 : 0.6f);
    }

    /// <summary>
    /// Finds the next region on the safest way to the nearest shard, or to the Star Well. Gives nothing when the heroes must stay.
    /// </summary>
    public int? FindCompanyWay()
    {
        var steps = Board.MeasureDistances(Company.Region);
        var goal = Board.ShardPlaces.Select(region => region.Index).Where(region => !Company.Shards.Contains(region))
            .OrderBy(region => steps[region]).FirstOrDefault(Board.StarWell.Index);
        if (!Company.IsAlive || goal == Company.Region)
        {
            return null;
        }

        // adds a small cost to each move, so that a safe way is not endless
        var costs = Enumerable.Repeat(float.MaxValue, Provinces.Count).ToArray();
        var open = new PriorityQueue<int, float>();
        costs[goal] = 0;
        open.Enqueue(goal, 0);
        while (open.TryDequeue(out var current, out _))
        {
            foreach (var next in Board.GetNeighbors(current))
            {
                var cost = costs[current] + 0.05f + GetDanger(current, true);
                if (cost < costs[next])
                {
                    costs[next] = cost;
                    open.Enqueue(next, cost);
                }
            }
        }

        return Board.GetNeighbors(Company.Region).MinBy(next => costs[next] + GetDanger(next, true));
    }

    /// <summary>
    /// Gets the best chance of the Hollow to take a region with one attack.
    /// </summary>
    public float GetThreat(int region)
    {
        return Board.GetNeighbors(region).Where(other => Provinces[other] is { Owner: RealmKind.Hollow, Soldiers: > 1 })
            .Select(other => GetChance(other, region, Provinces[other].Soldiers - 1)).DefaultIfEmpty().Max();
    }

    /// <summary>
    /// Ends the turn of the player. The other realms then play with <see cref="PlayNext"/>.
    /// </summary>
    public void EndTurn()
    {
        if (!IsPlayerTurn)
        {
            return;
        }

        foreach (var realm in new[] { RealmKind.Aldermark, RealmKind.Skarholm, RealmKind.Solmere, RealmKind.Hollow }.Where(realm => realm != Player))
        {
            _waiting.Enqueue(realm);
        }

        StartRealm(_waiting.Peek());
    }

    /// <summary>
    /// Plays one action of the other realms, and tells if there was one. The turn of the player comes back after the last one.
    /// </summary>
    public bool PlayNext()
    {
        while (_waiting.Count > 0 && Status == WarStatus.Playing)
        {
            if (Commander.Act(this, _random))
            {
                return true;
            }

            _waiting.Dequeue();
            if (_waiting.Count > 0)
            {
                StartRealm(_waiting.Peek());
                continue;
            }

            SearchCompany();
            if (Status == WarStatus.Playing)
            {
                Turn++;
                StartRealm(Player);
                Company.HasMoved = false;
                _events.Add(new WarEvent(WarEventKind.Turn, Player, 0, 0));
                if (Turn == AwakeningTurn)
                {
                    _events.Add(new WarEvent(WarEventKind.Awakening, RealmKind.Hollow, 0, 0));
                }
            }
        }

        return false;
    }

    internal WarData GetData()
    {
        return new WarData(Player, Challenge, Turn, [.. Provinces.Select(province => new ProvinceData(province.Owner, province.Soldiers, province.Building))],
            new Dictionary<RealmKind, int>(_gold), Company.Region, Company.Hearts, Company.Vigil, [.. Company.Shards]);
    }

    private Province CreateProvince(Region region)
    {
        var soldiers = region switch
        {
            { Home: RealmKind.Hollow, IsCapital: true } => 26,
            { Home: RealmKind.Hollow } => 3,
            { Home: RealmKind.Free } => 2 + (region.Index % 2),
            { IsCapital: true } => 7,
            _ => 2
        };
        return new Province { Owner = region.Home, Soldiers = soldiers };
    }

    private void StartRealm(RealmKind realm)
    {
        Active = realm;
        _gold[realm] += GetIncome(realm);
        foreach (var province in Provinces.Where(province => province.Owner == realm))
        {
            province.Tired = 0;
            province.Soldiers += province.Building == Building.Barracks ? 1 : 0;
        }
    }

    private void SearchCompany()
    {
        if (!Company.IsAlive)
        {
            return;
        }

        var province = Provinces[Company.Region];
        if (_random.NextSingle() < GetDanger(Company.Region, Company.HasMoved))
        {
            var hearts = province.Soldiers >= 8 ? 2 : 1;
            Company.Hearts = Math.Max(0, Company.Hearts - hearts);
            Company.Vigil = 0;
            _events.Add(new WarEvent(Company.IsAlive ? WarEventKind.CompanyHurt : WarEventKind.CompanyLost, RealmKind.Hollow, Company.Region, Company.Region, hearts));
            return;
        }

        if (Company.Region == Board.StarWell.Index && Company.Shards.Count == ShardCount)
        {
            Company.Vigil++;
            Status = Company.Vigil >= VigilTurns ? WarStatus.StarReturned : Status;
        }
        else if (!Company.HasMoved && !AreEnemies(Player, province.Owner) && Company.Hearts < Company.MaxHearts)
        {
            Company.Hearts++;
            _events.Add(new WarEvent(WarEventKind.CompanyHealed, Player, Company.Region, Company.Region, 1));
        }
    }

    private void FinishIfCapitalFell(int region)
    {
        if (region == GetCapital(RealmKind.Hollow).Index)
        {
            Status = WarStatus.HollowFallen;
        }
        else if (region == GetCapital(Player).Index)
        {
            Status = WarStatus.Lost;
        }
    }
}

internal sealed record ProvinceData(RealmKind Owner, int Soldiers, Building Building);

internal sealed record WarData(
    RealmKind Player, Challenge Challenge, int Turn, ProvinceData[] Provinces, Dictionary<RealmKind, int> Gold, int CompanyRegion, int CompanyHearts, int CompanyVigil,
    int[] Shards);
