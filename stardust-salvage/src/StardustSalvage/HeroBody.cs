using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;
using SampleKit.Models;

namespace StardustSalvage;

/// <summary>
/// Draws the hero, and chooses how the body moves.
/// The model has more joints than <see cref="SkinnedEffect"/> can hold, so its triangles are sorted in groups that use few of them.
/// </summary>
public sealed class HeroBody : IDisposable
{

    private const float RunSpeed = 7.4f;
    private const float WalkSpeed = 2.6f;

    private readonly GraphicsDevice _device;
    private readonly SkinnedEffect _effect;
    private readonly Texture2D _skin;
    private readonly Texture2D _glow;
    private readonly List<Group> _groups = [];
    private readonly Matrix[] _bones = new Matrix[SkinnedEffect.MaxBones];
    private readonly Animator _animator;
    private readonly Rig _rig;
    private readonly int _root;
    private readonly Vector3 _rest;
    private readonly int _shoulder;
    private readonly int _elbow;
    private readonly int _hand;
    private readonly int _pack;
    private readonly BlowPose _blows;
    private readonly Matrix _packRest;
    private readonly HashSet<int> _arm;
    private readonly HashSet<int> _forearm;
    private float _aim;
    private float _airTime;
    private float _landing;
    private float _wings;
    private Matrix[]? _lastBlow;
    private float _heldTime;
    private (Vector3 Handle, Vector3 Face) _lastHold;
    private (Matrix[] Nodes, Vector3 Handle, Vector3 Face)? _before;
    private float _lastAge;
    private Vector3 _light = new(0.6f);
    private Vector3 _sun = Vector3.One;

    public HeroBody(GraphicsDevice device, Rig rig, GltfModel blows, string folder)
    {
        _device = device;
        _rig = rig;
        _effect = new SkinnedEffect(device) { SpecularColor = new Vector3(0.1f), SpecularPower = 24 };
        _effect.DirectionalLight0.Enabled = true;
        _effect.DirectionalLight1.Enabled = false;
        _effect.DirectionalLight2.Enabled = false;
        _skin = LoadTexture("player_robot_albedo.png");
        _glow = LoadTexture("player_robot_emissive.png");
        foreach (var part in rig.Model.Parts)
        {
            Split(part);
        }

        _animator = new Animator(rig.Model, "Idle-cycle");
        _shoulder = rig.Model.FindNode("upper_arm.R");
        _elbow = rig.Model.FindNode("forearm.R");
        _hand = rig.Model.FindNode("hand.R");
        _pack = rig.Model.FindNode("boosterpack");
        _packRest = _animator.Matrices[_pack];
        _blows = new BlowPose(blows, rig.Model, _animator.Matrices);
        _root = rig.Model.FindNode("root");
        // is the same in the idle clip, with which the model is measured
        _rest = GetPlace(_animator.Matrices[_root]);
        _arm = FindBranch(_shoulder);
        _forearm = FindBranch(_elbow);

        Texture2D LoadTexture(string name)
        {
            using var stream = File.OpenRead(Path.Combine(folder, name));
            return AddSmallCopies(device, Texture2D.FromStream(device, stream));
        }
    }

    public string ClipName => _animator.ClipName;

    /// <summary>
    /// Gets the place of the right hand, after the body is drawn.
    /// </summary>
    public Vector3 Hand { get; private set; }

    /// <summary>
    /// Gets the way from the elbow to the hand, after the body is drawn.
    /// </summary>
    public Vector3 HandWay { get; private set; }

    /// <summary>
    /// Gets the pack on the back, which looks where the chest looks, after the body is drawn.
    /// </summary>
    public Matrix Pack { get; private set; }

    /// <summary>
    /// Gets how far the wings of the pack are open, from 0 to 1.
    /// </summary>
    public float Wings => _wings;

    public float Aim => _aim;

    /// <summary>
    /// Gets the direction of the handle of the hammer in a blow.
    /// </summary>
    public Vector3 Handle { get; private set; }

    /// <summary>
    /// Gets the direction of the faces of the hammer in a blow.
    /// </summary>
    public Vector3 Face { get; private set; }

    /// <summary>
    /// Gets the last places of the hand and of the handle in a blow, from the newest to the oldest.
    /// </summary>
    public List<(Vector3 Hand, Vector3 Handle)> Trail { get; } = [];

    public void Begin(Matrix view, Matrix projection)
    {
        (_effect.View, _effect.Projection) = (view, projection);
    }

    public void SetFog(Color color, float start, float end)
    {
        (_effect.FogEnabled, _effect.FogColor, _effect.FogStart, _effect.FogEnd) = (true, color.ToVector3(), start, end);
    }

    public void SetLight(Vector3 ambient, Vector3 sun, Vector3 way)
    {
        (_light, _sun) = (ambient, sun);
        _effect.DirectionalLight0.Direction = Vector3.Normalize(way);
    }

    /// <summary>
    /// Plays one animation, on a screen where nothing is played.
    /// </summary>
    public void Pose(string clip, float elapsed)
    {
        _aim = 0;
        _animator.Play(clip, true);
        _animator.Update(elapsed);
    }

    public void Update(Hero hero, bool isDown, bool isArmed, bool isRaised, float elapsed)
    {
        _heldTime = hero.IsSlamming && hero.StrikeAge >= hero.Blow.Hold ? _heldTime + elapsed : 0;
        _aim = MathHelper.Lerp(_aim, isRaised && hero.StrikeLeft <= 0 && !isDown ? 1 : 0, 1 - MathF.Exp(-16 * elapsed));
        _wings = MathHelper.Lerp(_wings, hero.IsGliding ? 1 : 0, 1 - MathF.Exp(-14 * elapsed));
        _airTime = hero.IsGrounded ? 0 : hero.HasJumped || hero.HasSprung ? 0 : _airTime + elapsed;
        _landing = hero.LandingSpeed > 9 ? 0.16f : _landing - elapsed;
        var speed = new Vector2(hero.Velocity.X, hero.Velocity.Z).Length();
        if (isDown)
        {
            _animator.Play("flinch_heavy", false, 0.5f);
        }
        else if (hero.Rail is not null)
        {
            _animator.Play("Idlecombat-cycle", true);
        }
        else if (!hero.IsGrounded)
        {
            PlayAir(hero);
        }
        else if (speed > 4.2f)
        {
            _animator.Play(isArmed ? "running_gun-cycle" : "running_nogun-cycle", true, speed / RunSpeed);
        }
        else if (speed > 0.7f)
        {
            _animator.Play(isArmed ? "walking_gun-cycle" : "walking_nogun-cycle", true, speed / WalkSpeed);
        }
        else if (_landing > 0)
        {
            _animator.Play("jump_5_hardlanding", true, 1.6f);
        }
        else
        {
            _animator.Play(isRaised ? "Idlecombat-cycle" : "Idle-cycle", true);
        }

        _animator.Update(elapsed);
    }

    /// <summary>
    /// Draws the body, with the right arm at the target or in the middle of a blow.
    /// </summary>
    public void Draw(Hero hero, Vector3 look)
    {
        var world = _rig.GetWorld(Matrix.CreateRotationX(hero.Rail is null ? -0.3f * _wings : -0.12f) * Matrix.CreateRotationY(hero.Heading) * Matrix.CreateTranslation(hero.Position));
        var matrices = _animator.Matrices;
        if (hero.StrikeLeft > 0)
        {
            matrices = PlayBlow(matrices, world, hero);
        }
        else
        {
            (_lastBlow, _before) = (null, null);
            if (_aim > 0.02f)
            {
                matrices = PointArm(matrices, world, look, _aim);
            }
        }

        Draw(matrices, world);
        SetPack(matrices, world, hero.Facing);
    }

    private void SetPack(Matrix[] nodes, Matrix world, Vector3 facing)
    {
        // compares the pack with its rest, because its bone has axes of its own
        var turn = Matrix.Invert(world) * Matrix.Invert(_packRest) * nodes[_pack] * world;
        var lean = Matrix.CreateRotationX(-0.3f * _wings);
        var heading = MathF.Atan2(-facing.X, -facing.Z);
        Vector3 Find(Vector3 way) => Vector3.Normalize(Vector3.TransformNormal(Vector3.TransformNormal(way, lean * Matrix.CreateRotationY(heading)), turn));
        var place = GetPlace(nodes[_pack] * Matrix.CreateTranslation(_rest - GetPlace(nodes[_root])) * world);
        Pack = Matrix.CreateWorld(place, Find(Vector3.Forward), Find(Vector3.Up));
    }

    /// <summary>
    /// Draws the body alone, without the arm that aims.
    /// </summary>
    public void Draw(Matrix world)
    {
        Draw(_animator.Matrices, _rig.GetWorld(world));
    }

    public void Dispose()
    {
        _effect.Dispose();
        _skin.Dispose();
        _glow.Dispose();
        foreach (var group in _groups)
        {
            group.Vertices.Dispose();
            group.Indices.Dispose();
        }
    }

    /// <summary>
    /// Gives a texture its smaller copies, because its fine details would flicker on a body that is far away.
    /// </summary>
    private static Texture2D AddSmallCopies(GraphicsDevice device, Texture2D source)
    {
        var (width, height) = (source.Width, source.Height);
        var pixels = new Color[width * height];
        source.GetData(pixels);
        source.Dispose();
        var texture = new Texture2D(device, width, height, true, SurfaceFormat.Color);
        for (var level = 0; level < texture.LevelCount; level++)
        {
            texture.SetData(level, null, pixels, 0, width * height);
            var (nextWidth, nextHeight) = (Math.Max(1, width / 2), Math.Max(1, height / 2));
            var next = new Color[nextWidth * nextHeight];
            for (var y = 0; y < nextHeight; y++)
            {
                for (var x = 0; x < nextWidth; x++)
                {
                    var (a, b) = (pixels[(y * 2 * width) + (x * 2)], pixels[(Math.Min((y * 2) + 1, height - 1) * width) + Math.Min((x * 2) + 1, width - 1)]);
                    next[(y * nextWidth) + x] = new Color((a.R + b.R) / 2, (a.G + b.G) / 2, (a.B + b.B) / 2, 255);
                }
            }

            (pixels, width, height) = (next, nextWidth, nextHeight);
        }

        return texture;
    }

    private static Matrix Around(Vector3 place, Matrix turn)
    {
        return Matrix.CreateTranslation(-place) * turn * Matrix.CreateTranslation(place);
    }

    private static Vector3 GetPlace(Matrix matrix)
    {
        return Vector3.Transform(Vector3.Zero, matrix);
    }

    private void PlayAir(Hero hero)
    {
        if (hero.HasJumped || hero.HasSprung)
        {
            _animator.Play("jump_1_up", false, 2.2f);
        }
        else if (_airTime < 0.1f && ClipName == "jump_1_up")
        {
            // lets the first push of the legs end
        }
        else if (hero.IsGliding)
        {
            _animator.Play("jump_3_midair-cycle", true);
        }
        else
        {
            _animator.Play(hero.Velocity.Y > 3 ? "jump_2_upwards-cycle" : hero.Velocity.Y > -5 ? "jump_3_midair-cycle" : "jump_4_falling-cycle", true);
        }
    }

    /// <summary>
    /// Turns the right arm around its shoulder, until the hand points at the target.
    /// </summary>
    private Matrix[] PointArm(Matrix[] matrices, Matrix world, Vector3 look, float amount)
    {
        var raised = (Matrix[])matrices.Clone();
        var way = Vector3.Normalize(Vector3.TransformNormal(look, Matrix.Invert(world)));
        // sets the arm first and the forearm next, so that the whole arm is straight
        Turn(_shoulder, _elbow, _arm);
        Turn(_elbow, _hand, _forearm);
        return raised;

        void Turn(int from, int to, HashSet<int> branch)
        {
            var place = GetPlace(raised[from]);
            var now = Vector3.Normalize(GetPlace(raised[to]) - place);
            var axis = Vector3.Cross(now, way);
            if (axis.LengthSquared() < 0.0001f)
            {
                return;
            }

            var angle = MathF.Acos(MathHelper.Clamp(Vector3.Dot(now, way), -1, 1)) * amount;
            var turn = Around(place, Matrix.CreateFromAxisAngle(Vector3.Normalize(axis), angle));
            foreach (var node in branch)
            {
                raised[node] *= turn;
            }
        }
    }

    /// <summary>
    /// Plays a blow with the whole body, and mixes its start and its end with the other animations.
    /// </summary>
    private Matrix[] PlayBlow(Matrix[] matrices, Matrix world, Hero hero)
    {
        const float trailStep = 0.007f;
        var age = hero.StrikeAge;
        // is measured in the units of the model, which is not as large as the hero
        var reach = BlowPose.HandReach / _rig.Scale;
        var (nodes, handle, face) = _blows.Get(hero.Blow, age, reach);
        if (age < _lastAge && _lastBlow is not null)
        {
            // starts from the end of the blow before, so that a combo is one long move
            _before = (_lastBlow, _lastHold.Handle, _lastHold.Face);
        }

        _lastAge = age;
        if (_before is { } before && age < 0.1f)
        {
            var part = MathHelper.SmoothStep(0, 1, age / 0.1f);
            nodes = Mix(before.Nodes, nodes, part);
            (handle, face) = (Vector3.Normalize(Vector3.Lerp(before.Handle, handle, part)), Vector3.Normalize(Vector3.Lerp(before.Face, face, part)));
        }

        (_lastBlow, _lastHold) = (nodes, (handle, face));
        (Handle, Face) = (Vector3.Normalize(Vector3.TransformNormal(handle, world)), Vector3.Normalize(Vector3.TransformNormal(face, world)));
        Trail.Clear();
        for (var i = 0; i < 14 && age - (i * trailStep) > 0; i++)
        {
            // stands still behind a hero who waits for the ground, because the hammer does not turn there
            var (old, oldHandle, _) = _blows.Get(hero.Blow, MathF.Max(0, age - MathF.Max(0, (i * trailStep) - _heldTime)), reach);
            Trail.Add((GetPlace(old[_hand] * world), Vector3.Normalize(Vector3.TransformNormal(oldHandle, world))));
        }

        var (start, end) = (_before is null ? age / 0.07f : 1, hero.HasNextBlow ? 1 : hero.StrikeLeft / 0.1f);
        var amount = MathHelper.SmoothStep(0, 1, MathHelper.Clamp(MathF.Min(start, end), 0, 1));
        return amount < 1 ? Mix(matrices, nodes, amount) : nodes;
    }

    /// <summary>
    /// Mixes two poses. Turns each joint by itself, because a plain mix of matrices makes the limbs thin.
    /// </summary>
    private static Matrix[] Mix(Matrix[] from, Matrix[] to, float amount)
    {
        var result = new Matrix[to.Length];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = from[i].Decompose(out var scale, out var turn, out var place) && to[i].Decompose(out var nextScale, out var nextTurn, out var nextPlace)
                ? Matrix.CreateScale(Vector3.Lerp(scale, nextScale, amount)) * Matrix.CreateFromQuaternion(Quaternion.Slerp(turn, nextTurn, amount))
                    * Matrix.CreateTranslation(Vector3.Lerp(place, nextPlace, amount))
                : Matrix.Lerp(from[i], to[i], amount);
        }

        return result;
    }

    private void Draw(Matrix[] nodes, Matrix world)
    {
        // holds the root in its place, because the clips carry the body forward and up by themselves
        world = Matrix.CreateTranslation(_rest - GetPlace(nodes[_root])) * world;
        (Hand, HandWay) = (GetPlace(nodes[_hand] * world), Vector3.Normalize(GetPlace(nodes[_hand] * world) - GetPlace(nodes[_elbow] * world)));
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        _device.SamplerStates[0] = SamplerState.LinearWrap;
        _effect.World = world;
        _effect.AmbientLightColor = _light;
        _effect.DirectionalLight0.DiffuseColor = _sun;
        _effect.DiffuseColor = Vector3.One;
        _effect.EmissiveColor = Vector3.Zero;
        DrawGroups(nodes, _skin);

        // adds the lights of the body over it
        _device.BlendState = BlendState.Additive;
        _device.DepthStencilState = DepthStencilState.DepthRead;
        _effect.DiffuseColor = Vector3.Zero;
        _effect.EmissiveColor = new Vector3(0.8f);
        var fog = _effect.FogColor;
        _effect.FogColor = Vector3.Zero;
        DrawGroups(nodes, _glow);
        _effect.FogColor = fog;
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
    }

    private void DrawGroups(Matrix[] nodes, Texture2D texture)
    {
        _effect.Texture = texture;
        foreach (var group in _groups)
        {
            for (var i = 0; i < group.Joints.Length; i++)
            {
                _bones[i] = group.Skin.InverseBinds[group.Joints[i]] * nodes[group.Skin.Joints[group.Joints[i]]];
            }

            _effect.SetBoneTransforms(_bones);
            _device.SetVertexBuffer(group.Vertices);
            _device.Indices = group.Indices;
            foreach (var pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, group.Indices.IndexCount / 3);
            }
        }
    }

    /// <summary>
    /// Sorts the triangles of a part, so that no group follows more joints than the effect accepts.
    /// </summary>
    private void Split(ModelPart part)
    {
        var skin = part.Skin!;
        var (vertices, indices) = (new List<ModelVertex>(), new List<ushort>());
        var (places, joints) = (new Dictionary<int, ushort>(), new List<int>());
        // starts with the triangles whose first joints are near in the list, which gives fewer groups
        var triangles = Enumerable.Range(0, part.Indices.Length / 3).OrderBy(triangle => (int)part.Vertices[part.Indices[triangle * 3]].Joints.ToVector4().X);
        foreach (var triangle in triangles)
        {
            var corners = new[] { part.Indices[triangle * 3], part.Indices[(triangle * 3) + 1], part.Indices[(triangle * 3) + 2] };
            var missing = corners.SelectMany(corner => GetJoints(part.Vertices[corner])).Distinct().Where(joint => !joints.Contains(joint)).ToList();
            if (joints.Count + missing.Count > SkinnedEffect.MaxBones)
            {
                Close();
                missing = [.. corners.SelectMany(corner => GetJoints(part.Vertices[corner])).Distinct()];
            }

            joints.AddRange(missing);
            foreach (var corner in corners)
            {
                if (!places.TryGetValue(corner, out var place))
                {
                    place = (ushort)vertices.Count;
                    places[corner] = place;
                    vertices.Add(Rename(part.Vertices[corner]));
                }

                indices.Add(place);
            }
        }

        Close();

        void Close()
        {
            var group = new Group(skin, [.. joints], new VertexBuffer(_device, typeof(ModelVertex), vertices.Count, BufferUsage.WriteOnly),
                new IndexBuffer(_device, IndexElementSize.SixteenBits, indices.Count, BufferUsage.WriteOnly));
            group.Vertices.SetData(vertices.ToArray());
            group.Indices.SetData(indices.ToArray());
            _groups.Add(group);
            vertices.Clear();
            indices.Clear();
            places.Clear();
            joints.Clear();
        }

        ModelVertex Rename(ModelVertex vertex)
        {
            var (old, weights) = (vertex.Joints.ToVector4(), vertex.Weights);
            return vertex with { Joints = new Byte4(Find(old.X, weights.X), Find(old.Y, weights.Y), Find(old.Z, weights.Z), Find(old.W, weights.W)) };
        }

        float Find(float joint, float weight)
        {
            return weight > 0 ? joints.IndexOf((int)joint) : 0;
        }

        static IEnumerable<int> GetJoints(ModelVertex vertex)
        {
            var (all, weights) = (vertex.Joints.ToVector4(), vertex.Weights);
            if (weights.X > 0)
            {
                yield return (int)all.X;
            }

            if (weights.Y > 0)
            {
                yield return (int)all.Y;
            }

            if (weights.Z > 0)
            {
                yield return (int)all.Z;
            }

            if (weights.W > 0)
            {
                yield return (int)all.W;
            }
        }
    }

    private HashSet<int> FindBranch(int root)
    {
        return [.. Enumerable.Range(0, _rig.Model.Nodes.Count).Where(IsInside)];

        bool IsInside(int node)
        {
            for (var parent = node; parent >= 0; parent = _rig.Model.Nodes[parent].Parent)
            {
                if (parent == root)
                {
                    return true;
                }
            }

            return false;
        }
    }

    private sealed record Group(ModelSkin Skin, int[] Joints, VertexBuffer Vertices, IndexBuffer Indices);
}
