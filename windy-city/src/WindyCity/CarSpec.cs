namespace WindyCity;

public enum Drive
{
    Front,
    Rear,
    All
}

/// <summary>
/// The numbers of a car, which the physics uses. The power is in watts, the mass in kilograms, the lengths in meters.
/// </summary>
/// <param name="Name">The name on the screen.</param>
/// <param name="File">The start of the name of its model.</param>
/// <param name="Drive">The wheels that push the car.</param>
/// <param name="Power">The highest power of the engine.</param>
/// <param name="Mass">The mass with a driver.</param>
/// <param name="FrontShare">The part of the weight on the front wheels, when the car stands.</param>
/// <param name="Grip">The grip of its tyres on a dry road.</param>
/// <param name="Downforce">The part of the grip that the air adds, for each square meter per second.</param>
/// <param name="BrakeForce">The strongest braking, as a part of the weight.</param>
/// <param name="Redline">The highest speed of the engine, in turns per minute.</param>
/// <param name="Gears">The number of gears.</param>
public sealed record CarSpec(
    string Name, string File, Drive Drive, float Power, float Mass, float FrontShare, float Grip, float Downforce, float BrakeForce, float Redline, int Gears)
{
    public const float Gravity = 9.81f;
    public const float WheelRadius = 0.35f;
    public const float Wheelbase = 2.8f;
    public const float Drag = 0.46f;

    private const float Efficiency = 0.88f;

    // reaches this speed at the redline of the first gear, in meters per second
    private const float FirstGearSpeed = 21;

    /// <summary>
    /// Gets the cars that a player can take. The first one is strong and heavy, and the second one light and easy.
    /// </summary>
    public static readonly CarSpec[] All =
    [
        new("Exterminator '00", "exterminator_00", Drive.Rear, 330_000, 1420, 0.5f, 1.3f, 0.00007f, 1.3f, 8000, 6),
        new("Kiri '94 Racemod", "kiri_94_racemod", Drive.All, 270_000, 1230, 0.54f, 1.33f, 0.00008f, 1.32f, 8000, 6)
    ];

    public float TopSpeed { get; } = MathF.Cbrt(Power * Efficiency / Drag);

    /// <summary>
    /// Gets the speed of the car at the redline of each gear.
    /// </summary>
    public IReadOnlyList<float> GearSpeeds { get; } =
    [
        .. Enumerable.Range(0, Gears).Select(i =>
            FirstGearSpeed * MathF.Pow(MathF.Cbrt(Power * Efficiency / Drag) / FirstGearSpeed, MathF.Pow(i / (Gears - 1f), 0.9f)))
    ];

    /// <summary>
    /// Gets the braking that the brakes and the tyres can both give, in meters per second each second.
    /// </summary>
    public float Braking => MathF.Min(BrakeForce, Grip) * Gravity;

    /// <summary>
    /// Gets the force at the wheels with the throttle down.
    /// </summary>
    public float GetForce(int gear, float engineSpeed)
    {
        var ratio = engineSpeed / Redline;
        // fills the middle and drops a little at the end, as a petrol engine does
        var curve = ratio < 0.8f ? 0.16f + (1.02f * ratio) : 0.976f + (0.24f * (ratio - 0.8f)) - (3.4f * MathF.Pow(MathF.Max(0, ratio - 0.9f), 2));
        return Power * Efficiency * MathF.Max(0, curve) / (GearSpeeds[gear] * MathF.Max(ratio, 0.05f));
    }
}
