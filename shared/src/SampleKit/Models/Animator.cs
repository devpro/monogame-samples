using Microsoft.Xna.Framework;

namespace SampleKit.Models;

/// <summary>
/// Plays the animations of one character, and blends from one to the next.
/// </summary>
public sealed class Animator
{
    private const float BlendTime = 0.12f;

    private readonly NodeTransform[] _rest;
    private readonly NodeTransform[] _pose;
    private NodeTransform[] _previousPose;
    private ModelClip _clip;
    private float _time;
    private float _blend = BlendTime;
    private float _speed = 1;
    private bool _isLooping;

    public Animator(GltfModel model, string clip)
    {
        Model = model;
        _rest = [.. model.Nodes.Select(node => node.Rest)];
        _pose = [.. _rest];
        _previousPose = [.. _rest];
        _clip = model.GetClip(clip);
        _isLooping = true;
        Matrices = model.RestMatrices;
        Update(0);
    }

    public GltfModel Model { get; }

    public Matrix[] Matrices { get; private set; }

    public bool IsFinished => !_isLooping && _time >= _clip.Duration;

    /// <summary>
    /// Starts an animation. A loop that already plays goes on.
    /// </summary>
    public void Play(string clip, bool isLooping, float speed = 1)
    {
        _speed = speed;
        if (isLooping && _isLooping && _clip.Name == clip)
        {
            return;
        }

        _previousPose = [.. _pose];
        _clip = Model.GetClip(clip);
        _isLooping = isLooping;
        _time = 0;
        _blend = 0;
    }

    public void Update(float elapsed)
    {
        _time += elapsed * _speed;
        _blend += elapsed;
        var time = _isLooping ? _time % _clip.Duration : MathF.Min(_time, _clip.Duration);
        _rest.CopyTo(_pose, 0);
        _clip.Apply(time, _pose);
        if (_blend < BlendTime)
        {
            for (var i = 0; i < _pose.Length; i++)
            {
                _pose[i] = NodeTransform.Lerp(_previousPose[i], _pose[i], _blend / BlendTime);
            }
        }

        Matrices = Model.ComputeMatrices(_pose);
    }
}
