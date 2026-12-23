using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace DungeonShooter;

/// <summary>
/// Shows one monster, with the animation of its state.
/// </summary>
public sealed class MonsterView
{
    private readonly Monster _monster;
    private readonly Animator _animator;
    private readonly GltfModel? _weapon;
    private readonly int _hand;
    private MonsterState? _shown;

    public MonsterView(Monster monster, Func<string, GltfModel> getModel)
    {
        _monster = monster;
        var (model, weapon) = monster.Kind switch
        {
            MonsterKind.Minion => ("Skeleton_Minion.glb", null),
            MonsterKind.Rogue => ("Skeleton_Rogue.glb", "Skeleton_Blade.gltf"),
            MonsterKind.Mage => ("Skeleton_Mage.glb", "Skeleton_Staff.gltf"),
            _ => ("Skeleton_Warrior.glb", "Skeleton_Axe.gltf")
        };
        _animator = new Animator(getModel($"skeletons/{model}"), "Skeletons_Inactive_Floor_Pose");
        _weapon = weapon is null ? null : getModel($"skeletons/{weapon}");
        _hand = _animator.Model.FindNode("handslot.r");
        Scale = monster.Kind switch
        {
            MonsterKind.King => 1.75f,
            MonsterKind.Warrior => 1.08f,
            _ => 0.95f
        };
    }

    public float Scale { get; }

    public Vector3 Position => new(_monster.Position.X, 0.05f, _monster.Position.Y);

    public void Update(float elapsed)
    {
        // starts an attack again when a second one follows at once
        var isNew = _shown != _monster.State || (_monster.State == MonsterState.Attacking && _monster.StateTime <= elapsed);
        if (isNew)
        {
            _shown = _monster.State;
            Show(_monster.State);
        }

        _animator.Update(elapsed);
    }

    public void Draw(ModelRenderer renderer)
    {
        // turns the model around, because it looks at +Z and a heading of zero at -Z
        var world = Matrix.CreateScale(Scale) * Matrix.CreateRotationY(_monster.Heading + MathHelper.Pi)
            * Matrix.CreateTranslation(Position);
        renderer.Draw(_animator.Model, _animator.Matrices, world);
        if (_weapon is not null)
        {
            renderer.Draw(_weapon, _weapon.RestMatrices, _animator.Matrices[_hand] * world);
        }
    }

    private void Show(MonsterState state)
    {
        switch (state)
        {
            case MonsterState.Rising:
                PlayFor("Skeletons_Awaken_Floor", Battle.RiseTime);
                break;
            case MonsterState.Chasing:
                var isMage = _monster.Kind == MonsterKind.Mage;
                _animator.Play(isMage ? "Walking_D_Skeletons" : "Running_A", true, isMage ? 1.3f : 1.1f);
                break;
            case MonsterState.Attacking:
                PlayFor(_monster.Kind is MonsterKind.Mage ? "Spellcast_Shoot" : "1H_Melee_Attack_Chop", Battle.AttackTime);
                break;
            case MonsterState.Hurt:
                _animator.Play("Hit_A", false, 1.8f);
                break;
            case MonsterState.Dead:
                _animator.Play("Death_A", false, 1.4f);
                break;
        }
    }

    private void PlayFor(string clip, float time)
    {
        _animator.Play(clip, false, _animator.Model.GetClip(clip).Duration / time);
    }
}
