namespace WarOfRealms;

public enum GuideStep
{
    PickArmy,
    SendArmy,
    Hire,
    PickCompany,
    MoveCompany,
    EndTurn,
    Done
}

/// <summary>
/// Teaches the game one order at a time. A step ends when the player does it, even before it is asked.
/// </summary>
public sealed class Guide
{
    private readonly HashSet<GuideStep> _done = [];

    /// <summary>
    /// Gets the first step that the player has not done yet.
    /// </summary>
    public GuideStep Step => Enum.GetValues<GuideStep>().First(step => step == GuideStep.Done || !_done.Contains(step));

    public void NoticePick(bool isCompany)
    {
        _done.Add(isCompany ? GuideStep.PickCompany : GuideStep.PickArmy);
    }

    public void Notice(WarEvent item, RealmKind player)
    {
        if (item.Kind == WarEventKind.Turn)
        {
            // asks for no order of a turn that is over
            _done.UnionWith([GuideStep.PickArmy, GuideStep.SendArmy, GuideStep.Hire, GuideStep.PickCompany, GuideStep.MoveCompany, GuideStep.EndTurn]);
        }

        if (item.Realm != player)
        {
            return;
        }

        switch (item.Kind)
        {
            case WarEventKind.March or WarEventKind.Defence or WarEventKind.Conquest:
                _done.UnionWith([GuideStep.PickArmy, GuideStep.SendArmy]);
                break;
            case WarEventKind.Recruit or WarEventKind.Build:
                _done.Add(GuideStep.Hire);
                break;
            case WarEventKind.CompanyMove:
                _done.UnionWith([GuideStep.PickCompany, GuideStep.MoveCompany]);
                break;
        }
    }
}
