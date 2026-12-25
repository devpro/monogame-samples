using Microsoft.Xna.Framework;

namespace FallenKeep;

/// <summary>
/// Chooses the music: one piece for each area, and another one for a fight against a boss. A common fight changes nothing.
/// </summary>
public sealed class Score
{
    // is how far the knight goes over a border before the music follows, so that a few steps back and forth change nothing
    private const float Border = 5;

    private string _piece = "march";

    /// <param name="boss">The boss who fights now, if there is one.</param>
    public string Choose(Vector2 place, Foe? boss)
    {
        if (Depths.Contains(place))
        {
            _piece = Depths.IsThrone(place) ? "keep" : Depths.IsCave(place) ? "cave" : "crypt";
        }
        else if (place.Y < Land.BridgeStart - Border)
        {
            _piece = "keep";
        }
        else if (place.Y > Land.BridgeStart + Border || _piece != "keep")
        {
            _piece = "march";
        }

        return boss switch
        {
            { IsKeeper: true } => "keeper",
            { IsGuardian: true } => "guardian",
            { IsQueen: true } => "queen",
            { IsWerewolf: true } => "beast",
            { IsBlackKnight: true } => "duel",
            _ => _piece
        };
    }
}
