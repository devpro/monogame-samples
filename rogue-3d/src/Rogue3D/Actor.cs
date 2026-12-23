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
        ["1H_Sword_Offhand", "2H_Sword", "Badge_Shield", "Rectangle_Shield", "Spike_Shield"];

    private readonly Animator _animator;
    private readonly GltfModel? _weapon;
    private readonly int _hand;
    private float _deathTime;
    private bool _isActing;

    public Actor(Creature creature, GltfModel model, GltfModel? weapon, float scale)
    {
        Creature = creature;
        Scale = scale;
        _animator = new Animator(model, "Idle");
        _weapon = weapon;
        _hand = weapon is null ? -1 : model.FindNode("handslot.r");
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

    /// <summary>
    /// Raises the weapon at a speed that makes the blow land when the rules say so.
    /// </summary>
    public void Prepare()
    {
        var (clip, strikeTime) = Creature.Kind switch
        {
            CreatureKind.Minion => ("Unarmed_Melee_Attack_Punch_A", 0.6f),
            CreatureKind.Rogue => ("1H_Melee_Attack_Slice_Diagonal", 0.42f),
            _ => ("1H_Melee_Attack_Chop", 0.5f)
        };
        Act(clip, strikeTime / Creature.Style.PrepareTime);
    }

    public void Suffer()
    {
        if (!Creature.IsAlive)
        {
            IsDead = true;
            Act("Death_A", 1.3f);
        }
        else if (!_isActing || Creature.State == CreatureState.Stunned)
        {
            Act("Hit_A", 1.6f);
        }
    }

    public void Update(bool isVisible, float elapsed)
    {
        Presence = MathHelper.Lerp(Presence, isVisible ? 1 : 0, 1 - MathF.Exp((isVisible ? -10 : -3) * elapsed));
        _deathTime += IsDead ? elapsed : 0;
        _isActing &= !_animator.IsFinished;
        if (!_isActing && !IsDead)
        {
            _animator.Play(Creature.IsMoving ? "Running_A" : "Idle", true, Creature.IsMoving ? 1.25f : 1);
        }

        var yaw = MathF.Atan2(Creature.Facing.X, Creature.Facing.Y);
        Yaw += MathHelper.WrapAngle(yaw - Yaw) * (1 - MathF.Exp(-18 * elapsed));
        _animator.Update(elapsed);
    }

    public void Draw(ModelRenderer renderer)
    {
        var world = Matrix.CreateScale(Scale) * Matrix.CreateRotationY(Yaw) * Matrix.CreateTranslation(Position);
        renderer.Draw(_animator.Model, _animator.Matrices, world, s_hiddenParts);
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
