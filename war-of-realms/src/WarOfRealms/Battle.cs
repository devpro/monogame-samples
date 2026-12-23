namespace WarOfRealms;

/// <summary>
/// Fights in rounds, as with dice: in each round, one of the two sides loses a soldier.
/// </summary>
public static class Battle
{
    /// <summary>
    /// Gets the chance that the attacker takes the place, to show it before the fight.
    /// </summary>
    public static float GetChance(int attackers, int defenders, float roundChance)
    {
        // holds the chance for each number of attackers left, and adds the defenders one by one
        var chances = new float[attackers + 1];
        Array.Fill(chances, 1, 1, attackers);
        for (var defender = 0; defender < defenders; defender++)
        {
            for (var attacker = 1; attacker <= attackers; attacker++)
            {
                chances[attacker] = (roundChance * chances[attacker]) + ((1 - roundChance) * chances[attacker - 1]);
            }
        }

        return chances[attackers];
    }

    /// <summary>
    /// Fights until one side has nobody left.
    /// </summary>
    public static (int Attackers, int Defenders) Fight(int attackers, int defenders, float roundChance, Random random)
    {
        while (attackers > 0 && defenders > 0)
        {
            if (random.NextSingle() < roundChance)
            {
                defenders--;
            }
            else
            {
                attackers--;
            }
        }

        return (attackers, defenders);
    }
}
