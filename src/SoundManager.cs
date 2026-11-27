using System;
using System.Collections.Generic;
using System.IO;
using System.Media;

namespace DigDug
{
    public enum SfxType
    {
        Harpoon,
        Pump1,
        Pump2,
        Pump3,
        Pop,
        RockWobble,
        RockSmash,
        FireBreath,
        BonusPickup,
        StageClear,
        PlayerDeath,
        ExtraLife,
        StepChirp
    }

    public class SoundManager : IDisposable
    {
        private readonly Dictionary<SfxType, byte[]> _wavCache = new Dictionary<SfxType, byte[]>();
        private SoundPlayer _player;
        private MemoryStream _currentStream;
        private DateTime _lastPlayTime = DateTime.MinValue;
        private SfxType _lastPrioritySfx = SfxType.StepChirp;

        public bool Muted { get; set; }

        public SoundManager()
        {
            Muted = false;
            try
            {
                _player = new SoundPlayer();
                PreGenerateAll();
            }
            catch
            {
                Muted = true;
            }
        }

        private void PreGenerateAll()
        {
            // Short retro square/triangle chiptune effects (22050 Hz, 8-bit PCM mono)
            _wavCache[SfxType.Harpoon] = BuildSweep(780, 320, 0.09f, 0.35f, WaveKind.Square);
            _wavCache[SfxType.Pump1] = BuildSweep(320, 520, 0.08f, 0.40f, WaveKind.Square);
            _wavCache[SfxType.Pump2] = BuildSweep(460, 720, 0.08f, 0.42f, WaveKind.Square);
            _wavCache[SfxType.Pump3] = BuildSweep(640, 980, 0.09f, 0.45f, WaveKind.Square);
            _wavCache[SfxType.Pop] = BuildSequence(new NoteSpec[]
            {
                new NoteSpec(220, 880, 0.05f, 0.50f, WaveKind.Square),
                new NoteSpec(140, 50, 0.14f, 0.55f, WaveKind.Noise)
            });
            _wavCache[SfxType.RockWobble] = BuildSequence(new NoteSpec[]
            {
                new NoteSpec(160, 140, 0.06f, 0.32f, WaveKind.Triangle),
                new NoteSpec(0, 0, 0.03f, 0f, WaveKind.Triangle),
                new NoteSpec(180, 150, 0.06f, 0.32f, WaveKind.Triangle)
            });
            _wavCache[SfxType.RockSmash] = BuildSequence(new NoteSpec[]
            {
                new NoteSpec(140, 45, 0.22f, 0.60f, WaveKind.Noise),
                new NoteSpec(90, 40, 0.10f, 0.40f, WaveKind.Triangle)
            });
            _wavCache[SfxType.FireBreath] = BuildSweep(260, 110, 0.22f, 0.45f, WaveKind.Noise);
            _wavCache[SfxType.BonusPickup] = BuildSequence(new NoteSpec[]
            {
                new NoteSpec(523, 523, 0.07f, 0.38f, WaveKind.Square),
                new NoteSpec(659, 659, 0.07f, 0.38f, WaveKind.Square),
                new NoteSpec(784, 784, 0.07f, 0.38f, WaveKind.Square),
                new NoteSpec(1046, 1046, 0.15f, 0.42f, WaveKind.Square)
            });
            _wavCache[SfxType.StageClear] = BuildSequence(new NoteSpec[]
            {
                new NoteSpec(523, 523, 0.09f, 0.38f, WaveKind.Square),
                new NoteSpec(659, 659, 0.09f, 0.38f, WaveKind.Square),
                new NoteSpec(784, 784, 0.09f, 0.38f, WaveKind.Square),
                new NoteSpec(659, 659, 0.07f, 0.35f, WaveKind.Square),
                new NoteSpec(784, 784, 0.09f, 0.38f, WaveKind.Square),
                new NoteSpec(1046, 1046, 0.24f, 0.42f, WaveKind.Square)
            });
            _wavCache[SfxType.PlayerDeath] = BuildSequence(new NoteSpec[]
            {
                new NoteSpec(494, 440, 0.10f, 0.40f, WaveKind.Square),
                new NoteSpec(415, 370, 0.10f, 0.40f, WaveKind.Square),
                new NoteSpec(330, 262, 0.12f, 0.40f, WaveKind.Square),
                new NoteSpec(220, 110, 0.24f, 0.45f, WaveKind.Square)
            });
            _wavCache[SfxType.ExtraLife] = BuildSequence(new NoteSpec[]
            {
                new NoteSpec(659, 659, 0.08f, 0.40f, WaveKind.Square),
                new NoteSpec(784, 784, 0.08f, 0.40f, WaveKind.Square),
                new NoteSpec(1318, 1318, 0.08f, 0.40f, WaveKind.Square),
                new NoteSpec(1046, 1046, 0.08f, 0.40f, WaveKind.Square),
                new NoteSpec(1174, 1174, 0.08f, 0.40f, WaveKind.Square),
                new NoteSpec(1568, 1568, 0.16f, 0.42f, WaveKind.Square)
            });
            _wavCache[SfxType.StepChirp] = BuildSweep(180, 230, 0.035f, 0.16f, WaveKind.Triangle);
        }

        private int GetPriority(SfxType sfx)
        {
            switch (sfx)
            {
                case SfxType.PlayerDeath:
                case SfxType.StageClear:
                case SfxType.ExtraLife:
                    return 5;
                case SfxType.Pop:
                case SfxType.RockSmash:
                case SfxType.BonusPickup:
                    return 4;
                case SfxType.Pump1:
                case SfxType.Pump2:
                case SfxType.Pump3:
                case SfxType.FireBreath:
                    return 3;
                case SfxType.Harpoon:
                case SfxType.RockWobble:
                    return 2;
                default:
                    return 1;
            }
        }

        public void Play(SfxType sfx)
        {
            if (Muted || _player == null) return;
            byte[] data;
            if (!_wavCache.TryGetValue(sfx, out data)) return;

            DateTime now = DateTime.UtcNow;
            double elapsedMs = (now - _lastPlayTime).TotalMilliseconds;
            // Do not let low-priority sounds interrupt high-priority ones immediately
            if (elapsedMs < 240 && GetPriority(sfx) < GetPriority(_lastPrioritySfx))
            {
                return;
            }

            try
            {
                _lastPlayTime = now;
                _lastPrioritySfx = sfx;
                if (_currentStream != null)
                {
                    _currentStream.Dispose();
                }
                _currentStream = new MemoryStream(data, false);
                _player.Stream = _currentStream;
                _player.Play();
            }
            catch
            {
                // Ignore audio playback issues on headless/no-sound systems
            }
        }

        public void Dispose()
        {
            try
            {
                if (_player != null)
                {
                    _player.Stop();
                    _player.Dispose();
                    _player = null;
                }
                if (_currentStream != null)
                {
                    _currentStream.Dispose();
                    _currentStream = null;
                }
            }
            catch
            {
            }
        }

        private enum WaveKind { Square, Triangle, Noise }

        private struct NoteSpec
        {
            public float StartFreq;
            public float EndFreq;
            public float Duration;
            public float Volume;
            public WaveKind Kind;

            public NoteSpec(float startFreq, float endFreq, float duration, float volume, WaveKind kind)
            {
                StartFreq = startFreq;
                EndFreq = endFreq;
                Duration = duration;
                Volume = volume;
                Kind = kind;
            }
        }

        private static byte[] BuildSweep(float startFreq, float endFreq, float duration, float volume, WaveKind kind)
        {
            return BuildSequence(new NoteSpec[] { new NoteSpec(startFreq, endFreq, duration, volume, kind) });
        }

        private static byte[] BuildSequence(NoteSpec[] notes)
        {
            const int sampleRate = 22050;
            int totalSamples = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                totalSamples += (int)(notes[i].Duration * sampleRate);
            }

            byte[] pcm = new byte[totalSamples];
            Random rng = new Random(1337);
            int offset = 0;
            double phase = 0;

            for (int n = 0; n < notes.Length; n++)
            {
                NoteSpec note = notes[n];
                int count = (int)(note.Duration * sampleRate);
                for (int i = 0; i < count; i++)
                {
                    float t = count > 1 ? (float)i / (count - 1) : 0f;
                    float freq = note.StartFreq + (note.EndFreq - note.StartFreq) * t;
                    float env = 1f;
                    if (t > 0.78f) env = (1f - t) / 0.22f;

                    double val = 0;
                    if (freq > 0.1f && note.Volume > 0f)
                    {
                        phase += (2.0 * Math.PI * freq) / sampleRate;
                        if (note.Kind == WaveKind.Square)
                        {
                            val = Math.Sin(phase) >= 0 ? 1.0 : -1.0;
                        }
                        else if (note.Kind == WaveKind.Triangle)
                        {
                            double cyc = (phase / (2.0 * Math.PI)) % 1.0;
                            if (cyc < 0) cyc += 1.0;
                            val = 4.0 * Math.Abs(cyc - 0.5) - 1.0;
                        }
                        else
                        {
                            val = rng.NextDouble() * 2.0 - 1.0;
                        }
                    }

                    int sample = (int)(128.0 + val * note.Volume * env * 115.0);
                    if (sample < 0) sample = 0;
                    if (sample > 255) sample = 255;
                    pcm[offset + i] = (byte)sample;
                }
                offset += count;
            }

            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write(new char[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + pcm.Length);
                bw.Write(new char[] { 'W', 'A', 'V', 'E' });
                bw.Write(new char[] { 'f', 'm', 't', ' ' });
                bw.Write(16);          // Subchunk1Size
                bw.Write((short)1);    // PCM
                bw.Write((short)1);    // Mono
                bw.Write(sampleRate);  // SampleRate
                bw.Write(sampleRate);  // ByteRate (8-bit mono)
                bw.Write((short)1);    // BlockAlign
                bw.Write((short)8);    // BitsPerSample
                bw.Write(new char[] { 'd', 'a', 't', 'a' });
                bw.Write(pcm.Length);
                bw.Write(pcm);
                return ms.ToArray();
            }
        }
    }
}
