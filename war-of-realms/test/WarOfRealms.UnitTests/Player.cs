namespace WarOfRealms.UnitTests;

public enum Plan
{
    Nothing,
    Armies,
    Company,
    Both
}

/// <summary>
/// Plays the side of the player: with the armies, with the company, with both or not at all.
/// </summary>
public sealed class Player(War war, Plan plan, Random random)
{
    public void PlayTurn()
    {
        if (plan is Plan.Armies or Plan.Both)
        {
            while (war.Status == WarStatus.Playing && Commander.Act(war, random))
            {
            }
        }

        if (plan is Plan.Company or Plan.Both && war.Status == WarStatus.Playing)
        {
            LeadCompany();
        }

        war.EndTurn();
        while (war.PlayNext())
        {
        }
    }

    /// <summary>
    /// Takes the least dangerous way to the Star Well, and rests at home when the heroes are hurt.
    /// </summary>
    private void LeadCompany()
    {
        var company = war.Company;
        if (company.IsAlive && (company.Hearts >= Company.MaxHearts - 1 || war.GetDanger(company.Region, false) > 0) && war.FindCompanyWay() is { } next)
        {
            war.MoveCompany(next);
        }
    }
}
