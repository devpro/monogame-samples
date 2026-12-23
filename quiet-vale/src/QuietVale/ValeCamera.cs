using Microsoft.Xna.Framework;

namespace QuietVale;

/// <summary>
/// Follows the hero from behind, and comes near for a talk. The player turns it, and it comes back behind the hero by itself, slowly.
/// </summary>
public sealed class ValeCamera
{
    private const float Distance = 7.6f;
    private const float RestPitch = 0.34f;
    private const float FreeTime = 1.6f;

    private float _pitch = RestPitch;
    private float _sinceTurn = FreeTime;
    private float _near;
    private float _talkYaw;
    private float _talkDistance;
    private Vector3 _focus;

    /// <summary>
    /// Gets the direction of the view on the ground. Zero looks to the north.
    /// </summary>
    public float Yaw { get; private set; }

    public Vector3 Position { get; private set; }

    public Matrix View => Matrix.CreateLookAt(Position, _focus, Vector3.Up);

    public void Reset(Vector3 hero, float yaw)
    {
        Yaw = yaw;
        _near = 0;
        _focus = hero + new Vector3(0, 1.7f, 0);
        Position = _focus - (GetForward(Yaw, _pitch) * Distance);
    }

    /// <summary>
    /// Shows the valley from above, behind the menu.
    /// </summary>
    public void Glide(float time)
    {
        var angle = 0.5f + (0.12f * MathF.Sin(time * 0.05f));
        _focus = new Vector3(0, 4, 44);
        Position = _focus + new Vector3(MathF.Sin(angle) * 34, 13, MathF.Cos(angle) * 34);
    }

    public Vector2 ToGround(Vector2 move)
    {
        var forward = new Vector2(-MathF.Sin(Yaw), -MathF.Cos(Yaw));
        return (forward * move.Y) + (new Vector2(-forward.Y, forward.X) * move.X);
    }

    public void Update(Valley valley, Fighter hero, Vector3 place, Vector2 turn, Vector3? partner, bool isFighting, float elapsed)
    {
        Yaw = MathHelper.WrapAngle(Yaw + turn.X);
        _pitch = MathHelper.Clamp(_pitch - turn.Y, -0.05f, 1.1f);
        _sinceTurn = turn.LengthSquared() > 0.0000001f ? 0 : _sinceTurn + elapsed;
        if (_sinceTurn > FreeTime && hero.IsMoving && !isFighting)
        {
            // does not turn when the hero runs to the camera, because the view would spin
            var side = MathF.Sin(MathHelper.WrapAngle(MathF.Atan2(-hero.Facing.X, -hero.Facing.Y) - Yaw));
            Yaw = MathHelper.WrapAngle(Yaw + (side * 0.9f * elapsed));
            _pitch = MathHelper.Lerp(_pitch, RestPitch, 1 - MathF.Exp(-0.7f * elapsed));
        }

        var isTalking = partner is not null;
        if (isTalking && _near < 0.02f)
        {
            FindTalkView(valley, place, partner!.Value);
        }

        _near = MathHelper.Lerp(_near, isTalking ? 1 : 0, 1 - MathF.Exp(-3.5f * elapsed));
        var head = place + new Vector3(0, 1.7f, 0);
        var target = isTalking ? Vector3.Lerp(head, partner!.Value + new Vector3(0, 1.7f, 0), 0.5f) : head;
        _focus = Vector3.Lerp(_focus, target, 1 - MathF.Exp((isTalking ? -4 : -12) * elapsed));
        var yaw = Yaw + (MathHelper.WrapAngle(_talkYaw - Yaw) * _near);
        var distance = MathHelper.Lerp(Distance + (isFighting ? 1 : 0), _talkDistance, _near);
        var wanted = _focus - (GetForward(yaw, MathHelper.Lerp(_pitch, 0.16f, _near)) * distance);
        var ground = Valley.GetHeight(new Vector2(wanted.X, wanted.Z)) + 0.7f;
        // goes softly from one distance to the other, but follows a turn of the player at once
        Position = new Vector3(wanted.X, MathF.Max(wanted.Y, ground), wanted.Z);
    }

    /// <summary>
    /// Finds a place beside the two, near the one of the camera, from where nothing hides them.
    /// </summary>
    private void FindTalkView(Valley valley, Vector3 place, Vector3 partner)
    {
        var way = partner - place;
        var middle = new Vector2(place.X + partner.X, place.Z + partner.Z) / 2;
        var front = MathF.Atan2(-way.X, -way.Z);
        _talkDistance = 4 + (0.55f * way.Length());
        float[] turns = [1, -1, 0.7f, -0.7f, 1.4f, -1.4f, 1.9f, -1.9f, 2.4f, -2.4f];
        var views = turns.Select(turn => front + turn).OrderBy(yaw => MathF.Abs(MathHelper.WrapAngle(yaw - Yaw))).ToList();
        var clear = views.FindIndex(yaw => valley.IsClear(middle, middle + (new Vector2(MathF.Sin(yaw), MathF.Cos(yaw)) * _talkDistance)));
        _talkYaw = clear < 0 ? Yaw : views[clear];
    }

    private static Vector3 GetForward(float yaw, float pitch)
    {
        return new Vector3(-MathF.Sin(yaw) * MathF.Cos(pitch), -MathF.Sin(pitch), -MathF.Cos(yaw) * MathF.Cos(pitch));
    }
}
