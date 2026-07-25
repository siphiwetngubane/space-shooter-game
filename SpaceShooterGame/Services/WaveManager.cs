namespace SpaceShooterGame.Services
{
    /// <summary>
    /// Provides per-wave difficulty formulas. Wave progression itself is driven
    /// by clearing enemies (see MainForm.UpdateWaveSystem), so this class no
    /// longer runs its own timer — that previously double-spawned waves.
    /// </summary>
    public class WaveManager
    {
        public int CurrentWave { get; private set; }

        public int GetEnemiesForWave(int wave)
        {
            // Steady ramp with a gentle quadratic term.
            return 5 + (wave * 2) + (int)Math.Pow(wave * 0.6, 2);
        }

        public void SetWave(int wave) => CurrentWave = wave;

        public void Reset() => CurrentWave = 0;
    }
}
