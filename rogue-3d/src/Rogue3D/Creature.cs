using Microsoft.Xna.Framework;

namespace Rogue3D;

public enum CreatureKind
{
    Hero,
    Minion,
    Rogue,
    Warrior
}

public sealed class Creature(CreatureKind kind, Point position, int health, int attack)
{
    public CreatureKind Kind { get; } = kind;

    public Point Position { get; set; } = position;

    public int Health { get; set; } = health;

    public int MaxHealth { get; set; } = health;

    public int Attack { get; set; } = attack;

    public bool IsAlive => Health > 0;

    public static Creature CreateMonster(CreatureKind kind, Point position)
    {
        return kind switch
        {
            CreatureKind.Minion => new Creature(kind, position, 4, 2),
            CreatureKind.Rogue => new Creature(kind, position, 8, 3),
            CreatureKind.Warrior => new Creature(kind, position, 16, 5),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }
}
