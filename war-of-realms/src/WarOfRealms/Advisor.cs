namespace WarOfRealms;

public enum AdviceKind
{
    Attack,
    March,
    MoveHeroes,
    Hire,
    Build,
    EndTurn
}

/// <summary>
/// One order to give next. The two regions are the same for a purchase.
/// </summary>
public sealed record Advice(AdviceKind Kind, int From, int To, int Soldiers = 0, Building Building = Building.None);

/// <summary>
/// Tells the player what to do next, during the whole war. It thinks as the allies do, so that its advice is known to win.
/// </summary>
public static class Advisor
{
    public static Advice Get(War war)
    {
        if (Commander.FindPurchase(war, count => count - 1) is { } purchase)
        {
            return new Advice(purchase.Building == Building.None ? AdviceKind.Hire : AdviceKind.Build, purchase.Region, purchase.Region, 1, purchase.Building);
        }

        if (Commander.FindAttack(war) is { } attack)
        {
            return new Advice(AdviceKind.Attack, attack.From, attack.To, attack.Soldiers);
        }

        if (Commander.FindMarch(war) is { } march)
        {
            return new Advice(AdviceKind.March, march.From, march.To, march.Soldiers);
        }

        var heroes = war.Company;
        var needsRest = heroes.Hearts < Company.MaxHearts - 1 && war.GetDanger(heroes.Region, false) == 0;
        return !heroes.HasMoved && !needsRest && war.FindCompanyWay() is { } way
            ? new Advice(AdviceKind.MoveHeroes, heroes.Region, way)
            : new Advice(AdviceKind.EndTurn, 0, 0);
    }
}
