using SpaceShooterGame.Models;

namespace SpaceShooterGame.Services
{
    /// <summary>
    /// Definition of a single achievement plus the condition that unlocks it.
    /// </summary>
    public record AchievementDef(string Id, string Title, string Description, Func<GameState, RunStats, bool> Condition);

    /// <summary>
    /// Per-run counters the achievement conditions can read.
    /// </summary>
    public class RunStats
    {
        public int Score;
        public int Wave;
        public int Combo;
        public int EnemiesKilledThisRun;
        public int BossesKilledThisRun;
        public bool NoDamageRun = true;
    }

    public class AchievementService
    {
        private readonly List<AchievementDef> _defs = new()
        {
            new("first_blood",   "First Blood",     "Destroy your first enemy",        (_, r) => r.EnemiesKilledThisRun >= 1),
            new("centurion",     "Centurion",       "Destroy 100 enemies (all-time)",  (g, _) => g.TotalEnemiesKilled >= 100),
            new("exterminator",  "Exterminator",    "Destroy 1,000 enemies (all-time)",(g, _) => g.TotalEnemiesKilled >= 1000),
            new("combo_10",      "Chain Reaction",  "Reach a 10x combo",               (_, r) => r.Combo >= 10),
            new("combo_25",      "Unstoppable",     "Reach a 25x combo",               (_, r) => r.Combo >= 25),
            new("wave_5",        "Survivor",        "Reach wave 5",                    (_, r) => r.Wave >= 5),
            new("wave_10",       "Veteran",         "Reach wave 10",                   (_, r) => r.Wave >= 10),
            new("wave_20",       "Legend",          "Reach wave 20",                   (_, r) => r.Wave >= 20),
            new("boss_slayer",   "Boss Slayer",     "Defeat your first boss",          (_, r) => r.BossesKilledThisRun >= 1),
            new("score_10k",     "High Roller",     "Score 10,000 points in one run",  (_, r) => r.Score >= 10000),
            new("score_50k",     "Ace Pilot",       "Score 50,000 points in one run",  (_, r) => r.Score >= 50000),
        };

        /// <summary>
        /// Checks all achievements. Returns newly-unlocked definitions and records
        /// them into the persistent game state.
        /// </summary>
        public List<AchievementDef> CheckUnlocks(GameState state, RunStats run)
        {
            var unlocked = new List<AchievementDef>();
            foreach (var def in _defs)
            {
                if (state.UnlockedAchievements.Contains(def.Id)) continue;
                if (def.Condition(state, run))
                {
                    state.UnlockedAchievements.Add(def.Id);
                    unlocked.Add(def);
                }
            }
            return unlocked;
        }

        public int TotalCount => _defs.Count;

        public IEnumerable<AchievementDef> All => _defs;

        public AchievementDef? ById(string id) => _defs.FirstOrDefault(d => d.Id == id);
    }
}
