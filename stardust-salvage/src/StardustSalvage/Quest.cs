using Microsoft.Xna.Framework;

namespace StardustSalvage;

public enum QuestKind
{
    /// <summary>
    /// Asks to bring back things that are lost around the place.
    /// </summary>
    Find,

    /// <summary>
    /// Asks to run through rings, one after the other, before the time is over.
    /// </summary>
    Race,

    /// <summary>
    /// Asks to beat a group of enemies, which comes when the quest starts.
    /// </summary>
    Hunt,

    /// <summary>
    /// Asks to shoot targets before the time is over.
    /// </summary>
    Targets
}

/// <summary>
/// Something that a friend asks for in a world. The tale never needs it.
/// </summary>
public sealed record Quest(string Friend, QuestKind Kind, string Text, Vector3 Place, IReadOnlyList<Vector3> Places, float Time = 0, IReadOnlyList<FoeKind>? Foes = null)
{
    public const string Group = "quest";
    public const int Glass = 3;

    /// <summary>
    /// Gets the name of a talk of the friend: ask, wait, done or after.
    /// </summary>
    public static string GetTalk(int chapter, string part)
    {
        return $"quest-{chapter}-{part}";
    }

    /// <summary>
    /// Gets the quest of a world. All its places can be reached from the start of the world, whatever the tale has opened.
    /// </summary>
    public static Quest Create(int chapter, Zone zone)
    {
        return chapter switch
        {
            0 => new("Morel", QuestKind.Find, "Find the five buttons of Morel", zone.Drop(8, -3),
                [zone.Drop(24, -16), zone.Drop(5, -37), zone.Drop(-20, -18), zone.Drop(-30, 12), zone.Drop(32, 12)]),
            1 => new("Prickle", QuestKind.Race, "Carry the water through the rings", zone.Drop(5, 49),
                GetRings(zone, (3, 38), (12, 27), (22, 19), (25, 10), (18, -6), (4, -10), (-8, 0), (-10, 14), (-2, 28)), 34),
            2 => new(
                "Lady Plume", QuestKind.Targets, "Shoot the eight balloons", new(5, 0, -3.5f),
                [new(-17, 3, -4), new(17, 3, 0), new(-16, 5, 9), new(15, 5, -12), new(5, 7, -20), new(-12, 6, -15), new(9, 6, 16), new(-3, 8, 17)], 45),
            3 => new("Number Seven", QuestKind.Hunt, "Stop the three guards", new(5, 0, -3.5f), [new(-4, 0, -9), new(-9, 0, -8), new(-10, 0, -2)],
                Foes: [FoeKind.Brute, FoeKind.Brute, FoeKind.Brute]),
            4 => new("Captain Shelby", QuestKind.Find, "Find the five shells", zone.Drop(5.5f, 0),
                [zone.Drop(-13, -7), zone.Drop(12, -9), zone.Drop(0, -41), zone.Drop(-13, -60), zone.Drop(10, -58)]),
            5 => new(
                "Twigg", QuestKind.Hunt, "Chase the wood thieves", zone.Drop(4, -1),
                [zone.Drop(-2, -9), zone.Drop(3, -13), zone.Drop(7, -9), zone.Drop(-6, -13), zone.Drop(0, -14)],
                Foes: [FoeKind.Grunt, FoeKind.Grunt, FoeKind.Drone, FoeKind.Drone, FoeKind.Beetle]),
            6 => new("Skiff", QuestKind.Race, "Skate through the rings", zone.Drop(-4, 7),
                GetRings(zone, (0, 0), (4, -16), (2, -32), (6, -47), (16, -58), (14, -73), (3, -79), (-1, -64), (-1, -48)), 48),
            7 => new("Sprocket", QuestKind.Find, "Find the four tools", new(5, 0, -3.5f), [new(9, 0, -10), new(20, 3, -37), new(-9, 1, -39), new(8, 14, -73)]),
            8 => new(
                "Doze", QuestKind.Hunt, "Stop the noise in the woods", zone.Drop(-5, 2),
                [zone.Drop(-10, -11), zone.Drop(9, -13), zone.Drop(0, -15), zone.Drop(-6, -16), zone.Drop(5, -8)],
                Foes: [FoeKind.Beetle, FoeKind.Beetle, FoeKind.Drone, FoeKind.Drone, FoeKind.Brute]),
            9 => new("Pip", QuestKind.Find, "Find the five moon carrots", zone.Drop(5, 3),
                [zone.Drop(18, -12), new(-37, 3, 3), zone.Drop(-16, -14), zone.Drop(14, -48), new(-12, 4.8f, -62)]),
            10 => new("Bix", QuestKind.Race, "Run the parade", zone.Drop(5, 1),
                GetRings(zone, (0, -8), (-7, -10), (-20, -10), (-21, 2), (-15, 16), (0, 20), (15, 16), (21, 2), (8, -4)), 30),
            _ => new(
                "Auntie Scorch", QuestKind.Targets, "Shoot the eight fire balloons", zone.Drop(5, 1),
                [new(-16, 6, -8), new(-12, 8, 8), new(12, 7, 15), new(18, 6, -4), new(10, 9, -14), new(0, 7, -20), new(-8, 10, -18), new(20, 9, 8)], 42)
        };
    }

    private static Vector3[] GetRings(Zone zone, params (float X, float Z)[] places)
    {
        return [.. places.Select(place => zone.Drop(place.X, place.Z, 1.6f))];
    }
}

/// <summary>
/// Follows the quest of a world while the hero is there.
/// </summary>
public sealed class Errand(Mission mission)
{
    public const float RingReach = 2.4f;
    private const float FriendReach = 2.8f;
    private const float FindReach = 1.9f;

    private readonly HashSet<int> _done = [];

    public Quest Quest => mission.Zone.Quest;

    /// <summary>
    /// Gets if the hero has said yes, and the quest is not over.
    /// </summary>
    public bool IsActive { get; private set; }

    public bool IsDone => mission.Profile.Quests.Contains(mission.Chapter);

    /// <summary>
    /// Gets if the friend has something to ask. In the first world, the hero learns to run and to shoot before.
    /// </summary>
    public bool IsOffered => !IsDone && !IsActive && (mission.Chapter > 0 || mission.Profile.Step > 2 || mission.Profile.CanTravel);

    public int Count { get; private set; }

    public int Total => Quest.Places.Count;

    /// <summary>
    /// Gets the time that is left, or zero for a quest without a limit.
    /// </summary>
    public float TimeLeft { get; private set; }

    public bool IsNearFriend => Vector3.Distance(mission.Hero.Position, Quest.Place) < FriendReach;

    /// <summary>
    /// Gets the place to go to now, or null without a quest.
    /// </summary>
    public Vector3? Marker => !IsActive ? null : Quest.Kind switch
    {
        QuestKind.Race => Quest.Places[Math.Min(Count, Total - 1)],
        QuestKind.Find => Quest.Places.Where((_, i) => !_done.Contains(i)).OrderBy(place => Vector3.DistanceSquared(place,
            mission.Hero.Position)).Cast<Vector3?>().FirstOrDefault(),
        _ => Foes.MinBy(foe => Vector3.DistanceSquared(foe.Position, mission.Hero.Position))?.Position
    };

    private IEnumerable<Foe> Foes => mission.Foes.Where(foe => foe.IsAlive && foe.Group == Quest.Group);

    public bool IsTaken(int index)
    {
        return _done.Contains(index);
    }

    /// <summary>
    /// Talks to the friend, which starts the quest the first time.
    /// </summary>
    public void Talk()
    {
        mission.Talk = Quest.GetTalk(mission.Chapter, IsDone ? "after" : IsOffered ? "ask" : IsActive ? "wait" : "early");
        if (!IsOffered)
        {
            return;
        }

        (IsActive, Count, TimeLeft) = (true, 0, Quest.Time);
        _done.Clear();
        if (Quest.Kind is QuestKind.Hunt or QuestKind.Targets)
        {
            mission.Foes.AddRange(Quest.Places.Select((place, i) => new Foe(new Spawn(Quest.Foes?[i] ?? FoeKind.Target, place, Quest.Group), mission.Zone.Strength,
                mission.Random)));
        }
    }

    public void Update(float elapsed)
    {
        if (!IsActive || mission.IsDown)
        {
            return;
        }

        var before = Count;
        switch (Quest.Kind)
        {
            case QuestKind.Find:
                for (var i = 0; i < Total; i++)
                {
                    if (Vector3.Distance(Quest.Places[i] + new Vector3(0, 0.8f, 0), mission.Hero.Center) < FindReach && _done.Add(i))
                    {
                        mission.Tell(EventKind.QuestStep, Quest.Places[i] + Vector3.Up);
                    }
                }

                Count = _done.Count;
                break;
            case QuestKind.Race when Vector3.Distance(Quest.Places[Count], mission.Hero.Center) < RingReach:
                mission.Tell(EventKind.QuestStep, Quest.Places[Count]);
                Count++;
                break;
            case QuestKind.Hunt or QuestKind.Targets:
                Count = Total - Foes.Count();
                if (Count > before)
                {
                    mission.Tell(EventKind.QuestStep, mission.Hero.Center);
                }

                break;
        }

        if (Count >= Total)
        {
            Finish();
        }
        else if (Quest.Time > 0 && Count > 0)
        {
            // starts to count with the first ring or the first target, so that the player can look around before
            TimeLeft -= elapsed;
            if (TimeLeft <= 0)
            {
                IsActive = false;
                mission.Foes.RemoveAll(foe => foe.Group == Quest.Group);
                mission.Tell(EventKind.QuestLost, mission.Hero.Center);
            }
        }
    }

    private void Finish()
    {
        IsActive = false;
        var profile = mission.Profile;
        profile.Quests.Add(mission.Chapter);
        profile.Cogs += GetCogs(mission.Zone);
        profile.Glass += Quest.Glass;
        mission.Tell(EventKind.QuestDone, mission.Hero.Center);
        mission.TellLater(Quest.GetTalk(mission.Chapter, "done"));
        if (profile.HasGoldenHammer)
        {
            mission.TellLater("quest-all");
        }
    }

    /// <summary>
    /// Gets the cogs that a friend gives, which are more in a later world.
    /// </summary>
    public static int GetCogs(Zone zone)
    {
        return (int)MathF.Round(zone.Wealth * 20) * 10;
    }
}
