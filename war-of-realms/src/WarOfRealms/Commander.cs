namespace WarOfRealms;

/// <summary>
/// Leads the realms of the computer: buys, attacks when the chance is good, and sends the others to the front.
/// </summary>
public static class Commander
{
    private const float BoldChance = 0.68f;
    private const float CarefulChance = 0.78f;

    /// <summary>
    /// Does one thing for the active realm, or tells that nothing is left to do.
    /// </summary>
    public static bool Act(War war, Random random)
    {
        var isAsleep = war.Active == RealmKind.Hollow && war.Turn < War.AwakeningTurn;
        return Spend(war, random) || (!isAsleep && Move(war, FindAttack(war))) || Move(war, FindMarch(war));
    }

    /// <summary>
    /// Finds what to buy and where. The building is none for a soldier.
    /// </summary>
    internal static (int Region, Building Building)? FindPurchase(War war, Func<int, int> pick)
    {
        var own = GetOwn(war);
        if (own.Count == 0 || war.GetGold(war.Active) < War.SoldierCost)
        {
            return null;
        }

        // builds first in the quiet regions, which pays only when the war is still long
        var quiet = own.Where(region => GetThreat(war, region) == 0 && war.Provinces[region].Building == Building.None).ToList();
        if (quiet.Count > 0 && war.Turn < 14 && GetWorst(war, own) <= 2)
        {
            var building = pick(3) == 0 ? Building.Barracks : Building.Mill;
            // keeps the gold for the next turn when it is not enough
            return war.GetGold(war.Active) < BuildingRules.GetCost(building) ? null : (quiet[pick(quiet.Count)], building);
        }

        // puts the soldiers where the enemy is the strongest, and more often in front of the capital
        return (own.MaxBy(region => GetThreat(war, region) - war.Provinces[region].Soldiers + (war.Board.Regions[region].IsCapital ? 2 : 0)), Building.None);
    }

    internal static (int From, int To, int Soldiers)? FindAttack(War war)
    {
        var best = GetOwn(war).Where(from => GetSpare(war, from) > 0)
            .SelectMany(from => Look(war, from).Where(to => War.AreEnemies(war.Active, war.Provinces[to].Owner)).Select(to => (From: from, To: to)))
            .Select(move => (move.From, move.To, Chance: war.GetChance(move.From, move.To, GetSpare(war, move.From))))
            .Where(move => move.Chance > (war.Active == RealmKind.Hollow ? BoldChance : CarefulChance))
            .OrderByDescending(move => move.Chance + GetValue(war, move.To)).FirstOrDefault();
        return best.Chance > 0 ? (best.From, best.To, GetSpare(war, best.From)) : null;
    }

    /// <summary>
    /// Finds soldiers without an enemy next to them, and their next step toward the nearest front.
    /// </summary>
    internal static (int From, int To, int Soldiers)? FindMarch(War war)
    {
        foreach (var from in GetOwn(war).Where(from => GetThreat(war, from) == 0 && GetSpare(war, from) > 0))
        {
            var distances = war.Board.MeasureDistances(from, region => !War.AreEnemies(war.Active, war.Provinces[region].Owner));
            var front = GetOwn(war).Where(region => distances[region] > 0 && GetThreat(war, region) > 0).OrderBy(region => distances[region]).ToList();
            if (front.Count == 0)
            {
                continue;
            }

            var back = war.Board.MeasureDistances(front[0], region => !War.AreEnemies(war.Active, war.Provinces[region].Owner));
            var next = war.GetReach(from).Where(region => war.Provinces[region].Owner == war.Active && back[region] >= 0).OrderBy(region => back[region]).ToList();
            if (next.Count > 0 && back[next[0]] < back[from])
            {
                return (from, next[0], GetSpare(war, from));
            }
        }

        return null;
    }

    private static bool Spend(War war, Random random)
    {
        return FindPurchase(war, random.Next) is { } purchase
            && (purchase.Building == Building.None ? war.Recruit(purchase.Region) : war.Build(purchase.Region, purchase.Building));
    }

    private static bool Move(War war, (int From, int To, int Soldiers)? order)
    {
        return order is { } move && war.Move(move.From, move.To, move.Soldiers);
    }

    private static List<int> GetOwn(War war)
    {
        return [.. Enumerable.Range(0, war.Provinces.Count).Where(region => war.Provinces[region].Owner == war.Active)];
    }

    /// <summary>
    /// Counts the soldiers who can leave a region. A capital keeps a guard.
    /// </summary>
    private static int GetSpare(War war, int region)
    {
        var guard = war.Board.Regions[region].IsCapital ? 3 : 1;
        return Math.Min(war.Provinces[region].Ready, war.Provinces[region].Soldiers - guard);
    }

    /// <summary>
    /// Gets the regions to attack or to fear. Looks behind the allies only when they are all around:
    /// with this way at any time, all the realms rush to Hollow Keep together and the war is over too soon.
    /// </summary>
    private static IReadOnlyList<int> Look(War war, int region)
    {
        var isEnclosed = !GetOwn(war).Exists(own => war.Board.GetNeighbors(own).Any(other => War.AreEnemies(war.Active, war.Provinces[other].Owner)));
        return isEnclosed ? war.GetReach(region) : war.Board.GetNeighbors(region);
    }

    private static int GetThreat(War war, int region)
    {
        return Look(war, region).Where(other => War.AreEnemies(war.Active, war.Provinces[other].Owner))
            // fears the free towns less, because they never attack
            .Sum(other => war.Provinces[other].Owner == RealmKind.Free ? 1 : war.Provinces[other].Soldiers);
    }

    private static int GetWorst(War war, List<int> own)
    {
        return own.Max(region => GetThreat(war, region) - war.Provinces[region].Soldiers);
    }

    private static float GetValue(War war, int region)
    {
        return (war.Board.Regions[region].IsCapital ? 0.5f : 0) + (war.Board.Regions[region].Home == war.Active ? 0.2f : 0);
    }
}
