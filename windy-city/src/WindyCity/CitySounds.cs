using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace WindyCity;

/// <summary>
/// Plays the life around the player: the engines that pass, the horns, the elevated train, the applause, the street and the rain.
/// </summary>
public sealed class CitySounds : IDisposable
{
    private const int VoiceCount = 5;

    // uses the low recordings only, because nobody in the traffic drives a race
    private const int LayerCount = 3;

    private const float EngineReach = 9;
    private const float TrainReach = 26;

    private readonly List<SoundEffect> _effects = [];
    private readonly List<SoundEffectInstance> _loops = [];
    private readonly Voice[] _voices = [];
    private readonly VoiceChooser<Vehicle> _chooser = new(VoiceCount);
    private readonly SoundEffect[] _horns = [];
    private readonly SoundEffectInstance? _train;
    private readonly SoundEffectInstance? _applause;
    private readonly SoundEffectInstance? _street;
    private readonly SoundEffectInstance? _rain;
    private float _hornRest;

    public CitySounds(string folder)
    {
        try
        {
            SoundEffect[] layers = [.. Enumerable.Range(1, LayerCount).Select(i => Load($"exh-{i}.wav"))];
            var tyres = Keep(SoundMaker.CreateNoise(5, 0.2f, 0.7f, 2.4f));
            _voices = [.. Enumerable.Range(0, VoiceCount).Select(_ => new Voice([.. layers.Select(StartLoop)], StartLoop(tyres)))];
            // goes from the horn of a bus to the one of a small car
            _horns = [.. new[] { 262f, 349, 392, 415 }.Select(pitch => Keep(SoundMaker.CreateHorn(pitch, 0.42f)))];
            (_train, _applause, _street) = (StartLoop(Load("train.wav")), StartLoop(Load("applause.wav")), StartLoop(Load("street.wav")));
            _rain = StartLoop(Keep(SoundMaker.CreateNoise(9, 0.55f, 1, 0.8f)));
        }
        catch (NoAudioHardwareException)
        {
            Dispose();
            (_voices, _horns, _train, _applause, _street, _rain) = ([], [], null, null, null, null);
        }

        SoundEffect Load(string file)
        {
            return Keep(SoundEffect.FromFile(Path.Combine(folder, file)));
        }
    }

    /// <summary>
    /// Fades everything out, for a menu.
    /// </summary>
    public void Quiet(float elapsed)
    {
        var pace = GetPace(5, elapsed);
        foreach (var loop in _loops)
        {
            loop.Volume = Fade(loop.Volume, 0, pace);
        }
    }

    /// <param name="train">The places of the cars of the elevated train.</param>
    public void Update(Car player, CityLife life, Weather weather, IEnumerable<Vector2> train, float elapsed)
    {
        if (_train is null || _applause is null || _street is null || _rain is null)
        {
            return;
        }

        UpdateTraffic(player, life.Traffic, elapsed);
        var pace = GetPace(3, elapsed);
        // hears the train over the street, a little farther than it looks on the map
        var wagon = train.MinBy(place => Vector2.DistanceSquared(place, player.Position)) - player.Position;
        _train.Volume = Fade(_train.Volume, 0.85f * SoundField.GetVolume(MathF.Sqrt(wagon.LengthSquared() + 40), TrainReach), pace);
        _train.Pan = Fade(_train.Pan, SoundField.GetPan(wagon, player.Right), pace);

        var hands = life.Crowd.People.Where(person => person.Motion == Motion.Clap).ToLookup(person => Vector2.Dot(person.Position - player.Position, player.Right) > 0, person => SoundField.GetVolume(Vector2.Distance(person.Position, player.Position), 12));
        var (left, right) = (hands[false].Sum(), hands[true].Sum());
        _applause.Volume = Fade(_applause.Volume, 0.65f * MathF.Min(1, (left + right) / 5), pace);
        _applause.Pan = Fade(_applause.Pan, 0.6f * (right - left) / (left + right + 0.5f), pace);

        // keeps the street under everything else. Snow swallows a part of it, and the night is calmer
        _street.Volume = Fade(_street.Volume, 0.28f * (0.3f + (0.7f * MathF.Min(1, life.Traffic.Count / 60f))) * (weather.SnowCover > 0 ? 0.55f : 1) * (weather.IsNight ? 0.7f : 1), pace);
        _rain.Volume = Fade(_rain.Volume, 0.13f * weather.Wetness, pace);
    }

    public void Dispose()
    {
        foreach (var loop in _loops)
        {
            loop.Dispose();
        }

        foreach (var effect in _effects)
        {
            effect.Dispose();
        }

        _loops.Clear();
        _effects.Clear();
    }

    private static float GetPace(float speed, float elapsed)
    {
        return 1 - MathF.Exp(-speed * elapsed);
    }

    private static float Fade(float from, float to, float pace)
    {
        return MathHelper.Clamp(MathHelper.Lerp(from, to, pace), -1, 1);
    }

    private void UpdateTraffic(Car player, Traffic traffic, float elapsed)
    {
        const float farthest = EngineReach * 5;
        _chooser.Update(
        [
            .. traffic.Vehicles.Where(vehicle => Vector2.DistanceSquared(vehicle.Position, player.Position) < farthest * farthest)
                .OrderBy(vehicle => Vector2.DistanceSquared(vehicle.Position, player.Position))
        ]);
        for (var i = 0; i < _voices.Length; i++)
        {
            _voices[i].Update(_chooser.Owners[i], player, elapsed);
        }

        _hornRest -= elapsed;
        foreach (var vehicle in traffic.Horns)
        {
            var offset = vehicle.Position - player.Position;
            // lets one horn finish before the next one, because a queue behind the player would be a concert
            if (_hornRest > 0 || offset.Length() > 40)
            {
                continue;
            }

            _hornRest = 1.6f;
            var isBig = vehicle.Kind == VehicleKind.Bus || vehicle.Kind == VehicleKind.Van;
            _horns[isBig ? 0 : 1 + (vehicle.Number % (_horns.Length - 1))].Play(0.3f * SoundField.GetVolume(offset.Length(), 16), 0, SoundField.GetPan(offset, player.Right));
        }
    }

    private SoundEffect Keep(SoundEffect effect)
    {
        _effects.Add(effect);
        return effect;
    }

    private SoundEffectInstance StartLoop(SoundEffect effect)
    {
        var instance = effect.CreateInstance();
        instance.IsLooped = true;
        instance.Volume = 0;
        instance.Play();
        _loops.Add(instance);
        return instance;
    }

    /// <summary>
    /// The engine and the tyres of one car that passes.
    /// </summary>
    private sealed class Voice(SoundEffectInstance[] engine, SoundEffectInstance tyres)
    {
        private Vehicle? _owner;
        private float _volume;
        private float _engineSpeed = 900;

        public void Update(Vehicle? vehicle, Car player, float elapsed)
        {
            // goes quiet before it follows another car
            if (vehicle != _owner && _volume < 0.004f)
            {
                _owner = vehicle;
                _engineSpeed = SoundField.GetEngineSpeed(vehicle?.Speed ?? 0);
            }

            var isMine = _owner is not null && _owner == vehicle;
            var offset = (_owner?.Position ?? player.Position) - player.Position;
            _volume = Fade(_volume, isMine ? SoundField.GetVolume(offset.Length(), EngineReach) : 0, GetPace(isMine ? 8 : 14, elapsed));
            if (_owner is null)
            {
                return;
            }

            var isBig = _owner.Kind == VehicleKind.Bus || _owner.Kind == VehicleKind.Van;
            _engineSpeed = MathHelper.Lerp(_engineSpeed, SoundField.GetEngineSpeed(_owner.Speed), GetPace(6, elapsed));
            var pitch = SoundField.GetPitch(offset, _owner.Body.Velocity - player.Velocity);
            var pan = SoundField.GetPan(offset, player.Right);
            var (low, high) = EngineMix.GetLayers(_engineSpeed);
            for (var i = 0; i < engine.Length; i++)
            {
                var layer = i == low.Index ? low : i == high.Index ? high : default;
                engine[i].Volume = Math.Clamp(layer.Volume * _volume * (isBig ? 0.24f : 0.16f), 0, 1);
                engine[i].Pan = pan;
                if (layer.Volume > 0)
                {
                    engine[i].Pitch = MathHelper.Clamp(layer.Pitch + pitch - (isBig ? 0.4f : 0), -1, 1);
                }
            }

            var speed = MathHelper.Clamp((_owner.Body.Velocity - player.Velocity).Length() / 22, 0, 1);
            tyres.Volume = Math.Clamp(_volume * speed * 0.3f, 0, 1);
            tyres.Pan = pan;
            tyres.Pitch = MathHelper.Clamp(pitch + (0.3f * speed) - 0.15f, -1, 1);
        }
    }
}
