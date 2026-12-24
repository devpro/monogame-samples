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

    // holds the friends with a quest in the order of the numbers of the worlds, with their height and the bone of their arm
    private static readonly (string File, float Height, string? Arm)[] s_helpers =
    [
        ("046_Mushroomy", 1.35f, "Arm"), ("051_Cacturnion", 1.7f, null), ("047_Peacolion", 1.9f, null), ("060_Polypug", 1.15f, null), ("049_Turtlelion", 1.6f, "arm.001"),
        ("041_Beaveriangle", 1.5f, "arm"),
        ("053_Penguiton", 1.7f, "Arm"), ("039_Mousylon", 1.45f, "arm.001"), ("015_Slothocto", 1.7f, "Arm"), ("058_Symbbit", 1.9f, "Arm"), ("029_Monkeylon", 1.4f, null),
        ("043_Firellama", 1.7f, null)
    ];

    // is the time that a boss stands after its last hit
    private const float BossStand = 1.1f;

    private readonly ModelRenderer _renderer;
    private readonly ConditionalWeakTable<Target, Animator> _animators = [];
    private readonly Rig _robot;
    private readonly Rig _dot;
    private readonly Rig _grunt;
    private readonly Rig _beetle;
    private readonly Rig _bee;
    private readonly Rig _brute;
    private readonly byte[] _bruteSkin;
    private readonly Rig _shark;
    private readonly Rig _saucer;
    private readonly Rig _titan;
    private readonly Rig _grasp;
    private readonly Rig _mushroom;
    private readonly Rig _barrel;
    private readonly Rig _blaster;
    private readonly Rig _repeater;
    private readonly Hammer _hammer = new();
    private readonly Rig[] _animals;
    private readonly Creature _crab;
    private readonly Creature _snail;
    private readonly Creature _bear;
    private readonly Creature _dragon;
    private readonly Creature _owl;
    private readonly Creature _frog;
    private readonly Creature _elephant;
    private readonly Creature _salamander;
    private readonly Creature[] _helpers;
    private readonly HeroBody _hero;
    private readonly Animator _friend;
    private readonly int _neck;
    private readonly Wreck _wreck;
    private readonly HashSet<Target> _broken = [];
    private Mission? _mission;
    private bool _isStriking;

    public Cast(GraphicsDevice device, string folder)
    {
        _renderer = new ModelRenderer(device);
        _wreck = new Wreck(device, _renderer.GetTexture);
        // reads the models together, because the bosses have large files
        Rig Load(string path, float size, bool isHeight = true, float turn = MathHelper.Pi, bool isCentered = false, string? pose = null, bool hasAxis = false)
        {
            return new Rig(Path.Combine(folder, path), size, isHeight, turn, isCentered, pose, hasAxis);
        }

        Func<Rig>[] tasks =
        [
            () => Load("godot/player.glb", 1.8f, pose: "Idle-cycle"),
            () => Load("gdquest/gobot.glb", 1.35f, pose: "Idle"),
            () => Load("gdquest/gdbot.glb", 1.7f, pose: "Idle"),
            () => Load("gdquest/beetle_bot.glb", 1.15f, pose: "idle"),
            () => Load("gdquest/bee_bot.glb", 1.1f, isCentered: true, pose: "Idle"),
            () => Load("godot/red_robot.glb", 2.6f, pose: "Idle-cycle"),
            () => Load("babylon/shark.glb", 12, false, isCentered: true, pose: "swimming"),
            () => Load("babylon/ufo.glb", 8.4f, false, isCentered: true, pose: "hover", hasAxis: true),
            () => Load("robot/RobotExpressive.glb", 8.6f, pose: "Idle"),
            () => Load("babylon/alien.glb", 1),
            () => Load("polygonal/Colony_Mushroom_Art.glb", 1),
            () => Load("babylon/ExplodingBarrel.glb", 1.25f),
            () => Load("shooter/blaster.glb", 0.85f, false, isCentered: true),
            () => Load("shooter/blaster-repeater.glb", 1, false, isCentered: true),
            () => Load("polygonal/030_Crabylon_Art.glb", 9.6f, false),
            () => Load("polygonal/031_Snailus_Art.glb", 4.4f),
            () => Load("polygonal/003_Hexabear_Art.glb", 4.8f),
            () => Load("polygonal/021_Rhomgon_Art.glb", 9, false),
            () => Load("polygonal/028_Hexowl_Art.glb", 8.6f, false),
            () => Load("polygonal/005_Pentachick_Art.glb", 0.55f),
            () => Load("polygonal/004_Xenguin_Art.glb", 0.85f),
            () => Load("polygonal/013_Octogecko_Art.glb", 1.1f, false),
            () => Load("polygonal/014_Penturtlen_Art.glb", 0.65f),
            () => Load("polygonal/022_Triplicoon_Art.glb", 0.75f),
            () => Load("polygonal/019_Boargram_Art.glb", 0.8f),
            () => Load("kaykit/Mage.glb", 2),
            () => Load("polygonal/048_Frogaxon_Art.glb", 4.4f),
            () => Load("polygonal/027_Rombophant_Art.glb", 5),
            () => Load("polygonal/023_Titanoboo_Art.glb", 11, false),
            .. s_helpers.Select(helper => (Func<Rig>)(() => Load($"polygonal/{helper.File}_Art.glb", helper.Height)))
        ];
        var rigs = tasks.AsParallel().AsOrdered().Select(task => task()).ToArray();
        (_robot, _dot, _grunt, _beetle, _bee, _brute, _shark, _saucer) = (rigs[0], rigs[1], rigs[2], rigs[3], rigs[4], rigs[5], rigs[6], rigs[7]);
        (_titan, _grasp, _mushroom, _barrel, _blaster, _repeater) = (rigs[8], rigs[9], rigs[10], rigs[11], rigs[12], rigs[13]);
        (_crab, _snail, _bear, _dragon, _owl) = (new(rigs[14]), new(rigs[15]), new(rigs[16]), new(rigs[17]), new(rigs[18]));
        (_frog, _elephant, _salamander) = (new(rigs[26]), new(rigs[27]), new(rigs[28]));
        _helpers = [.. rigs[29..].Select(rig => new Creature(rig))];
        _animals = rigs[19..25];
        _hero = new HeroBody(device, _robot, rigs[25].Model, Path.Combine(folder, "godot", "textures"));
        _bruteSkin = File.ReadAllBytes(Path.Combine(folder, "godot", "textures", "red_robot_albedo.png"));
        // reads the skin now, because a large picture takes longer than a frame
        _renderer.GetTexture(_bruteSkin);
        _friend = new Animator(_dot.Model, "Idle");
        _neck = _titan.Model.FindNode("Neck");
        _wreck.Prepare([_grunt.Model, _beetle.Model, _bee.Model, _brute.Model, _shark.Model, _saucer.Model, _titan.Model]);
    }

    public void Dispose()
    {
        _renderer.Dispose();
        _hero.Dispose();
        _wreck.Dispose();
    }

    public void Begin(Matrix view, Matrix projection, Look look)
    {
        _renderer.Begin(view, projection);
        _renderer.SetFog(look.Horizon, look.FogStart, look.FogEnd);
        _renderer.SetLight(look.Ambient * 0.95f, look.Sun * 1.35f, look.SunWay);
        _renderer.Paint = null;
        _hero.Begin(view, projection);
        _hammer.IsGolden = _mission?.Profile.HasGoldenHammer == true;
        _hammer.SetLight(look.Ambient * 1.1f, look.Sun, look.SunWay, Matrix.Invert(view).Translation);
        _hero.SetFog(look.Horizon, look.FogStart, look.FogEnd);
        _hero.SetLight(look.Ambient * 1.1f, look.Sun * 1.3f, look.SunWay);
    }

    public void Update(Mission mission, bool isFiring, float elapsed)
    {
        _friend.Update(elapsed);
        var isArmed = mission.Profile.Current is not null;
        _hero.Update(mission.Hero, mission.IsDown, isArmed, isArmed && (isFiring || mission.AimPoint is not null || (mission.Aimed is not null && mission.IsFighting)), elapsed);
        foreach (var foe in mission.Foes.Where(foe => foe.Kind != FoeKind.Target))
        {
            var animator = _animators.GetValue(foe, _ => CreateAnimator(foe));
            Choose(animator, foe);
            animator.Update(elapsed);
        }

        if (mission.Boss is { } boss and not Guardian)
        {
            var animator = GetAnimator(boss);
            Choose(animator, boss);
            animator.Update(elapsed);
        }

        BreakLosers(mission, elapsed);
    }

    /// <summary>
    /// Moves the hero and his friend on a screen where nothing is played.
    /// </summary>
    public void Pose(string hero, string friend, float elapsed)
    {
        _hero.Pose(hero, elapsed);
        _friend.Play(friend, true);
        _friend.Update(elapsed);
    }

    public void DrawHero(Hero hero, Weapon? weapon, Vector3 look, float time)
    {
        _hero.Draw(hero, look);
        _isStriking = hero.StrikeLeft > 0;
        if (weapon is null)
        {
            return;
        }

        // holds the weapon by the hand, and turns it to the target with the arm
        var way = Vector3.Normalize(Vector3.Lerp(_hero.HandWay, look, _hero.Aim));
        var turn = Matrix.CreateWorld(_hero.Hand + (way * 0.24f) + new Vector3(0, 0.05f, 0), way, Vector3.Up);
        if (_isStriking)
        {
            // puts the weapon on the back while both hands hold the hammer
            var pack = _hero.Pack;
            turn = Matrix.CreateWorld(pack.Translation + (pack.Backward * 0.2f) + (pack.Down * 0.14f), Vector3.Normalize((pack.Down * 0.75f) + (pack.Left * 0.6f)), pack.Backward);
        }

        var rig = IsLarge(weapon.Kind) ? _repeater : _blaster;
        // mixes the color of the weapon with its picture, so that the six are told apart
        var tint = GetTint(weapon.Spec);
        _renderer.Paint = _ => tint;
        _renderer.Draw(rig.Model, rig.Model.RestMatrices, rig.GetWorld(Matrix.CreateScale(1 + (0.06f * weapon.Level) + (weapon.Kind == WeaponKind.Comet ? 0.3f : 0)) * turn));
        _renderer.Paint = null;
    }

    /// <summary>
    /// Draws the soft trail behind the head of the hammer, only where it moves fast.
    /// </summary>
    public void DrawTrail(Shapes shapes)
    {
        const float fast = 0.05f;
        if (!_isStriking)
        {
            return;
        }

        var trail = _hero.Trail;
        for (var i = 0; i + 1 < trail.Count; i++)
        {
            var (from, to) = (trail[i], trail[i + 1]);
            var (outer, nextOuter) = (Hammer.GetHead(from.Hand, from.Handle, 1.2f), Hammer.GetHead(to.Hand, to.Handle, 1.2f));
            var speed = MathHelper.Clamp((Vector3.Distance(outer, nextOuter) - fast) / fast, 0, 1);
            var (color, next) = (GetColor(i) * speed, GetColor(i + 1) * speed);
            var (inner, nextInner) = (Hammer.GetHead(from.Hand, from.Handle, 0.66f), Hammer.GetHead(to.Hand, to.Handle, 0.66f));
            shapes.Triangle(outer, nextOuter, nextInner, color, next, Color.Transparent);
            shapes.Triangle(outer, nextInner, inner, color, Color.Transparent, Color.Transparent);
        }

        Color GetColor(int index)
        {
            return new Color(240, 214, 170) * (0.5f * (1 - (index / (float)trail.Count)));
        }
    }

    /// <summary>
    /// Draws the hammer: in both hands for a blow, and else on the back.
    /// </summary>
    private void DrawHammer(Shapes shapes)
    {
        if (_isStriking)
        {
            _hammer.Draw(shapes, _hero.Hand + (_hero.Handle * BlowPose.Grip), _hero.Handle, _hero.Face);
            return;
        }

        var pack = _hero.Pack;
        var handle = Vector3.Normalize((pack.Up * 0.8f) - (pack.Right * 0.6f));
        _hammer.Draw(shapes, pack.Translation + (pack.Backward * 0.27f) - (handle * 0.12f), handle, Vector3.Normalize((pack.Up * 0.6f) + (pack.Right * 0.8f)));
    }

    /// <summary>
    /// Draws the wings of a glide. They come out of the pack on the back, and follow it.
    /// </summary>
    public void DrawTools(Shapes shapes)
    {
        DrawHammer(shapes);
        var open = _hero.Wings;
        if (open < 0.04f)
        {
            return;
        }

        var pack = _hero.Pack;
        var (white, shade, edge) = (new Color(226, 226, 234), new Color(176, 178, 196), new Color(226, 146, 70));
        foreach (var side in new[] { -1, 1 })
        {
            // unfolds from the pack to the side, and rises a little to the tip
            var (rootFront, rootBack) = (Place(0.1f, 0.12f, 0.02f), Place(0.1f, -0.2f, 0.1f));
            var (middleFront, middleBack) = (Place(0.78f * open, 0.3f, 0), Place(0.72f * open, -0.18f, 0.22f));
            var (tipFront, tipBack) = (Place(1.5f * open, 0.3f, 0.3f), Place(1.42f * open, 0.06f, 0.42f));
            var under = pack.Down * 0.05f;
            foreach (var (lift, color, far) in new[] { (Vector3.Zero, white, shade), (under, shade, shade) })
            {
                shapes.Quad(rootFront + lift, middleFront + lift, middleBack + lift, rootBack + lift, color);
                shapes.Quad(middleFront + lift, tipFront + lift, tipBack + lift, middleBack + lift, Color.Lerp(color, far, 0.4f));
            }

            Bar(rootFront, middleFront, 0.09f, edge);
            Bar(middleFront, tipFront, 0.07f, edge);
            Bar(tipFront, tipBack, 0.05f, edge);
            Bar(rootBack, middleBack, 0.05f, shade);
            Bar(middleBack, tipBack, 0.05f, shade);
            // joins the wing to the pack with a thick arm
            Bar(pack.Translation, rootFront + ((middleFront - rootFront) * 0.35f), 0.13f, new Color(84, 86, 104));

            // blows a short blue flame of one brightness, because a moving one flickers
            var nozzle = Place(0.17f, -0.2f, 0.12f);
            Bar(Place(0.17f, 0.02f, 0.1f), nozzle, 0.14f, new Color(84, 86, 104));
            shapes.Pyramid(Matrix.CreateWorld(nozzle, pack.Forward, pack.Down), new Vector3(0.12f, 0.4f * open, 0.12f), new Color(132, 196, 226));

            Vector3 Place(float aside, float up, float back)
            {
                return pack.Translation + (pack.Right * side * aside) + (pack.Up * up) + (pack.Backward * back);
            }
        }

        void Bar(Vector3 from, Vector3 to, float thick, Color color)
        {
            var way = to - from;
            shapes.Box(Matrix.CreateWorld((from + to) / 2, Vector3.Normalize(way), pack.Up), new Vector3(thick, thick, way.Length()), color);
        }
    }

    public void DrawAnimal(Wildlife.Beast beast)
    {
        var rig = _animals[(int)beast.Kind];
        // jumps a little at each step, because these models have no animation
        var (lift, lean) = (0.16f * MathF.Abs(MathF.Sin(beast.Hop)), 0.12f * MathF.Sin(beast.Hop));
        _renderer.Draw(rig.Model, rig.Model.RestMatrices, rig.GetWorld(Matrix.CreateScale(beast.Size) * Matrix.CreateRotationX(lean) * Matrix.CreateRotationY(beast.Heading) * Matrix.CreateTranslation(beast.Place + new Vector3(0, lift, 0))));
    }

    public void DrawFriend(Vector3 place, float heading, string clip = "Idle")
    {
        _friend.Play(clip, true);
        _renderer.Draw(_dot.Model, _friend.Matrices, _dot.GetWorld(place, heading));
    }

    /// <summary>
    /// Draws the friend of a world, who has a quest.
    /// </summary>
    public void DrawHelper(int chapter, Vector3 place, float heading, float time)
    {
        var creature = _helpers[chapter];
        _renderer.Draw(creature.Rig.Model, creature.GetIdlePose(s_helpers[chapter].Arm, time), creature.Rig.GetWorld(place, heading));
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
        // lets the pieces of the body take its place
        if (foe.Kind == FoeKind.Target || !foe.IsAlive)
        {
            return;
        }

        var animator = _animators.GetValue(foe, _ => CreateAnimator(foe));
        // shows a hit by the shape of the body, because a flash is hard on the eyes
        var hit = MathF.Max(0, 1 - (foe.SinceHit * 7));
        var size = new Vector3(1 + (0.13f * hit), 1 - (0.13f * hit), 1 + (0.13f * hit));
        var dance = foe.DanceLeft > 0 ? MathF.Sin((time * 9) + foe.Phase) : 0;
        var world = Matrix.CreateScale(size) * Matrix.CreateRotationZ(dance * 0.22f)
            * Matrix.CreateRotationY(foe.Heading + (dance * 0.7f)) * Matrix.CreateTranslation(GetFoot(foe) + new Vector3(0, MathF.Abs(dance) * 0.35f, 0));
        var rig = GetRig(foe.Kind);
        _renderer.Paint = GetPaint(foe.Kind);
        _renderer.Replacement = GetCover(foe.Kind);
        _renderer.Draw(rig.Model, animator.Matrices, rig.GetWorld(world), s_glass);
        (_renderer.Paint, _renderer.Replacement) = (null, null);
        if (foe.Kind == FoeKind.Grunt)
        {
            var forward = foe.GetForward();
            var right = new Vector3(-forward.Z, 0, forward.X);
            var place = foe.Position + new Vector3(0, 0.85f, 0) + (forward * (0.45f - (0.12f * MathF.Max(0, 1 - (foe.SinceAttack * 5))))) + (right * 0.32f);
            _renderer.Draw(_blaster.Model, _blaster.Model.RestMatrices, _blaster.GetWorld(place, foe.Heading));
        }
    }

    private static Vector3 GetFoot(Foe foe)
    {
        return foe.Position + new Vector3(0, foe.Kind == FoeKind.Drone ? foe.Spec.Middle : 0, 0);
    }

    // gives the large robot its skin, which is not inside its model
    private Texture2D? GetCover(FoeKind kind)
    {
        return kind == FoeKind.Brute ? _renderer.GetTexture(_bruteSkin) : null;
    }

    private static Func<ModelPart, Vector3>? GetPaint(FoeKind kind)
    {
        return kind switch
        {
            // makes the skin lighter, because it is made for a light that shines on the metal
            FoeKind.Brute => part => part.Color.X < 0.1f ? new Vector3(0.12f) : new Vector3(1.5f),
            // gives the soldiers of the magnate a dress that is not the color of a friend
            FoeKind.Grunt => part => part.Emissive != Vector3.Zero ? part.Color : new Vector3(0.86f, 0.56f, 0.52f),
            _ => null
        };
    }

    /// <summary>
    /// Breaks the enemies that have just lost, each one once.
    /// </summary>
    private void BreakLosers(Mission mission, float elapsed)
    {
        if (_mission != mission)
        {
            _wreck.Clear();
            _broken.Clear();
            _mission = mission;
        }

        _wreck.Update(mission.Zone, elapsed);
        // can break again after a defeat of the hero, which brings the enemies back
        _broken.RemoveWhere(target => target.IsAlive);
        foreach (var foe in mission.Foes.Where(foe => foe is { IsAlive: false, Kind: not FoeKind.Target } && _broken.Add(foe)))
        {
            var rig = GetRig(foe.Kind);
            var world = rig.GetWorld(Matrix.CreateRotationY(foe.Heading) * Matrix.CreateTranslation(GetFoot(foe)));
            _wreck.Break(rig.Model, _animators.GetValue(foe, _ => CreateAnimator(foe)).Matrices, world, GetPaint(foe.Kind), GetPush(mission, foe), foe.Kind == FoeKind.Brute
                ? 4.6f : 4, s_glass, GetCover(foe.Kind));
        }

        foreach (var barrel in mission.Barrels.Where(barrel => !barrel.IsAlive && _broken.Add(barrel)))
        {
            _wreck.Break(_barrel.Model, _barrel.Model.RestMatrices, _barrel.GetWorld(barrel.Position, barrel.Position.X), null, Vector3.Zero, 6);
        }

        // lets a boss stand for a moment before it falls apart
        if (mission.Boss is { IsAlive: false, DownTime: > BossStand } boss and not Guardian && _broken.Add(boss))
        {
            var (rig, paint, world) = GetBoss(boss);
            _wreck.Break(rig.Model, GetAnimator(boss).Matrices, world, paint, GetPush(mission, boss) * 0.4f,
                6.5f, boss is Titan ? s_titanHidden : null);
        }
    }

    private static Vector3 GetPush(Mission mission, Target target)
    {
        var way = (target.Center - mission.Hero.Center) with { Y = 0 };
        return way.LengthSquared() < 0.01f ? Vector3.Zero : Vector3.Normalize(way);
    }

    private void DrawGuardian(Guardian guardian, float time)
    {
        var (creature, middle) = guardian switch
        {
            ClawKing => (_crab, 1.2f),
            ShellRoller => (_snail, 2.2f),
            SnowBear => (_bear, 2.2f),
            StormDragon => (_dragon, 1.6f),
            MoonFrog => (_frog, 1.8f),
            CircusElephant => (_elephant, 1.2f),
            LavaSalamander => (_salamander, 1.2f),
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

        var animator = GetAnimator(boss);
        var hit = MathF.Max(0, 1 - (boss.SinceHit * 7)) * 0.03f;
        var scale = Matrix.CreateScale(1 + hit, 1 - hit, 1 + hit);
        var (rig, paint, world) = GetBoss(boss, scale, time);
        var isBroken = _broken.Contains(boss);
        if (!isBroken)
        {
            _renderer.Paint = paint;
            _renderer.Draw(rig.Model, animator.Matrices, world, boss is Titan ? s_titanHidden : null);
        }

        if (boss is Titan)
        {
            _renderer.Paint = _ => new Vector3(1.9f, 1.85f, 1.8f);
            var neck = Vector3.Transform(Vector3.Zero, animator.Matrices[_neck] * world) + new Vector3(0, -0.45f, 0);
            if (isBroken)
            {
                // drops the magnate to the ground, where he sits without his machine
                var since = boss.DownTime - BossStand;
                neck.Y = MathF.Max(boss.Position.Y, neck.Y - (12 * since * since));
            }

            _renderer.Draw(_grasp.Model, _grasp.Model.RestMatrices, _grasp.GetWorld(scale * Matrix.CreateScale(3.3f) * Matrix.CreateRotationY(boss.Heading)
                * Matrix.CreateTranslation(neck)));
        }

        _renderer.Paint = null;
    }

    private (Rig Rig, Func<ModelPart, Vector3> Paint, Matrix World) GetBoss(Boss boss, Matrix? size = null, float time = 0)
    {
        var scale = size ?? Matrix.Identity;
        switch (boss)
        {
            case SandShark shark:
                // lets only the back and the fin out of the sand
                var height = MathHelper.Lerp(1.3f, -0.55f, shark.Depth);
                var roll = shark.State == SandShark.Mode.Stunned ? 0.5f + (0.12f * MathF.Sin(time * 5)) : 0;
                return (_shark, _ => new Vector3(1.35f, 1.16f, 1), _shark.GetWorld(
                    scale * Matrix.CreateRotationZ(roll) * Matrix.CreateRotationX(shark.Pitch) * Matrix.CreateRotationY(shark.Heading) * Matrix.CreateTranslation(shark.Position + new Vector3(0, height, 0))));
            case Saucer saucer:
                var tilt = saucer.State == Saucer.Mode.Fallen ? 0.24f : 0.06f * MathF.Sin(time * 1.3f);
                return (_saucer, _ => new Vector3(1.5f, 1.4f, 1.6f), _saucer.GetWorld(scale * Matrix.CreateRotationY(saucer.Heading) * Matrix.CreateRotationZ(tilt)
                    * Matrix.CreateTranslation(saucer.Position)));
            default:
                return (_titan, part => part.Color.X > 0.5f ? new Vector3(0.36f, 0.27f, 0.47f) : part.Color.X > 0.2f ? new Vector3(0.68f, 0.55f, 0.32f)
                    : new Vector3(0.08f, 0.07f, 0.1f),
                    _titan.GetWorld(scale * Matrix.CreateRotationY(boss.Heading) * Matrix.CreateTranslation(boss.Position)));
        }
    }

    /// <summary>
    /// Draws the pieces of the enemies that lost.
    /// </summary>
    public void DrawWreck(Matrix view, Matrix projection, Look look)
    {
        _wreck.Draw(view, projection, look);
    }

    /// <summary>
    /// Draws the article that is chosen in the stall, which turns slowly.
    /// </summary>
    public void DrawArticle(Shop shop, float aspect, bool isSecret, float time)
    {
        var (view, projection) = (Matrix.CreateLookAt(new Vector3(0, 0.25f, 3.1f), Vector3.Zero, Vector3.Up), Matrix.CreatePerspectiveFieldOfView(0.5f, aspect, 0.1f, 20));
        _renderer.Begin(view, projection);
        _renderer.SetFog(Color.Black, 50, 60);
        _renderer.SetLight(new Vector3(0.62f), new Vector3(0.6f, 0.54f, 0.48f), new Vector3(-0.4f, -0.5f, -0.8f));
        _hero.Begin(view, projection);
        _hero.SetFog(Color.Black, 50, 60);
        _hero.SetLight(new Vector3(0.7f), new Vector3(0.7f, 0.64f, 0.58f), new Vector3(-0.4f, -0.5f, -0.8f));
        var turn = Matrix.CreateRotationY(time * 0.7f);
        if (shop.Chosen == Shop.Armor)
        {
            _hero.Draw(Matrix.CreateScale(0.78f) * Matrix.CreateTranslation(0, -0.72f, 0) * turn);
        }
        else if (shop.Spec is { } spec)
        {
            var rig = IsLarge(spec.Kind) ? _repeater : _blaster;
            // keeps the weapon dark until Dot sells it
            var tint = isSecret ? new Vector3(0.12f) : GetTint(spec);
            _renderer.Paint = _ => tint;
            _renderer.Draw(rig.Model, rig.Model.RestMatrices, rig.GetWorld(Matrix.CreateScale(1.5f) * turn));
            _renderer.Paint = null;
        }
        else
        {
            _renderer.Draw(_dot.Model, _friend.Matrices, _dot.GetWorld(Matrix.CreateScale(0.95f) * Matrix.CreateTranslation(0, -0.68f, 0) * Matrix.CreateRotationY(MathHelper.Pi + (0.3f * MathF.Sin(time)))));
        }
    }

    private static bool IsLarge(WeaponKind kind)
    {
        return kind is WeaponKind.Swarm or WeaponKind.Comet or WeaponKind.Popper;
    }

    private static Vector3 GetTint(WeaponSpec spec)
    {
        return Vector3.Lerp(Vector3.One, spec.Color.ToVector3() * 1.3f, 0.75f);
    }

    /// <summary>
    /// Draws the face of the one who speaks, for the panel of a talk.
    /// </summary>
    public void DrawPortrait(Speaker speaker, int chapter, float time)
    {
        var view = Matrix.CreateLookAt(new Vector3(0, 0, 3.1f), Vector3.Zero, Vector3.Up);
        _renderer.Begin(view, Matrix.CreatePerspectiveFieldOfView(0.5f, 1, 0.1f, 20));
        _renderer.SetFog(Color.Black, 50, 60);
        _renderer.SetLight(new Vector3(0.62f), new Vector3(0.6f, 0.54f, 0.48f), new Vector3(-0.4f, -0.5f, -0.8f));
        _hero.Begin(view, Matrix.CreatePerspectiveFieldOfView(0.5f, 1, 0.1f, 20));
        _hero.SetFog(Color.Black, 50, 60);
        _hero.SetLight(new Vector3(0.7f), new Vector3(0.7f, 0.64f, 0.58f), new Vector3(-0.4f, -0.5f, -0.8f));
        var turn = Matrix.CreateRotationX(0.05f * MathF.Sin(time * 3.1f)) * Matrix.CreateRotationY(MathHelper.Pi + 0.25f + (0.12f * MathF.Sin(time * 1.3f)));
        switch (speaker)
        {
            case Speaker.Grasp:
                _renderer.Paint = _ => new Vector3(1.6f);
                _renderer.Draw(_grasp.Model, _grasp.Model.RestMatrices, _grasp.GetWorld(Matrix.CreateScale(1.45f) * Matrix.CreateTranslation(0, -0.82f, 0) * turn));
                _renderer.Paint = null;
                break;
            case Speaker.Friend:
                var (creature, helper) = (_helpers[chapter], s_helpers[chapter]);
                _renderer.Draw(creature.Rig.Model, creature.GetIdlePose(helper.Arm, time * 1.6f),
                    creature.Rig.GetWorld(Matrix.CreateScale(1.3f / helper.Height) * Matrix.CreateTranslation(0, -0.68f, 0) * turn));
                break;
            case Speaker.Dot:
                _renderer.Draw(_dot.Model, _friend.Matrices, _dot.GetWorld(Matrix.CreateScale(1.2f) * Matrix.CreateTranslation(0, -1.1f, 0) * turn));
                break;
            default:
                _hero.Draw(Matrix.CreateScale(1.05f) * Matrix.CreateTranslation(0, -1.55f, 0) * turn);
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

    /// <summary>
    /// Gets the animator of a boss. It is created here only, because a saved game can draw a boss before its first move.
    /// </summary>
    private Animator GetAnimator(Boss boss)
    {
        return _animators.GetValue(boss, _ => boss switch
        {
            SandShark => new Animator(_shark.Model, "swimming"),
            Saucer => new Animator(_saucer.Model, "hover"),
            _ => new Animator(_titan.Model, "Walking")
        });
    }

    private Animator CreateAnimator(Foe foe)
    {
        return new Animator(GetRig(foe.Kind).Model, foe.Kind switch { FoeKind.Beetle => "idle", FoeKind.Brute => "Idle-cycle", _ => "Idle" });
    }

    private Rig GetRig(FoeKind kind)
    {
        return kind switch { FoeKind.Grunt => _grunt, FoeKind.Beetle => _beetle, FoeKind.Brute => _brute, _ => _bee };
    }
}
