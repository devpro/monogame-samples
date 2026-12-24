using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace Rogue3D;

/// <summary>
/// Shows one creature, and picks its animation.
/// </summary>
public sealed class Actor
{
    private const float CorpseTime = 2.5f;

    private static readonly HashSet<string> s_hiddenParts =
        ["1H_Sword_Offhand", "2H_Sword", "Badge_Shield", "Rectangle_Shield", "Spike_Shield", "Skeleton_Mage_Hat", "1H_Axe", "1H_Axe_Offhand",
            "Barbarian_Round_Shield", "Mug"];

    // shows the skull of an archer, so that it does not look like the skeletons with a blade
    private static readonly HashSet<string> s_archerHiddenParts = ["Skeleton_Rogue_Hood"];

    private readonly Animator _animator;
    private readonly GltfModel? _weapon;
    private readonly int _hand;
    private readonly int _head;
    private float _deathTime;
    private bool _isActing;
    private bool _isBlocking;

    public Actor(Creature creature, GltfModel model, GltfModel? weapon, float scale)
    {
        Creature = creature;
        Scale = scale;
        _animator = new Animator(model, "Idle");
        _weapon = weapon;
        _hand = weapon is null ? -1 : model.FindNode("handslot.r");
        _head = model.FindNode("head");
    }

    public Creature Creature { get; }

    public Vector3 Position => new(Creature.Position.X, 0.03f, Creature.Position.Y);

    public float Yaw { get; private set; }

    public float Scale { get; }

    /// <summary>
    /// Gets how visible the creature is, from 0 to 1. It fades, because a creature near a corner is seen and hidden at each step.
    /// </summary>
    public float Presence { get; private set; }

    public bool IsDead { get; private set; }

    public bool IsGone => IsDead && _deathTime > CorpseTime;

    /// <summary>
    /// Gets the place of the head, for the crown of the king.
    /// </summary>
    public Matrix Head => _animator.Matrices[_head] * World;

    private Matrix World => Matrix.CreateScale(Scale) * Matrix.CreateRotationY(Yaw) * Matrix.CreateTranslation(Position);

    public void Slash()
    {
        Act("1H_Melee_Attack_Slice_Diagonal", 2.6f);
    }

    public void Spin()
    {
        Act("2H_Melee_Attack_Spinning", 1.4f);
    }

    public void Dash()
    {
        Act("Dodge_Forward", 1.6f);
    }

    public void Block()
    {
        Act("Block_Hit", 1.5f);
    }

    /// <summary>
    /// Raises the weapon at a speed that makes the blow land when the rules say so.
    /// </summary>
    public void Prepare()
    {
        if (Creature.Move is { } move)
        {
            var (attack, blowTime) = move.Kind switch
            {
                BossMoveKind.Sweep => ("2H_Melee_Attack_Spin", 0.9f),
                BossMoveKind.Chop when Creature.Kind == CreatureKind.Reaver => ("2H_Melee_Attack_Chop", 0.8f),
                BossMoveKind.Charge => ("Cheer", 0.7f),
                BossMoveKind.Whirl => ("2H_Melee_Attack_Slice", 0.5f),
                BossMoveKind.Leap => ("1H_Melee_Attack_Jump_Chop", 0.45f),
                BossMoveKind.Cast => ("Spellcast_Shoot", 0.45f),
                BossMoveKind.Call => ("Spellcast_Raise", 1.1f),
                _ => ("1H_Melee_Attack_Chop", 0.5f)
            };
            Act(attack, blowTime / Creature.StateDuration);
            return;
        }

        if (Creature.Kind == CreatureKind.Archer)
        {
            return;
        }

        var (clip, strikeTime) = Creature.Kind switch
        {
            CreatureKind.Minion => ("Unarmed_Melee_Attack_Punch_A", 0.6f),
            CreatureKind.Rogue => ("1H_Melee_Attack_Slice_Diagonal", 0.42f),
            _ => ("1H_Melee_Attack_Chop", 0.5f)
        };
        Act(clip, strikeTime / Creature.Style.PrepareTime);
    }

    public void Shoot()
    {
        Act("1H_Ranged_Shoot", 1.2f);
    }

    public void Suffer()
    {
        if (!Creature.IsAlive)
        {
            IsDead = true;
            Act("Death_A", 1.3f);
        }
        else if (!Creature.IsBoss && (!_isActing || Creature.State == CreatureState.Stunned))
        {
            Act("Hit_A", 1.6f);
        }
    }

    public void Update(bool isVisible, float elapsed)
    {
        Presence = MathHelper.Lerp(Presence, isVisible ? 1 : 0, 1 - MathF.Exp((isVisible ? -10 : -3) * elapsed));
        _deathTime += IsDead ? elapsed : 0;
        var isBlocking = Creature.State == CreatureState.Blocking;
        // cuts the end of a slash, because the shield is already up in the rules
        _isActing &= !_animator.IsFinished && (_isBlocking || !isBlocking);
        _isBlocking = isBlocking;
        if (!_isActing && !IsDead && isBlocking)
        {
            _animator.Play("Blocking", true);
        }
        else if (!IsDead && GetPose() is { } pose)
        {
            _isActing = false;
            _animator.Play(pose.Clip, true, pose.Speed);
        }
        else if (!_isActing && !IsDead)
        {
            _animator.Play(Creature.IsMoving ? "Running_A" : "Idle", true, Creature.IsMoving ? 1.25f : 1);
        }

        var yaw = MathF.Atan2(Creature.Facing.X, Creature.Facing.Y);
        Yaw += MathHelper.WrapAngle(yaw - Yaw) * (1 - MathF.Exp(-18 * elapsed));
        _animator.Update(elapsed);
    }

    /// <summary>
    /// Gets the animation of a state that lasts, such as a charge or an aim.
    /// </summary>
    private (string Clip, float Speed)? GetPose()
    {
        return Creature switch
        {
            { Kind: CreatureKind.Archer, State: CreatureState.Preparing } => ("1H_Ranged_Aiming", 1),
            { Kind: CreatureKind.Reaver, State: CreatureState.Dashing } => ("Running_B", 1.9f),
            { Kind: CreatureKind.Reaver, State: CreatureState.Spinning } => ("2H_Melee_Attack_Spinning", 1.5f),
            { Kind: CreatureKind.Reaver, State: CreatureState.Stunned } => ("Sit_Floor_Idle", 1),
            _ => null
        };
    }

    public void Draw(ModelRenderer renderer)
    {
        var world = World;
        renderer.Draw(_animator.Model, _animator.Matrices, world, Creature.Kind == CreatureKind.Archer ? s_archerHiddenParts : s_hiddenParts);
        if (_weapon is not null)
        {
            renderer.Draw(_weapon, _weapon.RestMatrices, _animator.Matrices[_hand] * world);
        }
    }

    private void Act(string clip, float speed)
    {
        _isActing = true;
        _animator.Play(clip, false, speed);
    }
}
