using System.Media;

namespace SpaceShooterGame.Services
{
    /// <summary>
    /// Generates short retro sound effects procedurally as in-memory WAV data,
    /// falling back to system sounds if synthesis or playback is unavailable.
    /// </summary>
    public class SoundService
    {
        private const int SampleRate = 44100;
        private readonly Dictionary<string, SoundPlayer> _players = new();
        private bool _soundEnabled = true;
        private bool _synthOk = true;

        public SoundService()
        {
            try
            {
                _players["shoot"] = Build(ToneSweep(880, 500, 0.07, 0.18, square: true));
                _players["enemyShoot"] = Build(ToneSweep(300, 160, 0.09, 0.15, square: true));
                _players["explosion"] = Build(Noise(0.28, 0.30));
                _players["powerup"] = Build(Arpeggio(new[] { 523, 659, 784, 1047 }, 0.06, 0.22));
                _players["boss"] = Build(ToneSweep(160, 90, 0.6, 0.35, square: false));
                _players["hit"] = Build(ToneSweep(500, 380, 0.05, 0.16, square: true));
                _players["dash"] = Build(ToneSweep(400, 900, 0.12, 0.16, square: false));

                foreach (var p in _players.Values) p.LoadAsync();
            }
            catch
            {
                _synthOk = false;
            }
        }

        public void PlaySound(string soundName)
        {
            if (!_soundEnabled) return;

            if (_synthOk && _players.TryGetValue(soundName, out var player))
            {
                try { player.Play(); return; }
                catch { /* fall through to system sounds */ }
            }

            try
            {
                switch (soundName)
                {
                    case "shoot": case "hit": case "dash": SystemSounds.Beep.Play(); break;
                    case "explosion": SystemSounds.Exclamation.Play(); break;
                    case "powerup": SystemSounds.Asterisk.Play(); break;
                    case "boss": SystemSounds.Hand.Play(); break;
                }
            }
            catch { }
        }

        public void ToggleSound() => _soundEnabled = !_soundEnabled;
        public bool IsSoundEnabled => _soundEnabled;

        // --- Synthesis helpers ---

        private static SoundPlayer Build(float[] samples)
        {
            var ms = new MemoryStream();
            WriteWav(ms, samples);
            ms.Position = 0;
            return new SoundPlayer(ms);
        }

        private static float[] ToneSweep(double startHz, double endHz, double seconds, double volume, bool square)
        {
            int n = (int)(SampleRate * seconds);
            var buf = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                double hz = startHz + (endHz - startHz) * t;
                phase += 2 * Math.PI * hz / SampleRate;
                double s = square ? (Math.Sin(phase) >= 0 ? 1 : -1) : Math.Sin(phase);
                buf[i] = (float)(s * volume * Envelope(t));
            }
            return buf;
        }

        private static float[] Noise(double seconds, double volume)
        {
            int n = (int)(SampleRate * seconds);
            var buf = new float[n];
            var rng = new Random();
            double low = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                double white = rng.NextDouble() * 2 - 1;
                low = low * 0.6 + white * 0.4; // simple low-pass for a duller "boom"
                buf[i] = (float)(low * volume * (1 - t) * (1 - t));
            }
            return buf;
        }

        private static float[] Arpeggio(int[] notes, double perNote, double volume)
        {
            var parts = new List<float>();
            foreach (var hz in notes)
            {
                int n = (int)(SampleRate * perNote);
                double phase = 0;
                for (int i = 0; i < n; i++)
                {
                    double t = (double)i / n;
                    phase += 2 * Math.PI * hz / SampleRate;
                    parts.Add((float)(Math.Sin(phase) * volume * Envelope(t)));
                }
            }
            return parts.ToArray();
        }

        private static double Envelope(double t)
        {
            const double attack = 0.05, release = 0.25;
            if (t < attack) return t / attack;
            if (t > 1 - release) return (1 - t) / release;
            return 1.0;
        }

        private static void WriteWav(Stream stream, float[] samples)
        {
            using var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
            int dataBytes = samples.Length * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' });
            w.Write(36 + dataBytes);
            w.Write(new[] { 'W', 'A', 'V', 'E' });
            w.Write(new[] { 'f', 'm', 't', ' ' });
            w.Write(16);                 // fmt chunk size
            w.Write((short)1);           // PCM
            w.Write((short)1);           // mono
            w.Write(SampleRate);
            w.Write(SampleRate * 2);     // byte rate
            w.Write((short)2);           // block align
            w.Write((short)16);          // bits per sample
            w.Write(new[] { 'd', 'a', 't', 'a' });
            w.Write(dataBytes);
            foreach (var s in samples)
            {
                short v = (short)(Math.Clamp(s, -1f, 1f) * short.MaxValue);
                w.Write(v);
            }
            w.Flush();
        }
    }
}
