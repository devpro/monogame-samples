using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace Rogue3D;

/// <summary>
/// Shows one creature: moves it smoothly from tile to tile, and picks its animation.
/// </summary>
public sealed class Actor
{
    private const float Speed = 1 / StepPace.StepTime;
    private const float LateDistance = 1.2f;
    private const float CorpseTime = 2.5f;

    private static readonly HashSet<string> s_hiddenParts =
        ["1H_Sword_Offhand", "2H_Sword", "Badge_Shield", "Rectangle_Shield", "Spike_Shield"];

    private readonly Animator _animator;
    private readonly GltfModel? _weapon;
    private readonly int _hand;
    private float _targetYaw;
    private float _deathTime;
    private bool _isActing;

    public Actor(Creature creature, GltfModel model, GltfModel? weapon, float scale)
    {
        Creature = creature;
        Position = GetTarget();
        Scale = scale;
        _animator = new Animator(model, "Idle");
        _weapon = weapon;
        _hand = weapon is null ? -1 : model.FindNode("handslot.r");
    }

    public Creature Creature { get; }

    public Vector3 Position { get; private set; }

    public float Yaw { get; private set; }

    public float Scale { get; }

    public bool IsDead { get; private set; }

    public bool IsGone => IsDead && _deathTime > CorpseTime;

    public void Strike(Creature target)
    {
        Face(target.Position - Creature.Position);
        Act("1H_Melee_Attack_Slice_Diagonal", 2);
    }

    public void Suffer()
    {
        if (!Creature.IsAlive)
        {
            IsDead = true;
            Act("Death_A", 1.3f);
        }
        else if (!_isActing)
        {
            Act("Hit_A", 1.6f);
        }
    }

    public void Update(float elapsed)
    {
        _deathTime += IsDead ? elapsed : 0;
        var offset = GetTarget() - Position;
        var distance = offset.Length();
        if (distance > 0.01f)
        {
            Face(new Point(Math.Sign(MathF.Round(offset.X * 2)), Math.Sign(MathF.Round(offset.Z * 2))));
            // goes faster when it is late, so that it never cuts through a wall
            var speed = distance > LateDistance ? Speed * distance * 1.5f : Speed;
            Position += offset * MathF.Min(1, speed * elapsed / distance);
        }

        _isActing &= !_animator.IsFinished;
        if (!_isActing && !IsDead)
        {
            _animator.Play(distance > 0.01f ? "Running_A" : "Idle", true, distance > 0.01f ? 1.4f : 1);
        }

        Yaw += MathHelper.WrapAngle(_targetYaw - Yaw) * (1 - MathF.Exp(-18 * elapsed));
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

    private void Face(Point direction)
    {
        if (direction != Point.Zero)
        {
            _targetYaw = MathF.Atan2(direction.X, direction.Y);
        }
    }

    private Vector3 GetTarget()
    {
        return new Vector3(Creature.Position.X, 0.03f, Creature.Position.Y);
    }
}
