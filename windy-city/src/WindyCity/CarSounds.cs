using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace WindyCity;

/// <summary>
/// Plays the engine, the nearest rival, the tyres, the wind, the hits and the signals of the start. Stays silent on a machine without an audio device.
/// </summary>
public sealed class CarSounds : IDisposable
{
    // brings the recordings to the same loudness, from the measured level of each one
    private static readonly float[] s_levels = [1, 0.82f, 0.77f, 0.63f, 0.74f, 0.7f, 0.85f, 0.78f];

    private readonly List<SoundEffect> _effects = [];
    private readonly SoundEffectInstance[] _engine = [];
    private readonly SoundEffectInstance[] _rival = [];
    private readonly SoundEffect?[] _signals = [null, null];
    private readonly SoundEffectInstance? _skid;
    private readonly SoundEffectInstance? _wind;
    private readonly SoundEffect[] _impacts = [];
    private float _engineSpeed = 900;
    private float _load;
    private float _volume;
    private float _rivalSpeed = 900;
    private float _rivalVolume;

    public CarSounds(string folder)
    {
        try
        {
            SoundEffect[] layers = [.. Enumerable.Range(1, EngineMix.Count).Select(i => Load(Path.Combine(folder, $"exh-{i}.wav")))];
            _engine = [.. layers.Select(StartLoop)];
            _rival = [.. layers.Select(StartLoop)];
            _signals = [CreateSignal(392, 0.16f), CreateSignal(587, 0.5f)];
            _skid = StartLoop(Load(Path.Combine(folder, "tires_squal_loop.wav")));
            _wind = StartLoop(CreateWind());
            // goes from a light touch to a crash
            _impacts = [.. new[] { "02.wav", "07.wav", "12.wav" }.Select(file => Load(Path.Combine(folder, file)))];
        }
        catch (NoAudioHardwareException)
        {
            Dispose();
            (_engine, _rival, _skid, _wind, _impacts) = ([], [], null, null, []);
        }
    }

    /// <summary>
    /// Follows the car. Without a car, everything goes quiet.
    /// </summary>
    public void Update(Car? car, float throttle, float elapsed)
    {
        // forgets the hit even without a sound, because it counts only once
        var hit = car?.LastHit ?? 0;
        var bump = car?.LastBump ?? 0;
        if (car is not null)
        {
            (car.LastHit, car.LastBump) = (0, 0);
        }

        if (_skid is null || _wind is null)
        {
            return;
        }

        var pace = 1 - MathF.Exp(-14 * elapsed);
        _volume = MathHelper.Lerp(_volume, car is null ? 0 : 1, pace);
        if (car is not null)
        {
            // lets the engine turn faster than the wheels at the start, as a clutch does
            var turns = car.Gear == 0 ? MathF.Max(car.EngineSpeed, car.Setup.Redline * 0.42f * throttle) : car.EngineSpeed;
            _engineSpeed = MathHelper.Lerp(_engineSpeed, turns, pace);
            _load = MathHelper.Lerp(_load, throttle, pace);
        }

        PlayEngine(_engine, _engineSpeed, (0.2f + (0.28f * _load)) * _volume);

        var speed = car is null ? 0 : MathHelper.Clamp(MathF.Abs(car.Speed) / 80, 0, 1);
        _wind.Volume = MathHelper.Lerp(_wind.Volume, 0.4f * speed * speed, pace);
        // needs some speed, because a car that hardly moves does not scream
        var slide = car is null ? 0 : MathHelper.Clamp(car.Handling == Handling.Easy ? (car.Slip - 0.9f) * 1.2f : (car.Slip - 1.05f) * 0.2f, 0, 0.26f) * MathHelper.Clamp(MathF.Abs(car.Speed) / 8, 0, 1)
            // lets tyres scream on a dry road only
            * MathHelper.Clamp((car.RoadGrip - 0.6f) / 0.4f, 0, 1);
        _skid.Volume = MathHelper.Lerp(_skid.Volume, slide, pace * 0.7f);
        _skid.Pitch = -0.25f + (0.2f * speed);
        if (bump > 0.15f && hit <= 1.5f)
        {
            // plays the lightest touch low and soft, as a tyre that meets a kerb
            _impacts[0].Play(0.16f * bump, -0.7f, 0);
        }

        if (hit > 1.5f)
        {
            _impacts[hit < 4 ? 0 : hit < 10 ? 1 : 2].Play(MathHelper.Clamp(hit / 24, 0.1f, 0.5f), 0, 0);
        }
    }

    /// <summary>
    /// Follows the nearest rival. Without one, its engine goes quiet.
    /// </summary>
    /// <param name="offset">Where it is from the player: to the right and ahead, in meters.</param>
    public void UpdateRival(Car? rival, Vector2 offset, float elapsed)
    {
        var pace = 1 - MathF.Exp(-6 * elapsed);
        var distance = offset.Length();
        _rivalVolume = MathHelper.Lerp(_rivalVolume, rival is null ? 0 : 0.2f / (1 + (distance * distance / 160)), pace);
        _rivalSpeed = MathHelper.Lerp(_rivalSpeed, rival?.EngineSpeed ?? 900, pace);
        PlayEngine(_rival, _rivalSpeed, _rivalVolume);
        foreach (var layer in _rival)
        {
            layer.Pan = MathHelper.Clamp(offset.X / (distance + 6), -0.8f, 0.8f);
        }
    }

    /// <summary>
    /// Plays a soft signal of the countdown, or the longer one of the start.
    /// </summary>
    public void Signal(bool isStart)
    {
        _signals[isStart ? 1 : 0]?.Play(0.22f, 0, 0);
    }

    public void Dispose()
    {
        foreach (var loop in new[] { _skid, _wind }.Concat(_engine).Concat(_rival))
        {
            loop?.Dispose();
        }

        foreach (var effect in _effects)
        {
            effect.Dispose();
        }

        _effects.Clear();
    }

    private static void PlayEngine(SoundEffectInstance[] layers, float engineSpeed, float volume)
    {
        var (low, high) = EngineMix.GetLayers(engineSpeed);
        for (var i = 0; i < layers.Length; i++)
        {
            var layer = i == low.Index ? low : i == high.Index ? high : default;
            layers[i].Volume = layer.Volume * s_levels[i] * volume;
            if (layer.Volume > 0)
            {
                layers[i].Pitch = layer.Pitch;
            }
        }
    }

    private static SoundEffectInstance StartLoop(SoundEffect effect)
    {
        var instance = effect.CreateInstance();
        instance.IsLooped = true;
        instance.Volume = 0;
        instance.Play();
        return instance;
    }

    private SoundEffect Load(string path)
    {
        var effect = SoundEffect.FromFile(path);
        _effects.Add(effect);
        return effect;
    }

    private SoundEffect CreateSignal(float pitch, float length)
    {
        const int rate = 44100;
        var bytes = new byte[(int)(rate * length) * 2];
        for (var i = 0; i < bytes.Length / 2; i++)
        {
            var time = i / (float)rate;
            // fades in and out, because a hard edge clicks
            var fade = MathF.Min(1, MathF.Min(time, length - time) / 0.03f);
            BitConverter.TryWriteBytes(bytes.AsSpan(i * 2), (short)(MathF.Sin(time * pitch * MathHelper.TwoPi) * fade * 0.6f * short.MaxValue));
        }

        var effect = new SoundEffect(bytes, rate, AudioChannels.Mono);
        _effects.Add(effect);
        return effect;
    }

    /// <summary>
    /// Makes the wind from low noise, whose end fades into its start so that the loop is not heard.
    /// </summary>
    private SoundEffect CreateWind()
    {
        const int rate = 44100;
        const int fade = rate / 2;
        var random = new Random(11);
        var noise = new float[(rate * 5) + fade];
        var (first, second) = (0f, 0f);
        for (var i = 0; i < noise.Length; i++)
        {
            first += 0.07f * ((random.NextSingle() * 2) - 1 - first);
            second += 0.07f * (first - second);
            noise[i] = second * 5;
        }

        var bytes = new byte[(noise.Length - fade) * 2];
        for (var i = 0; i < noise.Length - fade; i++)
        {
            var share = MathF.Min(1, i / (float)fade);
            var value = (noise[i] * MathF.Sqrt(share)) + (i < fade ? noise[noise.Length - fade + i] * MathF.Sqrt(1 - share) : 0);
            BitConverter.TryWriteBytes(bytes.AsSpan(i * 2), (short)(MathHelper.Clamp(value, -1, 1) * short.MaxValue));
        }

        var effect = new SoundEffect(bytes, rate, AudioChannels.Mono);
        _effects.Add(effect);
        return effect;
    }
}
