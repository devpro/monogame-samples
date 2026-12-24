using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace QuietVale;

/// <summary>
/// Shows somebody, and picks the animation from the rules.
/// </summary>
public sealed class Actor
{
    // hides the things that the models hold all at once
    private static readonly HashSet<string> s_hidden =
    [
        "1H_Sword_Offhand", "2H_Sword", "Badge_Shield", "Rectangle_Shield", "Spike_Shield", "Knight_Helmet", "Spellbook", "Spellbook_open", "2H_Staff",
        "1H_Axe_Offhand", "Barbarian_Round_Shield", "2H_Axe", "Mug", "Knife_Offhand", "1H_Crossbow", "2H_Crossbow", "Knife", "Throwable"
    ];

    // gives the second blade to the one who strikes twice, in the place of the shield
    private static readonly HashSet<string> s_hiddenOfTwins = [.. s_hidden.Where(name => name != "1H_Sword_Offhand"), "Round_Shield"];

    // gives the great axe of the model to the Captain
    private static readonly HashSet<string> s_hiddenOfCaptain = [.. s_hidden.Where(name => name != "2H_Axe"), "1H_Axe"];

    private readonly Animator _animator;
    private readonly GltfModel? _weapon;
    private readonly GltfModel? _shield;
    private readonly GltfModel? _lamp;
    private readonly int _arm;
    private readonly Texture2D? _paint;
    private readonly int _hand;
    private readonly string _rest;
    private readonly float _scale;
    private FighterState _state = (FighterState)(-1);
    private float _stateTime;
    private bool _isActing;

    public Actor(GltfModel model, Fighter? fighter, float scale, GltfModel? weapon = null, Texture2D? paint = null, string rest = "Idle", GltfModel? shield = null,
        GltfModel? lamp = null)
    {
        Fighter = fighter;
        _scale = scale;
        _weapon = weapon;
        _shield = shield;
        _lamp = lamp;
        _arm = shield is null ? -1 : model.FindNode("handslot.l");
        _paint = paint;
        _rest = rest;
        _hand = weapon is null ? -1 : model.FindNode("handslot.r");
        _animator = new Animator(model, rest);
        Yaw = fighter is null ? 0 : GetYaw(fighter.Facing);
    }

    public Fighter? Fighter { get; }

    public Vector3 Position { get; set; }

    public float Yaw { get; set; }

    public float Height => 2.3f * _scale;

    /// <summary>
    /// Gets how solid the body is: a defeated one fades.
    /// </summary>
    public float Presence { get; private set; } = 1;

    public static float GetYaw(Vector2 facing)
    {
        return MathF.Atan2(facing.X, facing.Y);
    }

    public void Slash(int combo, float duration)
    {
        Act(combo switch { 0 => "1H_Melee_Attack_Slice_Diagonal", 1 => "1H_Melee_Attack_Slice_Horizontal", _ => "1H_Melee_Attack_Chop" }, duration * 1.25f);
    }

    public void Act(string clip, float duration)
    {
        _isActing = true;
        _animator.Play(clip, false, _animator.Model.GetClip(clip).Duration / duration);
    }

    public void Update(Land land, float elapsed, float pace)
    {
        if (Fighter is { } fighter)
        {
            Follow(fighter);
            var yaw = GetYaw(fighter.Facing);
            Yaw += MathHelper.WrapAngle(yaw - Yaw) * (1 - MathF.Exp(-16 * elapsed * MathF.Max(pace, 0.1f)));
            var jump = fighter.IsLeaping ? 2.8f * MathF.Sin(MathF.PI * MathHelper.Clamp(fighter.StateTime / fighter.StateDuration, 0, 1)) : 0;
            Position = new Vector3(fighter.Position.X, land.GetHeight(fighter.Position) + jump, fighter.Position.Y);
            Presence = fighter.State == FighterState.Dead && fighter.IsFoe ? MathHelper.Clamp((3 - fighter.StateTime) / 1.2f, 0, 1) : 1;
        }

        _animator.Update(elapsed * pace * (Fighter?.Pace ?? 1));
        _isActing &= !_animator.IsFinished;
        if (!_isActing && Fighter?.State != FighterState.Dead)
        {
            PlayLoop();
        }
    }

    public void Draw(ModelRenderer renderer, float strength)
    {
        var world = Matrix.CreateScale(_scale) * Matrix.CreateRotationY(Yaw) * Matrix.CreateTranslation(Position);
        renderer.Alpha = Presence * strength;
        renderer.Replacement = _paint;
        renderer.Draw(_animator.Model, _animator.Matrices, world, Fighter?.Kind switch
        {
            FighterKind.Listener or FighterKind.Reflection => s_hiddenOfTwins,
            FighterKind.Captain => s_hiddenOfCaptain,
            _ => s_hidden
        });
        renderer.Replacement = null;
        if (_weapon is not null)
        {
            // makes a long pole of the staff that carries a lamp
            var length = Matrix.CreateScale(1, _lamp is null ? 1 : 1.25f, 1);
            renderer.Draw(_weapon, _weapon.RestMatrices, length * _animator.Matrices[_hand] * world);
        }

        if (_lamp is not null)
        {
            renderer.Draw(_lamp, _lamp.RestMatrices, Matrix.CreateScale(0.85f) * Matrix.CreateTranslation(0, 1.3f, 0) * _animator.Matrices[_hand] * world);
        }

        if (_shield is not null)
        {
            renderer.Draw(_shield, _shield.RestMatrices, _animator.Matrices[_arm] * world);
        }

        renderer.Alpha = 1;
    }

    private void PlayLoop()
    {
        if (Fighter is not { } fighter)
        {
            _animator.Play(_rest, true);
        }
        else if (fighter.State == FighterState.Asleep && !fighter.IsBoss)
        {
            _animator.Play(fighter.LiesDown ? "Skeletons_Inactive_Floor_Pose" : "Skeleton_Inactive_Standing_Pose", true);
        }
        else if (fighter.State == FighterState.Block || (fighter.IsGuarded && !fighter.IsMoving))
        {
            _animator.Play("Blocking", true);
        }
        else if (fighter.IsWhirling)
        {
            // turns slowly enough to follow with the eyes
            _animator.Play("2H_Melee_Attack_Spinning", true, 0.8f);
        }
        else if (fighter.IsLeaping)
        {
            _animator.Play("Jump_Idle", true);
        }
        else if (fighter.IsShining)
        {
            _animator.Play("Spellcasting", true, 0.7f);
        }
        else if (fighter.State == FighterState.Dash && fighter.IsFoe)
        {
            _animator.Play("Running_B", true, 1.5f);
        }
        else if (fighter.IsMoving)
        {
            _animator.Play(fighter.IsBoss ? "Walking_A" : "Running_A", true, fighter.IsFoe ? 1 : 1.2f);
        }
        else
        {
            _animator.Play(_rest, true);
        }
    }

    /// <summary>
    /// Starts an action when the rules enter a new state.
    /// </summary>
    private void Follow(Fighter fighter)
    {
        var isNew = fighter.State != _state || fighter.StateTime < _stateTime;
        var before = _state;
        _state = fighter.State;
        _stateTime = fighter.StateTime;
        if (!isNew)
        {
            return;
        }

        switch (fighter.State)
        {
            case FighterState.Dead:
                Act("Death_A", 0.9f);
                break;
            case FighterState.Dash when fighter.IsFoe:
                _isActing = false;
                break;
            case FighterState.Dash:
                Act("Dodge_Forward", 0.36f);
                break;
            case FighterState.Cast:
                Act("Spellcast_Shoot", fighter.StateDuration * 1.3f);
                break;
            case FighterState.Stunned when fighter.StateDuration < 100:
                Act("Hit_A", MathF.Min(0.7f, fighter.StateDuration));
                break;
            case FighterState.Recover when before == FighterState.Asleep && !fighter.IsBoss:
                Act(fighter.LiesDown ? "Skeletons_Awaken_Floor" : "Skeletons_Awaken_Standing", fighter.StateDuration);
                break;
            case FighterState.Prepare:
                var (clip, blow) = fighter.Attack switch
                {
                    FoeMove.Waltz => (fighter.Beat switch { 0 => "2H_Melee_Attack_Slice", 1 => "2H_Melee_Attack_Spin", _ => "2H_Melee_Attack_Chop" }, 0.45f),
                    FoeMove.Leap => ("Jump_Start", 0.95f),
                    FoeMove.Rays or FoeMove.Ring or FoeMove.Dark or FoeMove.Split or FoeMove.Mend => ("Spellcast_Raise", 0.7f),
                    FoeMove.Swing => ("2H_Melee_Attack_Slice", 0.45f),
                    FoeMove.Smash => ("2H_Melee_Attack_Chop", 0.5f),
                    FoeMove.Charge => ("Dodge_Backward", 0.9f),
                    FoeMove.Whirl => ("2H_Melee_Attack_Slice", 0.9f),
                    FoeMove.Harpoon => ("Throw", 0.5f),
                    FoeMove.Wave => ("2H_Melee_Attack_Chop", 0.5f),
                    FoeMove.Bolt when fighter.Kind == FighterKind.Harpooner => ("2H_Ranged_Shoot", 0.7f),
                    FoeMove.Bolt or FoeMove.Fan => ("Spellcast_Shoot", 0.45f),
                    FoeMove.Sweep => ("2H_Melee_Attack_Spin", 0.45f),
                    FoeMove.Call => ("Spellcast_Raise", 0.7f),
                    FoeMove.Step => ("Spellcast_Raise", 0.9f),
                    _ when fighter.LiesDown => ("Unarmed_Melee_Attack_Punch_A", 0.5f),
                    _ when fighter.Kind == FighterKind.Rogue => ("1H_Melee_Attack_Slice_Diagonal", 0.4f),
                    _ when fighter.Kind is FighterKind.Listener or FighterKind.Reflection or FighterKind.Boarder => ("Dualwield_Melee_Attack_Slice", 0.45f),
                    _ => ("1H_Melee_Attack_Chop", 0.45f)
                };
                // makes the blow of the picture land when the rules say so
                Act(clip, fighter.StateDuration / blow);
                break;
            case FighterState.Free or FighterState.Block when before is FighterState.Slash or FighterState.Dead or FighterState.Asleep:
                _isActing = false;
                break;
        }
    }
}
