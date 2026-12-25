using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace FallenKeep;

/// <summary>
/// Shows a knight of the rules: plays his animations, and keeps his feet on the ground.
/// </summary>
public sealed class Actor(GltfModel model, Knight knight, Vector3 armour, Vector3 blade, string weapon = "Sword")
{
    // is how far a step goes, for the sound of the feet
    private const float ShortStep = 1;
    private const float LongStep = 1.95f;

    private readonly Animator _animator = new(model, knight.Clip);
    private int _takes = -1;
    private float _height = Land.GetFloor(knight.Place.X, knight.Place.Y);
    private float _walked;
    private float _fall;

    public Knight Knight { get; } = knight;

    public Vector3 Place => new(Knight.Place.X, _height, Knight.Place.Y);

    public Figure Figure => new(model, Place, Knight.Heading, Knight.Size, _animator.Matrices, armour, blade, weapon)
    {
        Ground = Vector3.Lerp(Vector3.Up, GetSlope(), Land.Ease(0.4f, 1.6f, _fall))
    };

    /// <summary>
    /// Reads the slope under the whole body, on which a fallen one lies.
    /// </summary>
    private Vector3 GetSlope()
    {
        var (x, z, reach) = (Knight.Place.X, Knight.Place.Y, 0.8f * Knight.Size);
        return Vector3.Normalize(new Vector3(
            Land.GetFloor(x - reach, z) - Land.GetFloor(x + reach, z), 2 * reach, Land.GetFloor(x, z - reach) - Land.GetFloor(x, z + reach)));
    }

    /// <summary>
    /// Stands on the ground at once, after the knight has gone through a door.
    /// </summary>
    public void Settle()
    {
        _height = Land.GetFloor(Knight.Place.X, Knight.Place.Y);
    }

    /// <summary>
    /// Shows an animation that the rules do not know, such as a rest at a fire.
    /// </summary>
    public void Play(string clip, bool isLooping)
    {
        _animator.Play(clip, isLooping);
        _takes = -1;
    }

    /// <summary>
    /// Steps the animation, and tells if a foot has just come down.
    /// </summary>
    public bool Step(float elapsed, float pace, bool isFree = true)
    {
        if (isFree && (_takes != Knight.Takes || Knight.IsLooping))
        {
            _takes = Knight.Takes;
            _animator.Play(Knight.Clip, Knight.IsLooping, Knight.ClipSpeed);
        }

        // waits for the blade of a stab, which still holds him up
        _fall = Knight.Clip == "Death" ? _fall + elapsed : 0;
        _animator.Update(elapsed * pace * Knight.Rate);
        // goes up and down smoothly, because the ground has small bumps
        var floor = Land.GetFloor(Knight.Place.X, Knight.Place.Y);
        _height = MathHelper.Lerp(_height, floor, 1 - MathF.Exp(-elapsed * 18));
        _walked = Knight.IsBusy ? 0 : _walked + (Knight.Speed * elapsed);
        if (_walked < (Knight.Speed < 2.6f ? ShortStep : LongStep) * Knight.Size)
        {
            return false;
        }

        _walked = 0;
        return true;
    }

    public bool IsAnimationOver => _animator.IsFinished;
}
