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
/// <param name="Hint">What a player must know before the choice.</param>
/// <param name="HasPaint">Tells if the player chooses the color. A taxi and a police car keep their own.</param>
/// <param name="HalfLength">The half of the length, where the car touches a wall.</param>
public sealed record CarSpec(
    string Name, string File, Drive Drive, float Power, float Mass, float FrontShare, float Grip, float Downforce, float BrakeForce, float Redline, int Gears,
    string Hint = "", bool HasPaint = true, float HalfLength = 2.25f)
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
        new("Exterminator '00", "exterminator_00", Drive.Rear, 330_000, 1420, 0.5f, 1.3f, 0.00007f, 1.3f, 8000, 6, "Strong and heavy"),
        new("Kiri '94 Racemod", "kiri_94_racemod", Drive.All, 270_000, 1230, 0.54f, 1.33f, 0.00008f, 1.32f, 8000, 6, "Light and easy"),
        new("Interceptor '00", "exterminator_00_interceptor", Drive.Rear, 300_000, 1560, 0.53f, 1.28f, 0.00006f, 1.3f, 7600, 6, "Police: strong, calm at the back", false),
        new("Canyon '75 Taxi", "canyon_75_taxi", Drive.Rear, 125_000, 1820, 0.54f, 1.06f, 0.00001f, 1.08f, 5400, 4, "Slow and soft: better for a visit", false, 2.5f),
        new("Phoenix 455 '71", "phoenix_455_71", Drive.Rear, 290_000, 1640, 0.55f, 1.22f, 0.00003f, 1.2f, 6200, 4, "Muscle car: wild and heavy", HalfLength: 2.35f),
        new("Tiara GT '83 Tuned", "tiara_gt_83_tuned", Drive.Rear, 205_000, 1080, 0.52f, 1.3f, 0.00006f, 1.3f, 8200, 5, "Light: slides early", HalfLength: 2.05f),
        new("Coupe '33 Hot Rod", "coupe_33_hot_rod_2", Drive.Rear, 260_000, 1120, 0.48f, 1.14f, 0, 1.1f, 6400, 4, "Much power on old tyres", HalfLength: 2.1f),
        new("Lasley '67", "lasley_67", Drive.Front, 88_000, 700, 0.62f, 1.24f, 0, 1.22f, 7200, 4, "Tiny: slow, but quick to turn", HalfLength: 1.6f),
        new("Riverside '88", "riverside_88", Drive.Rear, 245_000, 1560, 0.57f, 1.22f, 0.00003f, 1.2f, 6000, 4, "Big coupe: steady and strong", HalfLength: 2.4f),
        new("Doutrive '78", "doutrive_78", Drive.Rear, 215_000, 1290, 0.52f, 1.27f, 0.00004f, 1.25f, 7200, 5, "Fine balance: a joy in the corners", HalfLength: 2.3f),
        new("Kiri '86", "kiri_86", Drive.Front, 160_000, 1040, 0.6f, 1.28f, 0.00004f, 1.26f, 7600, 5, "Pulls itself through a corner", HalfLength: 2.1f),
        new("Lightbody Lifted '85", "lightbody_lifted_85", Drive.All, 170_000, 1900, 0.55f, 1.08f, 0, 1.08f, 5200, 4, "High pickup: climbs every kerb", HalfLength: 2.4f),
        new("Bokaroo '67", "bokaroo_67", Drive.All, 150_000, 1650, 0.53f, 1.06f, 0, 1.06f, 5000, 4, "Old and rough", HalfLength: 2.25f),
        new("Fairheaven '80 Police", "fairheaven_lt_80_cop_cruiser", Drive.Rear, 190_000, 1720, 0.56f, 1.14f, 0.00001f, 1.15f, 5400, 4, "Police sedan: heavy and soft", false, 2.5f)
    ];

    /// <summary>
    /// Gets if the car is quick enough for the rivals of a race.
    /// </summary>
    public bool IsFast => Power / Mass > 150;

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
