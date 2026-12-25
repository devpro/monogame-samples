using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using NVorbis;

namespace FallenKeep;

/// <summary>
/// Plays one piece of music after the other, each one in a loop. A piece fades out while the next one comes in.
/// </summary>
public sealed class MusicPlayer(string folder) : IDisposable
{
    // begins these pieces anew each time, while the piece of an area goes on where a boss has cut it
    private static readonly string[] s_fights = ["guardian", "duel", "keeper", "beast", "queen"];

    // opens every piece at the start, so that the first fight does not stop the picture
    private readonly Dictionary<string, Voice> _voices = Directory.GetFiles(folder, "*.ogg")
        .ToDictionary(file => Path.GetFileNameWithoutExtension(file), file => new Voice(file, s_fights.Contains(Path.GetFileNameWithoutExtension(file))));

    /// <param name="piece">The name of the file, or nothing for silence.</param>
    public void Step(float elapsed, string? piece, float volume)
    {
        foreach (var (name, voice) in _voices)
        {
            voice.Step(elapsed, name == piece ? volume : 0);
        }
    }

    public void Dispose()
    {
        foreach (var voice in _voices.Values)
        {
            voice.Dispose();
        }
    }

    /// <summary>
    /// Reads a file in small parts while it plays, because a whole piece takes much memory.
    /// </summary>
    private sealed class Voice : IDisposable
    {
        private const float FadeTime = 2.5f;
        private const int PartsAhead = 4;

        private readonly VorbisReader _reader;
        private readonly DynamicSoundEffectInstance _sound;
        private readonly float[] _samples;
        private readonly byte[] _bytes;
        private float _volume;

        private readonly bool _beginsAnew;

        public Voice(string path, bool beginsAnew)
        {
            _beginsAnew = beginsAnew;
            _reader = new VorbisReader(path);
            _sound = new DynamicSoundEffectInstance(_reader.SampleRate, _reader.Channels == 1 ? AudioChannels.Mono : AudioChannels.Stereo);
            _samples = new float[_reader.SampleRate / 4 * _reader.Channels];
            _bytes = new byte[_samples.Length * 2];
        }

        public void Step(float elapsed, float goal)
        {
            _volume += MathHelper.Clamp(goal - _volume, -elapsed / FadeTime, elapsed / FadeTime);
            if (_volume <= 0)
            {
                if (_sound.State == SoundState.Playing)
                {
                    _sound.Stop();
                    if (_beginsAnew)
                    {
                        _reader.SeekTo(0);
                    }
                }

                return;
            }

            _sound.Volume = MathHelper.Clamp(_volume, 0, 1);
            while (_sound.PendingBufferCount < PartsAhead)
            {
                Read();
            }

            if (_sound.State != SoundState.Playing)
            {
                _sound.Play();
            }
        }

        public void Dispose()
        {
            _sound.Dispose();
            _reader.Dispose();
        }

        private void Read()
        {
            for (var count = 0; count < _samples.Length;)
            {
                var read = _reader.ReadSamples(_samples, count, _samples.Length - count);
                if (read == 0)
                {
                    // goes on with the start in the same part, so that the loop has no hole
                    _reader.SeekTo(0);
                }

                count += read;
            }

            for (var i = 0; i < _samples.Length; i++)
            {
                BitConverter.TryWriteBytes(_bytes.AsSpan(i * 2), (short)(MathHelper.Clamp(_samples[i], -1, 1) * short.MaxValue));
            }

            _sound.SubmitBuffer(_bytes);
        }
    }
}
