using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace Rogue3D;

/// <summary>
/// Plays the piece of the level, and changes the strength of its voices softly.
/// </summary>
public sealed class RogueMusic : IDisposable
{
    private const float Silence = 0.004f;

    private readonly List<SoundEffect> _sounds = [];
    private readonly Dictionary<Voice, SoundEffectInstance>[] _pieces;

    public RogueMusic()
    {
        // plays all the voices at once, because one after the other makes the player wait
        var voices = Enumerable.Range(0, Score.Count).SelectMany(piece => Enum.GetValues<Voice>().Select(voice => (Piece: piece, Voice: voice)));
        var sounds = voices.AsParallel().Select(entry => (entry.Piece, entry.Voice, Bytes: Score.ToBytes(Score.Play(entry.Piece, entry.Voice)))).ToList();
        _pieces = [.. Enumerable.Range(0, Score.Count).Select(_ => new Dictionary<Voice, SoundEffectInstance>())];
        foreach (var (piece, voice, bytes) in sounds)
        {
            var sound = new SoundEffect(bytes, Score.Rate, AudioChannels.Mono);
            _sounds.Add(sound);
            var instance = sound.CreateInstance();
            (instance.IsLooped, instance.Volume) = (true, 0);
            _pieces[piece][voice] = instance;
        }
    }

    /// <summary>
    /// Gets the strength of a voice. A fight takes the melody back, and adds the bass and the drums.
    /// </summary>
    /// <param name="fight">How much of a fight there is, from 0 to 1.</param>
    public static float GetVolume(Voice voice, float fight)
    {
        return voice switch
        {
            Voice.Pads => 0.2f,
            Voice.Melody => MathHelper.Lerp(0.17f, 0.1f, fight),
            Voice.Bass => 0.2f * fight,
            _ => 0.26f * fight
        };
    }

    /// <param name="strength">The volume of the whole music, from 0 to 1.</param>
    public void Update(int piece, float fight, float strength, float elapsed)
    {
        for (var i = 0; i < _pieces.Length; i++)
        {
            var voices = _pieces[i];
            if (i == piece && voices[Voice.Pads].State != SoundState.Playing)
            {
                // starts all the voices together, because they play the same bars
                foreach (var instance in voices.Values)
                {
                    instance.Play();
                }
            }

            foreach (var (voice, instance) in voices)
            {
                var target = i == piece ? GetVolume(voice, fight) * strength : 0;
                instance.Volume = MathHelper.Lerp(instance.Volume, target, 1 - MathF.Exp(-1.8f * elapsed));
            }

            if (i != piece && voices[Voice.Pads].State == SoundState.Playing && voices.Values.All(instance => instance.Volume < Silence))
            {
                foreach (var instance in voices.Values)
                {
                    instance.Stop();
                }
            }
        }
    }

    public void Dispose()
    {
        foreach (var instance in _pieces.SelectMany(voices => voices.Values))
        {
            instance.Dispose();
        }

        foreach (var sound in _sounds)
        {
            sound.Dispose();
        }
    }
}
