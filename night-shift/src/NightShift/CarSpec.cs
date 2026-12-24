namespace NightShift;

public enum Drive
{
    Front,
    Rear,
    All
}

/// <summary>
/// The parts that a garage changes. Each level goes from 0, as sold, to 3. The gearing goes from -2, for a fast start, to 2, for a high speed.
/// </summary>
public sealed record Tuning
{
    public const int MaxLevel = 3;
    public const int MaxGearing = 2;

    public int Engine { get; init; }

    public int Tyres { get; init; }

    public int Brakes { get; init; }

    public int Weight { get; init; }

    public int Gearing { get; init; }
}

/// <summary>
/// A car as it is sold. The power is in watts, the mass in kilograms and the lengths in meters.
/// </summary>
/// <param name="Name">The name in the garage.</param>
/// <param name="Model">The file of its model.</param>
/// <param name="Drive">The wheels that push the car.</param>
/// <param name="Power">The highest power of the engine.</param>
/// <param name="Mass">The mass with a driver.</param>
/// <param name="FrontShare">The part of the weight on the front wheels, when the car stands.</param>
/// <param name="Grip">The grip of its tyres on a dry road.</param>
/// <param name="Redline">The highest speed of the engine, in turns per minute.</param>
/// <param name="Gears">The number of gears.</param>
/// <param name="Price">The price in credits.</param>
/// <param name="Story">One sentence that tells how it drives.</param>
public sealed record CarSpec(
    string Name, string Model, Drive Drive, float Power, float Mass, float FrontShare, float Grip, float Redline, int Gears, int Price, string Story)
{
    public static readonly CarSpec Pip = new(
        "Pip 1.4", "car_hatchback", Drive.Front, 82_000, 960, 0.62f, 1.06f, 6800, 5, 0, "Light and honest, but wide in fast corners");

    public static readonly CarSpec Marlow = new(
        "Marlow GT", "car_sedan", Drive.Rear, 172_000, 1420, 0.51f, 1.12f, 7200, 6, 8_000, "Quick, for a patient foot in the corners");

    public static readonly CarSpec Tundra = new(
        "Tundra R", "car_stationwagon", Drive.All, 228_000, 1590, 0.55f, 1.15f, 6600, 6, 18_000, "Heavy, and strong out of every corner");

    /// <summary>
    /// Gets the taxi, which is lent for the work and never sold.
    /// </summary>
    public static readonly CarSpec Cab = new(
        "Taxi", "car_taxi", Drive.Rear, 105_000, 1450, 0.52f, 1.08f, 5800, 5, 0, "Soft springs, and a clock that runs");

    public static readonly IReadOnlyList<CarSpec> All = [Pip, Marlow, Tundra];

    public static CarSpec Find(string name)
    {
        return All.FirstOrDefault(spec => spec.Name == name) ?? Pip;
    }
}

/// <summary>
/// The numbers of a car with its parts, which the physics uses.
/// </summary>
public sealed record CarSetup
{
    public const float Gravity = 9.81f;
    public const float WheelRadius = 0.31f;
    public const float Wheelbase = 2.5f;
    public const float Drag = 0.4f;

    private const float Efficiency = 0.88f;

    // reaches this speed at the redline of the first gear, in meters per second
    private const float FirstGearSpeed = 15.5f;

    public CarSetup(CarSpec spec, Tuning tuning)
    {
        Spec = spec;
        Tuning = tuning;
        Power = spec.Power * (1 + (0.14f * tuning.Engine));
        Mass = spec.Mass * (1 - (0.045f * tuning.Weight));
        Grip = spec.Grip * (1 + (0.055f * tuning.Tyres));
        BrakeForce = 0.98f + (0.12f * tuning.Brakes);
        TopSpeed = MathF.Cbrt(Power * Efficiency / Drag);
        var last = TopSpeed * (0.98f + (0.06f * tuning.Gearing));
        var first = FirstGearSpeed * (1 + (0.06f * tuning.Gearing));
        GearSpeeds = [.. Enumerable.Range(0, spec.Gears).Select(i => first * MathF.Pow(last / first, MathF.Pow(i / (spec.Gears - 1f), 0.9f)))];
    }

    public CarSpec Spec { get; }

    public Tuning Tuning { get; }

    public float Power { get; }

    public float Mass { get; }

    public float Grip { get; }

    /// <summary>
    /// Gets the strongest braking, as a part of the weight. Good tyres need good brakes.
    /// </summary>
    public float BrakeForce { get; }

    public float TopSpeed { get; }

    /// <summary>
    /// Gets the speed of the car at the redline of each gear.
    /// </summary>
    public IReadOnlyList<float> GearSpeeds { get; }

    /// <summary>
    /// Gets one number that compares two cars, from their power for each kilogram and their grip.
    /// </summary>
    public int Rating => (int)MathF.Round((Power / Mass * 1.6f) + (Grip * 170) + (BrakeForce * 25));

    /// <summary>
    /// Gets the braking that the brakes and the tyres can both give, in meters per second each second.
    /// </summary>
    public float Braking => MathF.Min(BrakeForce, Grip) * Gravity;

    /// <summary>
    /// Gets the force at the wheels with the throttle down.
    /// </summary>
    public float GetForce(int gear, float engineSpeed)
    {
        var ratio = engineSpeed / Spec.Redline;
        // fills the middle and drops a little at the end, as a small petrol engine does
        var curve = ratio < 0.8f ? 0.16f + (1.02f * ratio) : 0.976f + (0.24f * (ratio - 0.8f)) - (3.4f * MathF.Pow(MathF.Max(0, ratio - 0.9f), 2));
        return Power * Efficiency * MathF.Max(0, curve) / (GearSpeeds[gear] * MathF.Max(ratio, 0.05f));
    }
}
