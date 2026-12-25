using Microsoft.Xna.Framework;

namespace FallenKeep;

/// <summary>
/// What a player or a foe asks of a knight in one step.
/// </summary>
/// <param name="Move">The direction on the ground, with a length from 0 to 1.</param>
public readonly record struct KnightOrder(Vector2 Move, bool IsRunning, bool IsAttacking, bool IsRolling)
{
    public bool IsHeavy { get; init; }

    /// <summary>
    /// Tells if the next strike leaps over a distance, as it does out of a run.
    /// </summary>
    public bool IsLunging { get; init; }

    public bool IsDrinking { get; init; }

    public bool IsParrying { get; init; }

    /// <summary>
    /// Asks to crouch, or to stand up again.
    /// </summary>
    public bool IsCrouching { get; init; }

    /// <summary>
    /// Gets the direction of a foe who cannot defend himself, for the next quick strike.
    /// </summary>
    public Vector2? Opening { get; init; }

    /// <summary>
    /// Gets the direction of the one to strike.
    /// </summary>
    public Vector2? Aim { get; init; }

    /// <summary>
    /// Tells if the knight looks at his aim while he stands.
    /// </summary>
    public bool IsWatching { get; init; }
}

/// <summary>
/// A swing of the sword while it can hit.
/// </summary>
/// <param name="Number">Grows with each swing, so that one swing hurts the same body once.</param>
public readonly record struct Blow(int Number, float Damage, float Reach, bool IsHeavy);

/// <summary>
/// Moves a knight, and chooses the animation that shows him. A strike or a roll that has begun must end, as in any fight with weight.
/// </summary>
/// <param name="getTravel">Gives how far a strike has carried the knight, from the name of its animation and the time inside it.</param>
public sealed class Knight(Vector2 place, float heading, Func<string, float, float> getTravel, Build? build = null)
{
    public const float Radius = 0.45f;
    public const int MostDrinks = 4;

    private const float CrouchSpeed = 2;
    private const float FastCrouchSpeed = 3.6f;

    // is the speed that the animation was made for
    private const float CrouchPace = 1;
    // is when the blade goes in, in the animations of both knights
    private const float StabTime = 0.43f;

    private const float RollReach = 4.6f;
    private const float RollCost = 20;
    private const float RunCost = 13;
    private const float BreathTime = 0.55f;
    private const float BreathGain = 46;

    // puts the sword on the back again after some calm seconds
    private const float CalmTime = 7;

    // remembers a key that comes a little early, so that a chain of strikes needs no exact timing
    private const float MemoryTime = 0.45f;

    private static readonly Act s_roll = new("Roll", 1.45f, 0.86f, 0.86f, "", RollCost);
    private static readonly Act s_drink = new("Drink", 1.1f, 1.15f, 1.2f, "", 0);
    private static readonly Act s_hurt = new("Hurt", 0.8f, 0.42f, 0.42f, "", 0);
    private static readonly Act s_death = new("Death", 1, float.MaxValue, float.MaxValue, "", 0);
    private static readonly Act s_heavy = new("Heavy", 0.9f, 1.12f, 1.4f, "", 32, new Swing(0.38f, 0.58f, 2.3f, 2.5f)) { Step = 1, IsHeavy = true };
    private static readonly Act s_stab = new("Stab", 1, 1.85f, 2.1f, "", 10);
    private static readonly Act s_stabbed = new("Stabbed", 1, 2.2f, 2.2f, "", 0);
    private static readonly Act s_stabbedFall = new("StabbedFall", 1, float.MaxValue, float.MaxValue, "", 0);
    private static readonly Act s_pierced = new("Pierced", 1, 2.2f, 2.2f, "", 0);
    private static readonly Act s_piercedFall = new("PiercedFall", 1, float.MaxValue, float.MaxValue, "", 0);
    private static readonly Act s_parry = new("Block", 1.2f, 0.6f, 0.75f, "", 12);
    private static readonly Act s_broken = new("Broken", 0.48f, 2.2f, 2.2f, "", 0);
    private static readonly Act s_thrust = new("Thrust", 1, 0.9f, 1.25f, "", 26, new Swing(0.23f, 0.42f, 1.5f, 2.4f)) { IsHeavy = true };
    private static readonly Act s_bite = new("Bite", 1, 0.82f, 0.9f, "", 0, new Swing(0.38f, 0.54f, 1, 1.6f)) { Step = 0.7f, StepFrom = 0.34f, StepTo = 0.56f };
    private static readonly Act s_pounce = new("Pounce", 1, 1.15f, 1.25f, "", 0, new Swing(0.44f, 0.76f, 1.4f, 1.5f))
    {
        Step = 3.3f,
        StepFrom = 0.36f,
        StepTo = 0.76f,
        IsHeavy = true
    };
    private static readonly Act s_roar = new("Roar", 1, 1.8f, 1.8f, "", 0);
    private static readonly Act s_slam = new("Slam", 1, 1.25f, 1.5f, "", 0, new Swing(0.60f, 0.76f, 1.7f, 2.2f)) { Step = 0.8f, StepFrom = 0.52f, StepTo = 0.72f, IsHeavy = true };
    private static readonly Act s_leap = new("Pounce", 1, 1.3f, 1.5f, "", 0, new Swing(0.64f, 0.92f, 1.6f, 1.9f)) { Step = 4.2f, StepFrom = 0.46f, StepTo = 0.88f, IsHeavy = true };
    private static readonly Act[] s_claws =
    [
        new("ClawA", 1, 0.62f, 0.9f, "", 0, new Swing(0.34f, 0.50f, 1, 2)) { Step = 0.6f, StepFrom = 0.30f, StepTo = 0.48f },
        new("ClawB", 1, 0.62f, 0.9f, "", 0, new Swing(0.34f, 0.50f, 1, 2)) { Step = 0.6f, StepFrom = 0.30f, StepTo = 0.48f },
        s_slam
    ];
    private static readonly Act s_glide = new("Thrust", 1, 1.25f, 1.6f, "", 0, new Swing(0.62f, 0.92f, 1.4f, 2.2f))
    {
        Step = 4.6f,
        StepFrom = 0.56f,
        StepTo = 0.94f,
        IsHeavy = true
    };
    private static readonly Act s_spin = new("Spin", 1, 1.3f, 1.6f, "", 0, new Swing(0.52f, 0.98f, 1.7f, 2.3f)) { Step = 1.2f, StepFrom = 0.46f, StepTo = 0.95f, IsHeavy = true };
    private static readonly Act s_rise = new("Rise", 1, 2.4f, 2.4f, "", 0);
    private static readonly Act[] s_sweeps =
    [
        new("SweepA", 1, 0.74f, 1.1f, "", 0, new Swing(0.42f, 0.60f, 1, 2.2f)) { Step = 0.9f, StepFrom = 0.36f, StepTo = 0.56f },
        new("SweepB", 1, 0.74f, 1.1f, "", 0, new Swing(0.42f, 0.60f, 1, 2.2f)) { Step = 0.9f, StepFrom = 0.36f, StepTo = 0.56f },
        s_spin
    ];
    private static readonly Act[] s_strikes =
    [
        new("SlashA", 1, 0.40f, 0.43f, "SlashARest", 15, new Swing(0.17f, 0.36f, 1, 2.3f)),
        new("SlashB", 1, 0.48f, 0.53f, "SlashBRest", 15, new Swing(0.16f, 0.36f, 1, 2.3f)),
        new("SlashC", 1.1f, 1.2f, 1.5f, "", 20, new Swing(0.10f, 0.28f, 0.8f, 2.4f), new Swing(0.57f, 0.75f, 1.4f, 2.4f))
    ];

    private Build _build = build ?? Build.Hero;
    private Act? _act;
    private int _strike;
    private float _time;
    private float _restTime;
    private float _calm = CalmTime;
    private float _wantsStrike;
    private float _wantsHeavy;
    private float _wantsRoll;
    private float _wantsDrink;
    private float _wantsParry;
    private bool _wantsLunge;
    private bool _hasDrunk;
    private bool _isOutOfBreath;
    private float _breath;
    private float _grace;
    private float _shock;
    private int _swings;
    private int _swing = -1;
    private Vector2 _way;
    private Vector2 _stabPlace;
    private Vector2 _stabWay;
    private float _wound;

    public Vector2 Place { get; private set; } = place;

    /// <summary>
    /// Gets the direction of the face. At zero, it looks to the south.
    /// </summary>
    public float Heading { get; private set; } = heading;

    public float Speed { get; private set; }

    public string Clip { get; private set; } = "Idle";

    public bool IsLooping { get; private set; } = true;

    public float ClipSpeed { get; private set; } = 1;

    /// <summary>
    /// Gets the pace of the animation at this moment, which is slow while a foe raises his sword.
    /// </summary>
    public float Rate { get; private set; } = 1;

    /// <summary>
    /// Gets a number that grows when an animation begins, so that the same strike can be shown twice.
    /// </summary>
    public int Takes { get; private set; }

    /// <summary>
    /// Gets a number that grows with each act.
    /// </summary>
    public int Acts { get; private set; }

    public float Health { get; private set; } = (build ?? Build.Hero).Health;

    public float MostHealth => _build.Health;

    public float MostStamina => _build.Stamina;

    public float HealthShare => Health / _build.Health;

    public float Stamina { get; private set; } = (build ?? Build.Hero).Stamina;

    public float StaminaShare => MathF.Max(0, Stamina) / _build.Stamina;

    public int Drinks { get; private set; } = MostDrinks;

    /// <summary>
    /// Gets how many drinks he has found, over the first ones.
    /// </summary>
    public int ExtraDrinks { get; private set; }

    public float Size => _build.Size;

    public Beast Beast => _build.Beast;

    /// <summary>
    /// Gets the height of the head in meters.
    /// </summary>
    public float Tall => _build.Tall * _build.Size;

    /// <summary>
    /// Gets or sets if a foe is close. Only then does a run cost breath, so that a long way stays pleasant.
    /// </summary>
    public bool IsInDanger { get; set; }

    public bool HasSwordInHand => _calm < CalmTime;

    /// <summary>
    /// Tells if he goes low and silently.
    /// </summary>
    public bool IsCrouched { get; private set; }

    public bool IsBusy => _act is not null;

    public bool IsStriking => _act?.Swings.Length > 0;

    public bool IsRolling => _act == s_roll;

    /// <summary>
    /// Tells if his blade is up in time to turn a blow away.
    /// </summary>
    public bool IsParrying => _act == s_parry && _time is > 0.05f and < 0.32f;

    /// <summary>
    /// Tells if he has lost his balance, and stands without defence.
    /// </summary>
    public bool IsOpen => _act == s_broken;

    /// <summary>
    /// Tells if he stands behind his shield, which he leaves for his own strikes.
    /// </summary>
    public bool IsGuarding => _build.HasShield && _act is null;

    public bool IsStabbing => _act == s_stab;

    /// <summary>
    /// Gets the damage of a stab through a foe who cannot defend himself.
    /// </summary>
    public float StabDamage => _build.Damage * _build.Stab;

    /// <summary>
    /// Tells if he hangs on the blade of another knight.
    /// </summary>
    public bool IsStabbed => _act == s_stabbed || _act == s_stabbedFall || _act == s_pierced || _act == s_piercedFall;

    /// <summary>
    /// Tells if the blade of a stab has gone in during this step.
    /// </summary>
    public bool IsPierced { get; private set; }

    public bool IsDead => _act == s_death || (Health <= 0 && IsStabbed);

    /// <summary>
    /// Gets how much of the current act is done, from 0 to 1.
    /// </summary>
    public float ActShare => _act is { } act ? MathF.Min(1, _time / act.Length) : 0;

    /// <summary>
    /// Gets the swing that can hit now.
    /// </summary>
    public Blow? Blow { get; private set; }

    // lets the blade pass through the body during the first part of a roll
    private bool IsUntouchable => _grace > 0 || _act == s_stab || IsStabbed || (_act == s_roll && _time is > 0.02f and < 0.56f);

    public static Vector2 ToDirection(float heading)
    {
        return new Vector2(MathF.Sin(heading), MathF.Cos(heading));
    }

    public void Step(float elapsed, KnightOrder order, Obstacles obstacles)
    {
        (Rate, IsPierced) = (1, false);
        if (IsDead)
        {
            return;
        }

        Remember(elapsed, order);
        if (_act is { } act)
        {
            StepAct(elapsed, act, order, obstacles);
            return;
        }

        if (TryBegin(order))
        {
            return;
        }

        var strength = MathF.Min(1, order.Move.Length());
        if (_restTime > 0 && strength <= 0.05f)
        {
            _restTime -= elapsed;
            _time += elapsed;
            Move(_way * (getTravel(Clip, _time) - getTravel(Clip, _time - elapsed)) * Size, obstacles);
            return;
        }

        _restTime = 0;
        if (strength > 0.05f)
        {
            Turn(order.Move, elapsed * 11);
        }
        else if (order is { IsWatching: true, Aim: { } aim })
        {
            Turn(aim, elapsed * 4);
        }

        var isRunning = order.IsRunning && strength > 0.05f && !_isOutOfBreath;
        IsCrouched = IsCrouched != order.IsCrouching;
        if (IsCrouched)
        {
            // needs both hands free, so the sword goes on the back
            _calm = CalmTime;
        }

        if (isRunning && IsInDanger)
        {
            Spend(RunCost * elapsed);
        }

        var goal = strength <= 0.05f ? 0 : IsCrouched ? (isRunning ? FastCrouchSpeed : CrouchSpeed) : isRunning ? _build.SprintSpeed
            : strength < 0.5f ? _build.WalkSpeed : _build.JogSpeed;
        // gains and loses speed with the weight of the armour
        Speed += MathHelper.Clamp(goal - Speed, -elapsed * 30, elapsed * 24);
        Move(ToDirection(Heading) * Speed * elapsed, obstacles);
        ShowMove();
    }

    /// <summary>
    /// Takes a hit, unless the knight rolls away from it, and tells if it has hurt him.
    /// </summary>
    public bool TakeBlow(Blow blow)
    {
        if (IsDead || IsUntouchable)
        {
            return false;
        }

        Health = MathF.Max(0, Health - blow.Damage);
        (_calm, _shock) = (0, _shock + blow.Damage);
        if (Health <= 0)
        {
            Show(s_death);
            return true;
        }

        if (_shock > _build.Balance)
        {
            (_shock, _grace) = (0, _build.Grace);
            Show(s_hurt);
        }

        return true;
    }

    /// <summary>
    /// Takes his balance away for a moment, as a parry does.
    /// </summary>
    public void Break()
    {
        if (!IsDead)
        {
            (_calm, _shock) = (0, 0);
            Show(s_broken);
        }
    }

    /// <summary>
    /// Lets a beast roar at the one who comes, or the Queen call her knights.
    /// </summary>
    public void Roar()
    {
        if (!IsBusy)
        {
            Show(Beast == Beast.Queen ? s_rise : s_roar);
        }
    }

    /// <summary>
    /// Frees him at once after a parry that has worked, so that he can use the opening.
    /// </summary>
    public void EndParry()
    {
        _time = MathF.Max(_time, s_parry.FreeTime);
    }

    /// <summary>
    /// Gives him the strength that he has won at a fire.
    /// </summary>
    public void Grow(Build build)
    {
        _build = build;
        Restore();
    }

    /// <summary>
    /// Gives him better things without a rest, as a friend does.
    /// </summary>
    public void Equip(Build build)
    {
        _build = build;
    }

    /// <summary>
    /// Gives back the health, the breath and the drinks, as a rest at a fire does.
    /// </summary>
    public void Restore()
    {
        (Health, Stamina, Drinks, _isOutOfBreath) = (_build.Health, _build.Stamina, MostDrinks + ExtraDrinks, false);
    }

    /// <summary>
    /// Gives him one more drink, now and after each rest.
    /// </summary>
    public void AddDrink()
    {
        (ExtraDrinks, Drinks) = (ExtraDrinks + 1, Drinks + 1);
    }

    /// <summary>
    /// Pushes the knight aside, for example when two bodies touch.
    /// </summary>
    public void Push(Vector2 move, Obstacles obstacles)
    {
        // holds the two knights of a stab together
        if (!IsStabbing && !IsStabbed)
        {
            Move(move, obstacles);
        }
    }

    /// <summary>
    /// Leads a stab that has just begun to the place from which the blade goes through the foe.
    /// </summary>
    public void HoldStab(Vector2 place, Vector2 way)
    {
        (_stabPlace, _stabWay) = (place, way);
        Turn(way, MathHelper.Pi);
    }

    /// <summary>
    /// Holds him still for the blade of a stab, which hurts a moment later.
    /// </summary>
    public void TakeStab(float damage, bool isBehind)
    {
        (_wound, _calm, _shock) = (damage, 0, 0);
        Show(isBehind ? damage >= Health ? s_stabbedFall : s_stabbed : damage >= Health ? s_piercedFall : s_pierced);
    }

    /// <summary>
    /// Puts him somewhere else at once, as a door between two places does.
    /// </summary>
    public void MoveTo(Vector2 place, float heading)
    {
        (Place, Heading, Speed) = (place, heading, 0);
    }

    private void Remember(float elapsed, KnightOrder order)
    {
        _calm += elapsed;
        _grace -= elapsed;
        _shock = MathF.Max(0, _shock - (elapsed * 14));
        _wantsStrike = order.IsAttacking ? MemoryTime : _wantsStrike - elapsed;
        _wantsHeavy = order.IsHeavy ? MemoryTime : _wantsHeavy - elapsed;
        _wantsRoll = order.IsRolling ? MemoryTime : _wantsRoll - elapsed;
        _wantsDrink = order.IsDrinking ? MemoryTime : _wantsDrink - elapsed;
        _wantsParry = order.IsParrying ? MemoryTime / 2 : _wantsParry - elapsed;
        if (order.IsAttacking || order.IsHeavy)
        {
            _wantsLunge = order.IsLunging || (_act is null && Speed > _build.JogSpeed + 1);
        }

        _breath -= elapsed;
        if (_breath <= 0)
        {
            Stamina = MathF.Min(_build.Stamina, Stamina + (elapsed * BreathGain));
        }

        _isOutOfBreath = _isOutOfBreath ? Stamina < 25 : Stamina <= 0;
    }

    private void Spend(float stamina)
    {
        (Stamina, _breath) = (MathF.Max(0, Stamina - stamina), BreathTime);
    }

    private void StepAct(float elapsed, Act act, KnightOrder order, Obstacles obstacles)
    {
        var isWindingUp = act.Swings.Length > 0 && _time < act.Swings[0].From;
        Rate = act.Swings.Length == 0 ? 1 : isWindingUp ? _build.WindUp : _build.Pace;
        if (isWindingUp && order.Aim is { } aim)
        {
            // follows the aim until the blade comes down, but slowly, so that a late step to the side is rewarded
            Turn(aim, elapsed * 2.4f);
            _way = ToDirection(Heading);
        }

        var before = GetReach(act);
        _time += elapsed * Rate;
        Move(_way * (GetReach(act) - before), obstacles);
        if (act == s_stab)
        {
            // stands back until the thrust, and goes back with the blade, or it would already be in the foe before
            var back = (0.55f * (1 - Land.Ease(StabTime - 0.13f, StabTime, _time))) + (0.6f * Land.Ease(1.08f, 1.34f, _time));
            var goal = _stabPlace - (_stabWay * back);
            var left = StabTime - 0.13f - _time;
            Move((goal - Place) * (left > elapsed ? elapsed / left : 1), obstacles);
        }

        if (_wound > 0 && _time >= StabTime)
        {
            (Health, _wound, IsPierced) = (MathF.Max(0, Health - _wound), 0, true);
        }

        UpdateBlow(act);
        if (IsStriking)
        {
            _calm = 0;
        }

        if (act == s_drink && !_hasDrunk && _time > 0.7f)
        {
            _hasDrunk = true;
            Drinks--;
            Health = MathF.Min(_build.Health, Health + _build.Drink);
        }

        if (_time >= act.FreeTime && TryBegin(order))
        {
            return;
        }

        if (_time < act.Length)
        {
            return;
        }

        (_act, Speed, Blow) = (null, 0, null);
        if (act.Rest.Length > 0 && order.Move.LengthSquared() < 0.01f)
        {
            // lets the sword come back slowly, unless the knight walks away
            (_restTime, _time) = (0.95f, 0);
            Show(act.Rest, false, 1);
        }
        else if (act == s_roll && order.Move.LengthSquared() > 0.01f)
        {
            Speed = _build.JogSpeed;
        }
    }

    private void UpdateBlow(Act act)
    {
        var swing = Array.FindIndex(act.Swings, item => _time >= item.From && _time <= item.To);
        if (swing >= 0 && swing != _swing)
        {
            _swings++;
        }

        _swing = swing;
        Blow = swing < 0 ? null : new Blow(_swings, _build.Damage * act.Swings[swing].Strength, (act.Swings[swing].Reach + _build.Reach) * Size, act.IsHeavy);
    }

    private float GetReach(Act act)
    {
        return act == s_roll ? Land.Ease(0, act.Length, _time) * RollReach
            : ((act.Step * Land.Ease(act.StepFrom, act.StepTo, _time)) + (Beast == Beast.None ? getTravel(act.Clip, _time * act.ClipSpeed) : 0)) * Size;
    }

    private bool TryBegin(KnightOrder order)
    {
        if (_wantsRoll > 0 && Stamina > 0)
        {
            _wantsRoll = 0;
            Begin(s_roll, order.Move, HasSwordInHand ? "Roll" : "RollCalm");
            return true;
        }

        if (_wantsParry > 0 && Stamina > 0)
        {
            (_wantsParry, _calm) = (0, 0);
            Begin(s_parry, order.Aim ?? order.Move, s_parry.Clip);
            return true;
        }

        if (_wantsStrike > 0 && Stamina > 0 && order.Opening is { } opening)
        {
            (_wantsStrike, _wantsHeavy, _wantsLunge, _calm) = (0, 0, false, 0);
            Begin(s_stab, opening, s_stab.Clip);
            return true;
        }

        if (_wantsDrink > 0 && Drinks > 0)
        {
            (_wantsDrink, _hasDrunk, _calm) = (0, false, CalmTime);
            Begin(s_drink, Vector2.Zero, s_drink.Clip);
            return true;
        }

        if ((_wantsHeavy > 0 || _wantsStrike > 0) && Stamina > 0)
        {
            // goes on with the next strike when the last one has just ended
            var (strikes, lunge, heavy) = Beast switch
            {
                Beast.Wolf or Beast.Spider => ([s_bite], s_pounce, s_bite),
                Beast.Werewolf => (s_claws, s_leap, s_slam),
                Beast.Queen => (s_sweeps, s_glide, s_spin),
                _ => (s_strikes, s_thrust, s_heavy)
            };
            var isNext = (_act is not null && strikes.Contains(_act)) || _restTime > 0;
            var isQuick = _wantsHeavy <= 0 && !_wantsLunge;
            _strike = isQuick && isNext ? (_strike + 1) % strikes.Length : 0;
            var act = _wantsLunge ? lunge : isQuick ? strikes[_strike] : heavy;
            (_wantsStrike, _wantsHeavy, _wantsLunge, _calm) = (0, 0, false, 0);
            Begin(act, order.Aim ?? order.Move, act.Clip);
            return true;
        }

        return false;
    }

    private void Begin(Act act, Vector2 way, string clip)
    {
        if (way.LengthSquared() > 0.01f)
        {
            Turn(way, MathHelper.Pi);
        }

        Spend(act.Cost);
        Show(act, clip);
    }

    private void Show(Act act, string? clip = null)
    {
        (_act, _time, _restTime, _swing, _way, Blow) = (act, 0, 0, -1, ToDirection(Heading), null);
        Acts++;
        IsCrouched = false;
        Show(clip ?? act.Clip, false, act.ClipSpeed);
    }

    private void ShowMove()
    {
        // follows the speed with the feet, so that they do not slide
        var isArmed = HasSwordInHand;
        if (IsCrouched)
        {
            Show(Speed < 0.3f ? "Crouch" : "CrouchWalk", true, Speed < 0.3f ? 1 : Speed / CrouchPace);
        }
        else if (Speed < 0.3f)
        {
            Show(isArmed ? "Ready" : "Idle", true, 1);
        }
        else if (Speed < 2.6f)
        {
            Show(isArmed ? "Walk" : "WalkCalm", true, Speed / 1.5f / Size);
        }
        else if (Speed < _build.JogSpeed + 0.8f)
        {
            Show(isArmed ? "Jog" : "Run", true, MathF.Max(0.75f, Speed / (isArmed ? 4.3f : 4.5f)) / Size);
        }
        else
        {
            Show(isArmed ? "Sprint" : "SprintCalm", true, Speed / 6.8f / Size);
        }
    }

    private void Show(string clip, bool isLooping, float speed)
    {
        if (!isLooping || clip != Clip || !IsLooping)
        {
            Takes++;
        }

        (Clip, IsLooping, ClipSpeed) = (clip, isLooping, speed);
    }

    private void Turn(Vector2 way, float most)
    {
        var difference = MathHelper.WrapAngle(MathF.Atan2(way.X, way.Y) - Heading);
        Heading = MathHelper.WrapAngle(Heading + MathHelper.Clamp(difference, -most, most));
    }

    private void Move(Vector2 move, Obstacles obstacles)
    {
        // tries each axis alone after the whole move, so that the knight slides along the edge of a cliff
        foreach (var part in new[] { move, move with { Y = 0 }, move with { X = 0 } })
        {
            var next = obstacles.PushOut(Place + part, Radius * Size);
            if (part != Vector2.Zero && Land.CanStep(Place, next))
            {
                Place = next;
                return;
            }
        }
    }

    /// <summary>
    /// The time in which the blade can hit.
    /// </summary>
    /// <param name="Strength">The share of the damage of a quick strike.</param>
    private sealed record Swing(float From, float To, float Strength, float Reach);

    /// <summary>
    /// A move that the player cannot stop.
    /// </summary>
    /// <param name="FreeTime">The time after which another act can begin.</param>
    /// <param name="Rest">The animation that follows when nothing else is asked.</param>
    /// <param name="Cost">The stamina that it takes.</param>
    private sealed record Act(string Clip, float ClipSpeed, float FreeTime, float Length, string Rest, float Cost, params Swing[] Swings)
    {
        /// <summary>
        /// Gets the length of a step that the animation does not have.
        /// </summary>
        public float Step { get; init; }

        public float StepFrom { get; init; } = 0.2f;

        public float StepTo { get; init; } = 0.5f;

        public bool IsHeavy { get; init; }
    }
}
