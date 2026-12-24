using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Holds how one car stands on the road, so that several cars share a model.
/// </summary>
public sealed class CarPose
{
    /// <summary>
    /// Gets or sets the color of the paint, as an amount of light.
    /// </summary>
    public Vector3 Paint { get; set; }

    public Vector3 Place { get; private set; }

    /// <summary>
    /// Gets the way the car looks.
    /// </summary>
    public Vector3 Forward { get; private set; }

    /// <summary>
    /// Gets the place of the wheels, which stay on the road.
    /// </summary>
    public Matrix World { get; private set; } = Matrix.Identity;

    /// <summary>
    /// Gets the place of the body, which leans.
    /// </summary>
    public Matrix Body { get; private set; } = Matrix.Identity;

    /// <summary>
    /// Gets how far the front wheels have turned around their axle.
    /// </summary>
    public float FrontRoll { get; private set; }

    public float RearRoll { get; private set; }

    /// <summary>
    /// Gets how the wheels stand: their height, how much the nose is up, and how much the right side is up.
    /// </summary>
    private Vector3 _stand;

    // follows the wheels late and swings, as a body on springs does
    private Vector3 _body;
    private Vector3 _bodySpeed;

    public float WheelAngle { get; private set; }

    /// <summary>
    /// Gets or sets the radius of the wheels of the model, because a small wheel turns more often.
    /// </summary>
    public float WheelRadius { get; set; } = CarSpec.WheelRadius;

    public bool IsBraking { get; private set; }

    /// <summary>
    /// Follows a car that drives by itself on a flat road.
    /// </summary>
    public void Update(Vector2 position, float heading, float speed, float wheelAngle, bool isBraking, float elapsed)
    {
        (_stand, _body, _bodySpeed) = (Vector3.Zero, Vector3.Zero, Vector3.Zero);
        (Place, Forward) = (MeshBuilder.At(position), MeshBuilder.At(Car.GetForward(heading)));
        FrontRoll = RearRoll = MathHelper.WrapAngle(FrontRoll + (speed * elapsed / WheelRadius));
        (IsBraking, WheelAngle) = (isBraking, wheelAngle);
        World = Body = Matrix.CreateRotationY(MathHelper.PiOver2 + heading) * Matrix.CreateTranslation(Place);
    }

    public void Update(Car car, float elapsed)
    {
        var heights = car.WheelHeights;
        var target = new Vector3(
            heights.Average(), (heights[0] + heights[1] - heights[2] - heights[3]) / 2 / CarSpec.Wheelbase, (heights[1] + heights[3] - heights[0] - heights[2]) / 2 / 1.5f);
        _stand = Vector3.Lerp(_stand, target, 1 - MathF.Exp(-28 * elapsed));
        // takes small steps, because a spring swings differently with long ones
        var steps = Math.Max(1, (int)MathF.Ceiling(elapsed * 240));
        for (var i = 0; i < steps; i++)
        {
            _bodySpeed += (((_stand - _body) * 170) - (_bodySpeed * 10)) * (elapsed / steps);
            _body += _bodySpeed * (elapsed / steps);
        }

        (Place, Forward) = (MeshBuilder.At(car.Position, _stand.X), MeshBuilder.At(car.Forward));
        FrontRoll = MathHelper.WrapAngle(FrontRoll + (car.FrontSpin * elapsed / WheelRadius));
        RearRoll = MathHelper.WrapAngle(RearRoll + (car.RearSpin * elapsed / WheelRadius));
        (IsBraking, WheelAngle) = (car.IsBraking, car.WheelAngle);
        // turns the model, which looks to +X, to the -Z of the game
        World = GetWorld(_stand);
        Body = Matrix.CreateRotationX(car.Lean.X * -0.0048f) * Matrix.CreateRotationZ(car.Lean.Y * 0.0042f) * GetWorld(_body);

        Matrix GetWorld(Vector3 stand)
        {
            return Matrix.CreateRotationX(-stand.Z) * Matrix.CreateRotationZ(stand.Y) * Matrix.CreateRotationY(MathHelper.PiOver2 + car.Heading)
                * Matrix.CreateTranslation(MeshBuilder.At(car.Position, stand.X));
        }
    }
}
