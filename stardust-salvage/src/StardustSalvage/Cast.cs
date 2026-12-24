using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit;
using SampleKit.Models;

namespace StardustSalvage;

/// <summary>
/// Draws the hero, the friends, the enemies and the bosses with their models.
/// </summary>
public sealed class Cast : IDisposable
{
    private static readonly HashSet<string> s_glass = ["Glass"];
    private static readonly HashSet<string> s_titanHidden = ["Head"];

    private readonly ModelRenderer _renderer;
    private readonly ConditionalWeakTable<Target, Animator> _animators = [];
    private readonly Rig _robot;
    private readonly Rig _dot;
    private readonly Rig _grunt;
    private readonly Rig _beetle;
    private readonly Rig _bee;
    private readonly Rig _brute;
    private readonly Rig _shark;
    private readonly Rig _saucer;
    private readonly Rig _titan;
    private readonly Rig _grasp;
    private readonly Rig _rocket;
    private readonly Rig _mushroom;
    private readonly Rig _barrel;
    private readonly Rig _blaster;
    private readonly Rig _repeater;
    private readonly Creature _crab;
    private readonly Creature _snail;
    private readonly Creature _bear;
    private readonly Creature _dragon;
    private readonly Creature _owl;
    private readonly Animator _hero;
    private readonly Animator _friend;
    private readonly int[] _arm;
    private readonly int _shoulder;
    private readonly int _hand;
    private readonly int _neck;
    private float _aim;

    public Cast(GraphicsDevice device, string folder)
    {
        _renderer = new ModelRenderer(device);
        // reads the models together, because the bosses have large files
        Rig Load(string path, float size, bool isHeight = true, float turn = MathHelper.Pi, bool isCentered = false, string? pose = null, bool hasAxis = false)
        {
            return new Rig(Path.Combine(folder, path), size, isHeight, turn, isCentered, pose, hasAxis);
        }

        var tasks = new Func<Rig>[]
        {
            () => Load("robot/RobotExpressive.glb", 1.75f, pose: "Idle"),
            () => Load("gdquest/gobot.glb", 1.35f, pose: "Idle"),
            () => Load("gdquest/gdbot.glb", 1.7f, pose: "Idle"),
            () => Load("gdquest/beetle_bot.glb", 1.15f, pose: "idle"),
            () => Load("gdquest/bee_bot.glb", 1.1f, isCentered: true, pose: "Idle"),
            () => Load("godot/red_robot.glb", 2.6f, pose: "Idle-cycle"),
            () => Load("babylon/shark.glb", 12, false, isCentered: true, pose: "swimming"),
            () => Load("babylon/ufo.glb", 8.4f, false, isCentered: true, pose: "hover", hasAxis: true),
            () => Load("robot/RobotExpressive.glb", 8.6f, pose: "Idle"),
            () => Load("babylon/alien.glb", 1),
            () => Load("polygonal/Colony_Rocket_Art.glb", 8.5f),
            () => Load("polygonal/Colony_Mushroom_Art.glb", 1),
            () => Load("babylon/ExplodingBarrel.glb", 1.25f),
            () => Load("shooter/blaster.glb", 0.85f, false, isCentered: true),
            () => Load("shooter/blaster-repeater.glb", 1, false, isCentered: true),
            () => Load("polygonal/030_Crabylon_Art.glb", 9.6f, false),
            () => Load("polygonal/031_Snailus_Art.glb", 4.4f),
            () => Load("polygonal/003_Hexabear_Art.glb", 4.8f),
            () => Load("polygonal/021_Rhomgon_Art.glb", 9, false),
            () => Load("polygonal/028_Hexowl_Art.glb", 8.6f, false)
        };
        var rigs = tasks.AsParallel().AsOrdered().Select(task => task()).ToArray();
        (_robot, _dot, _grunt, _beetle, _bee, _brute, _shark, _saucer) = (rigs[0], rigs[1], rigs[2], rigs[3], rigs[4], rigs[5], rigs[6], rigs[7]);
        (_titan, _grasp, _rocket, _mushroom, _barrel, _blaster, _repeater) = (rigs[8], rigs[9], rigs[10], rigs[11], rigs[12], rigs[13], rigs[14]);
        (_crab, _snail, _bear, _dragon, _owl) = (new(rigs[15]), new(rigs[16]), new(rigs[17]), new(rigs[18]), new(rigs[19]));
        _hero = new Animator(_robot.Model, "Idle");
        _friend = new Animator(_dot.Model, "Idle");
        _shoulder = _robot.Model.FindNode("UpperArm.R");
        _hand = _robot.Model.FindNode("Palm2.R");
        _neck = _robot.Model.FindNode("Neck");
        _arm = [.. Enumerable.Range(0, _robot.Model.Nodes.Count).Where(IsInArm)];
    }

    public void Dispose()
    {
        _renderer.Dispose();
    }

    public void Begin(Matrix view, Matrix projection, Look look)
    {
        _renderer.Begin(view, projection);
        _renderer.SetFog(look.Horizon, look.FogStart, look.FogEnd);
        _renderer.SetLight(look.Ambient * 0.95f, look.Sun * 1.35f, look.SunWay);
        _renderer.Paint = null;
    }

    public void Update(Mission mission, bool isFiring, float elapsed)
    {
        UpdateHero(mission, elapsed);
        _friend.Update(elapsed);
        var isRaised = isFiring || mission.Profile.Current is null ? isFiring : mission.Aimed is not null && mission.IsFighting;
        _aim = MathHelper.Lerp(_aim, isRaised && mission.Hero.StrikeLeft <= 0 && !mission.IsDown ? 1 : 0, 1 - MathF.Exp(-16 * elapsed));
        foreach (var foe in mission.Foes.Where(foe => foe.Kind != FoeKind.Target))
        {
            var animator = _animators.GetValue(foe, _ => CreateAnimator(foe));
            Choose(animator, foe);
            animator.Update(elapsed);
        }

        if (mission.Boss is { } boss and not Guardian)
        {
            var animator = _animators.GetValue(boss, _ => boss switch
            {
                SandShark => new Animator(_shark.Model, "swimming"),
                Saucer => new Animator(_saucer.Model, "hover"),
                _ => new Animator(_titan.Model, "Walking")
            });
            Choose(animator, boss);
            animator.Update(elapsed);
        }
    }

    /// <summary>
    /// Moves the hero and his friend on a screen where nothing is played.
    /// </summary>
    public void Pose(string hero, string friend, float elapsed)
    {
        _hero.Play(hero, true);
        _friend.Play(friend, true);
        _hero.Update(elapsed);
        _friend.Update(elapsed);
        _aim = 0;
    }

    public void DrawHero(Hero hero, Weapon? weapon, Vector3 look, float time)
    {
        var world = _robot.GetWorld(Matrix.CreateRotationX(hero.Rail is null ? 0 : -0.12f) * Matrix.CreateRotationY(hero.Heading) * Matrix.CreateTranslation(hero.Position));
        var matrices = _hero.Matrices;
        if (_aim > 0.02f && weapon is not null)
        {
            matrices = RaiseArm(matrices, world, look);
        }

        _renderer.Draw(_robot.Model, matrices, world);
        if (weapon is null || hero.StrikeLeft > 0)
        {
            return;
        }

        // holds the weapon by the hand, and turns it to the target with the arm
        var hand = Vector3.Transform(Vector3.Zero, matrices[_hand] * world);
        var way = Vector3.Normalize(Vector3.Lerp(hero.Facing + new Vector3(0, -0.6f, 0), look, _aim));
        var turn = Matrix.CreateWorld(hand + (way * 0.22f) + new Vector3(0, 0.05f, 0), way, Vector3.Up);
        var isLarge = weapon.Kind is WeaponKind.Swarm or WeaponKind.Comet or WeaponKind.Popper;
        var rig = isLarge ? _repeater : _blaster;
        // mixes the color of the weapon with its picture, so that the six are told apart
        var tint = Vector3.Lerp(Vector3.One, weapon.Spec.Color.ToVector3() * 1.3f, 0.75f);
        _renderer.Paint = _ => tint;
        _renderer.Draw(rig.Model, rig.Model.RestMatrices, rig.GetWorld(Matrix.CreateScale(1 + (0.06f * weapon.Level) + (weapon.Kind == WeaponKind.Comet ? 0.3f : 0)) * turn));
        _renderer.Paint = null;
    }

    public void DrawFriend(Vector3 place, float heading, string clip = "Idle")
    {
        _friend.Play(clip, true);
        _renderer.Draw(_dot.Model, _friend.Matrices, _dot.GetWorld(place, heading));
    }

    public void DrawRocket(Vector3 place, float heading, float lift = 0)
    {
        _renderer.Draw(_rocket.Model, _rocket.Model.RestMatrices, _rocket.GetWorld(place + new Vector3(0, lift, 0), heading));
    }

    public void DrawMushroom(Vector3 place, float heading, float size)
    {
        _renderer.Draw(_mushroom.Model, _mushroom.Model.RestMatrices, _mushroom.GetWorld(place, heading, size));
    }

    public void DrawBarrel(Vector3 place)
    {
        _renderer.Draw(_barrel.Model, _barrel.Model.RestMatrices, _barrel.GetWorld(place, place.X));
    }

    public void DrawFoe(Foe foe, float time)
    {
        if (foe.Kind == FoeKind.Target)
        {
            return;
        }

        var animator = _animators.GetValue(foe, _ => CreateAnimator(foe));
        // shows a hit by the shape of the body, because a flash is hard on the eyes
        var hit = MathF.Max(0, 1 - (foe.SinceHit * 7));
        var gone = foe.IsAlive ? 1 : MathHelper.Clamp((1.3f - foe.DownTime) * 3, 0.01f, 1);
        var size = new Vector3(1 + (0.13f * hit), 1 - (0.13f * hit), 1 + (0.13f * hit)) * gone;
        var dance = foe.DanceLeft > 0 ? MathF.Sin((time * 9) + foe.Phase) : 0;
        var world = Matrix.CreateScale(size) * Matrix.CreateRotationZ(dance * 0.22f)
            * Matrix.CreateRotationY(foe.Heading + (dance * 0.7f)) * Matrix.CreateTranslation(foe.Position + new Vector3(0, (MathF.Abs(dance) * 0.35f) + (foe.Kind == FoeKind.Drone ? foe.Spec.Middle - (foe.DownTime * foe.DownTime * 3) : 0), 0));
        var rig = GetRig(foe.Kind);
        if (foe.Kind == FoeKind.Brute)
        {
            _renderer.Paint = part => part.Color.X < 0.1f ? new Vector3(0.12f, 0.1f, 0.14f) : new Vector3(0.58f, 0.25f, 0.23f);
        }
        else if (foe.Kind == FoeKind.Grunt)
        {
            // gives the soldiers of the magnate a dress that is not the color of a friend
            _renderer.Paint = part => part.Emissive != Vector3.Zero ? part.Color : new Vector3(0.86f, 0.56f, 0.52f);
        }

        _renderer.Draw(rig.Model, animator.Matrices, rig.GetWorld(world), s_glass);
        _renderer.Paint = null;
        if (foe is { Kind: FoeKind.Grunt, IsAlive: true })
        {
            var forward = foe.GetForward();
            var right = new Vector3(-forward.Z, 0, forward.X);
            var place = foe.Position + new Vector3(0, 0.85f, 0) + (forward * (0.45f - (0.12f * MathF.Max(0, 1 - (foe.SinceAttack * 5))))) + (right * 0.32f);
            _renderer.Draw(_blaster.Model, _blaster.Model.RestMatrices, _blaster.GetWorld(place, foe.Heading));
        }
    }

    private void DrawGuardian(Guardian guardian, float time)
    {
        var (creature, middle) = guardian switch
        {
            ClawKing => (_crab, 1.2f),
            ShellRoller => (_snail, 2.2f),
            SnowBear => (_bear, 2.2f),
            StormDragon => (_dragon, 1.6f),
            _ => (_owl, 1.6f)
        };
        var hit = MathF.Max(0, 1 - (guardian.SinceHit * 7)) * 0.03f;
        // sits down and becomes calm at the end, because the hero sets it free and does not destroy it
        var calm = guardian.IsAlive ? 0 : MathHelper.Clamp(guardian.DownTime, 0, 1);
        var dance = guardian.DanceLeft > 0 ? 0.12f * MathF.Sin(time * 8) : 0;
        var world = Matrix.CreateScale(1 + hit, 1 - hit - (0.12f * calm), 1 + hit) * Matrix.CreateTranslation(0, -middle, 0) * Matrix.CreateRotationX(guardian.IsAlive ? guardian.Pitch : 0)
            * Matrix.CreateRotationZ(((1 - calm) * guardian.Roll) + dance) * Matrix.CreateRotationY(guardian.Heading) * Matrix.CreateTranslation(guardian.Position + new Vector3(0, middle, 0));
        if (guardian is NightOwl owl)
        {
            var sight = MathHelper.Lerp(0.16f, 1.15f, owl.IsAlive ? owl.Sight : 1);
            _renderer.Paint = _ => new Vector3(sight);
        }

        if (guardian is ClawKing)
        {
            // makes the strong red of the shell softer
            _renderer.Paint = _ => new Vector3(0.8f, 0.95f, 0.95f);
        }

        _renderer.Draw(creature.Rig.Model, creature.GetPose(guardian, guardian.IsAlive ? time : 0), creature.Rig.GetWorld(world));
        _renderer.Paint = null;
    }

    public void DrawBoss(Boss boss, float time)
    {
        if (boss is Guardian guardian)
        {
            DrawGuardian(guardian, time);
            return;
        }

        var animator = _animators.GetValue(boss, _ => new Animator(_titan.Model, "Walking"));
        var hit = MathF.Max(0, 1 - (boss.SinceHit * 7)) * 0.03f;
        var gone = boss.IsAlive ? 1 : MathHelper.Clamp((3 - boss.DownTime) * 0.8f, 0.01f, 1);
        var scale = Matrix.CreateScale((1 + hit) * gone, (1 - hit) * gone, (1 + hit) * gone);
        switch (boss)
        {
            case SandShark shark:
                // lets only the back and the fin out of the sand
                var height = MathHelper.Lerp(1.3f, -0.55f, shark.Depth);
                var roll = shark.State == SandShark.Mode.Stunned ? 0.5f + (0.12f * MathF.Sin(time * 5)) : 0;
                _renderer.Paint = _ => new Vector3(1.35f, 1.16f, 1);
                _renderer.Draw(_shark.Model, animator.Matrices, _shark.GetWorld(
                    scale * Matrix.CreateRotationZ(roll) * Matrix.CreateRotationX(shark.Pitch) * Matrix.CreateRotationY(shark.Heading) * Matrix.CreateTranslation(shark.Position + new Vector3(0, height, 0))));
                break;
            case Saucer saucer:
                var tilt = saucer.State == Saucer.Mode.Fallen ? 0.24f : 0.06f * MathF.Sin(time * 1.3f);
                _renderer.Paint = _ => new Vector3(1.5f, 1.4f, 1.6f);
                _renderer.Draw(_saucer.Model, animator.Matrices, _saucer.GetWorld(scale * Matrix.CreateRotationY(saucer.Heading) * Matrix.CreateRotationZ(tilt) * Matrix.CreateTranslation(saucer.Position)));
                break;
            default:
                var world = _titan.GetWorld(scale * Matrix.CreateRotationY(boss.Heading) * Matrix.CreateTranslation(boss.Position));
                _renderer.Paint = part => part.Color.X > 0.5f ? new Vector3(0.36f, 0.27f, 0.47f) : part.Color.X > 0.2f ? new Vector3(0.68f, 0.55f, 0.32f) : new Vector3(0.08f, 0.07f, 0.1f);
                _renderer.Draw(_titan.Model, animator.Matrices, world, s_titanHidden);
                _renderer.Paint = null;
                _renderer.Paint = _ => new Vector3(1.9f, 1.85f, 1.8f);
                var neck = Vector3.Transform(Vector3.Zero, animator.Matrices[_neck] * world);
                _renderer.Draw(_grasp.Model, _grasp.Model.RestMatrices, _grasp.GetWorld(scale * Matrix.CreateScale(3.3f) * Matrix.CreateRotationY(boss.Heading) * Matrix.CreateTranslation(neck + new Vector3(0, -0.45f, 0))));
                break;
        }

        _renderer.Paint = null;
    }

    /// <summary>
    /// Draws the face of the one who speaks, for the panel of a talk.
    /// </summary>
    public void DrawPortrait(Speaker speaker, float time)
    {
        var view = Matrix.CreateLookAt(new Vector3(0, 0, 3.1f), Vector3.Zero, Vector3.Up);
        _renderer.Begin(view, Matrix.CreatePerspectiveFieldOfView(0.5f, 1, 0.1f, 20));
        _renderer.SetFog(Color.Black, 50, 60);
        _renderer.SetLight(new Vector3(0.62f), new Vector3(0.6f, 0.54f, 0.48f), new Vector3(-0.4f, -0.5f, -0.8f));
        var turn = Matrix.CreateRotationX(0.05f * MathF.Sin(time * 3.1f)) * Matrix.CreateRotationY(MathHelper.Pi + 0.25f + (0.12f * MathF.Sin(time * 1.3f)));
        switch (speaker)
        {
            case Speaker.Grasp:
                _renderer.Paint = _ => new Vector3(1.6f);
                _renderer.Draw(_grasp.Model, _grasp.Model.RestMatrices, _grasp.GetWorld(Matrix.CreateScale(1.45f) * Matrix.CreateTranslation(0, -0.82f, 0) * turn));
                _renderer.Paint = null;
                break;
            case Speaker.Dot:
                _renderer.Draw(_dot.Model, _friend.Matrices, _dot.GetWorld(Matrix.CreateScale(1.2f) * Matrix.CreateTranslation(0, -1.1f, 0) * turn));
                break;
            default:
                _renderer.Draw(_robot.Model, _hero.Matrices, _robot.GetWorld(Matrix.CreateScale(0.98f) * Matrix.CreateTranslation(0, -1.28f, 0) * turn));
                break;
        }
    }

    private static void Choose(Animator animator, Foe foe)
    {
        var isDancing = foe.DanceLeft > 0;
        switch (foe.Kind)
        {
            case FoeKind.Grunt when !foe.IsAlive:
                animator.Play("ground_impact", false);
                break;
            case FoeKind.Grunt:
                animator.Play(foe.IsMoving && !isDancing ? "run" : "Idle", true, isDancing ? 3 : 1);
                break;
            case FoeKind.Beetle when !foe.IsAlive:
                animator.Play("poweroff", false, 1.5f);
                break;
            case FoeKind.Beetle:
                animator.Play(foe.WindUp > 0 || foe.SinceAttack < 0.3f ? "headbutt" : foe.IsMoving ? "walk" : isDancing ? "Bob" : "idle", true, foe.IsMoving ? 1.7f : 1);
                break;
            case FoeKind.Drone when !foe.IsAlive:
                animator.Play("power_off", false);
                break;
            case FoeKind.Drone:
                animator.Play(foe.WindUp > 0 || foe.SinceAttack < 0.4f ? "spit_attack" : "Idle", true);
                break;
            case FoeKind.Brute when !foe.IsAlive:
                animator.Play("Damage_heavy", false);
                break;
            case FoeKind.Brute:
                animator.Play(foe.WindUp > 0 ? "Damage_take1" : foe.IsMoving ? "Walk-cycle" : "Idle-cycle", true, foe.IsMoving ? 2.4f : 1);
                break;
        }
    }

    private static void Choose(Animator animator, Boss boss)
    {
        switch (boss)
        {
            case SandShark shark:
                animator.Play(shark.State == SandShark.Mode.Leap ? "bite" : "swimming", true, shark.State == SandShark.Mode.Rush ? 1.8f : 1);
                break;
            case Titan titan when !titan.IsAlive:
                animator.Play("Death", false, 0.5f);
                break;
            case Titan { DanceLeft: > 0 }:
                animator.Play("Dance", true);
                break;
            case Titan titan:
                switch (titan.State)
                {
                    case Titan.Mode.Walk:
                        animator.Play("Walking", true, 1.1f);
                        break;
                    case Titan.Mode.Slam:
                        // starts the blow again for each wave
                        if (titan.Since < 0.03f || !IsPlaying("Punch"))
                        {
                            animator.Play("Punch", false, 0.8f);
                        }

                        break;
                    case Titan.Mode.Leap:
                        if (!IsPlaying("Jump"))
                        {
                            animator.Play("Jump", false, 0.42f);
                        }

                        break;
                    case Titan.Mode.Rockets:
                        animator.Play("Wave", true, 1.2f);
                        break;
                    case Titan.Mode.Tired:
                        if (!IsPlaying("Sitting"))
                        {
                            animator.Play("Sitting", false);
                        }

                        break;
                    default:
                        animator.Play("Yes", true);
                        break;
                }

                break;
        }

        bool IsPlaying(string clip)
        {
            return animator.ClipName == clip;
        }
    }

    private Animator CreateAnimator(Foe foe)
    {
        return new Animator(GetRig(foe.Kind).Model, foe.Kind switch { FoeKind.Beetle => "idle", FoeKind.Brute => "Idle-cycle", _ => "Idle" });
    }

    private Rig GetRig(FoeKind kind)
    {
        return kind switch { FoeKind.Grunt => _grunt, FoeKind.Beetle => _beetle, FoeKind.Brute => _brute, _ => _bee };
    }

    private void UpdateHero(Mission mission, float elapsed)
    {
        var hero = mission.Hero;
        var speed = new Vector2(hero.Velocity.X, hero.Velocity.Z).Length();
        if (mission.IsDown)
        {
            if (_hero.ClipName != "Death")
            {
                _hero.Play("Death", false);
            }
        }
        else if (hero.HasStruck)
        {
            _hero.Play("Punch", false, 2.1f);
        }
        else if (hero.StrikeLeft <= 0)
        {
            if (hero.Rail is not null)
            {
                _hero.Play("Standing", true);
            }
            else if (!hero.IsGrounded)
            {
                if (hero.HasJumped || _hero.ClipName != "Jump")
                {
                    _hero.Play("Jump", false, 1.1f);
                }
            }
            else
            {
                _hero.Play(speed > 5 ? "Running" : speed > 0.8f ? "Walking" : "Idle", true, speed > 5 ? speed / 6.2f : speed > 0.8f ? 1.5f : 1);
            }
        }

        _hero.Update(elapsed);
    }

    /// <summary>
    /// Turns the right arm around its shoulder, until the hand points at the target.
    /// </summary>
    private Matrix[] RaiseArm(Matrix[] matrices, Matrix world, Vector3 look)
    {
        var raised = (Matrix[])matrices.Clone();
        var shoulder = Vector3.Transform(Vector3.Zero, matrices[_shoulder]);
        var from = Vector3.Normalize(Vector3.Transform(Vector3.Zero, matrices[_hand]) - shoulder);
        var to = Vector3.Normalize(Vector3.TransformNormal(look, Matrix.Invert(world)));
        var axis = Vector3.Cross(from, to);
        if (axis.LengthSquared() < 0.0001f)
        {
            return raised;
        }

        var angle = MathF.Acos(MathHelper.Clamp(Vector3.Dot(from, to), -1, 1)) * _aim;
        var turn = Matrix.CreateTranslation(-shoulder) * Matrix.CreateFromAxisAngle(Vector3.Normalize(axis), angle) * Matrix.CreateTranslation(shoulder);
        foreach (var node in _arm)
        {
            raised[node] = matrices[node] * turn;
        }

        return raised;
    }

    private bool IsInArm(int node)
    {
        for (var parent = node; parent >= 0; parent = _robot.Model.Nodes[parent].Parent)
        {
            if (parent == _shoulder)
            {
                return true;
            }
        }

        return false;
    }
}
