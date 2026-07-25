using System.Diagnostics;
using SpaceShooterGame.Models;
using SpaceShooterGame.Services;
using SpaceShooterGame.Enums;
using System.Drawing;
using System.Drawing.Text;

namespace SpaceShooterGame;

public partial class MainForm : Form
{
    private readonly System.Windows.Forms.Timer _gameTimer;
    private readonly Stopwatch _stopwatch;
    private readonly Font _gameFont;
    private readonly Font _bigFont;
    private readonly Font _titleFont;
    private readonly Font _smallFont;

    // Game objects
    private Player _player = new();
    private readonly List<Enemy> _enemies = new();
    private readonly List<Bullet> _bullets = new();
    private readonly List<PowerUp> _powerUps = new();
    private readonly List<FloatingText> _floatingTexts = new();
    private Boss? _currentBoss;

    // Services
    private readonly SoundService _soundService = new();
    private readonly SaveGameService _saveService = new();
    private readonly ParticleSystem _particleSystem = new();
    private readonly WaveManager _waveManager = new();
    private readonly AchievementService _achievements = new();

    // Game state
    private readonly HashSet<Keys> _pressedKeys = new();
    private float _gameTime;
    private float _deltaTime;
    private int _level = 1;
    private GameScreen _screen = GameScreen.Menu;
    private GameState _gameState;
    private RunStats _run = new();

    private float _waveTimer;
    private bool _waitingForWave;
    private bool _newHighScore;

    // Combo system
    private int _comboCount;
    private float _comboTimer;

    // Achievement toasts: (title, description, remaining seconds)
    private readonly List<ToastMsg> _toasts = new();

    // Visual effects
    private float _screenShakeTimer;
    private float _screenShakeIntensity;
    private readonly Random _random = new();
    private readonly List<Star> _stars = new();
    private float _titlePulse;

    private const float FieldW = 800f;
    private const float FieldH = 600f;

    public MainForm()
    {
        InitializeComponent();

        DoubleBuffered = true;
        ClientSize = new Size((int)FieldW, (int)FieldH);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.None;
        Text = "Space Shooter";
        BackColor = Color.Black;

        _gameFont = new Font("Consolas", 12, FontStyle.Bold);
        _bigFont = new Font("Consolas", 36, FontStyle.Bold);
        _titleFont = new Font("Consolas", 52, FontStyle.Bold);
        _smallFont = new Font("Consolas", 10, FontStyle.Bold);

        _gameState = _saveService.LoadGame();

        InitStarfield();

        _stopwatch = new Stopwatch();
        _gameTimer = new System.Windows.Forms.Timer { Interval = 16 }; // ~60 FPS
        _gameTimer.Tick += GameLoop;

        _stopwatch.Start();
        _gameTimer.Start();

        Focus();
        KeyPreview = true;
    }

    // ---------------------------------------------------------------- Setup

    private void InitStarfield()
    {
        _stars.Clear();
        // Three parallax layers: far/dim/slow -> near/bright/fast.
        AddStarLayer(70, 0.6f, 1, 90);
        AddStarLayer(45, 1.3f, 2, 150);
        AddStarLayer(25, 2.6f, 3, 230);
    }

    private void AddStarLayer(int count, float speed, int size, int brightness)
    {
        for (int i = 0; i < count; i++)
        {
            _stars.Add(new Star
            {
                X = (float)_random.NextDouble() * FieldW,
                Y = (float)_random.NextDouble() * FieldH,
                Speed = speed,
                Size = size,
                Brightness = brightness
            });
        }
    }

    private void StartNewGame()
    {
        _player = new Player { X = FieldW / 2 - 25, Y = FieldH - 90 };
        _enemies.Clear();
        _bullets.Clear();
        _powerUps.Clear();
        _floatingTexts.Clear();
        _toasts.Clear();
        _currentBoss = null;
        _particleSystem.Clear();
        _waveManager.Reset();

        _level = 1;
        _gameTime = 0;
        _waveTimer = 0;
        _waitingForWave = false;
        _newHighScore = false;
        _comboCount = 0;
        _comboTimer = 0;
        _screenShakeTimer = 0;
        _screenShakeIntensity = 0;

        _run = new RunStats { Wave = 1 };

        SpawnEnemyWavePublic(_level);
        _screen = GameScreen.Playing;
    }

    // -------------------------------------------------------------- Spawning

    public void SpawnEnemyWavePublic(int waveNumber)
    {
        _waveManager.SetWave(waveNumber);
        int enemyCount = _waveManager.GetEnemiesForWave(waveNumber);

        for (int i = 0; i < enemyCount; i++)
            SpawnEnemy(waveNumber);

        _waitingForWave = false;
    }

    private void SpawnEnemy(int waveNumber)
    {
        EnemyType enemyType = GetRandomEnemyType(waveNumber);
        var enemy = new Enemy(enemyType)
        {
            X = _random.Next(40, (int)FieldW - 80),
            Y = -40 - _random.Next(160)
        };

        ApplyWaveDifficulty(enemy, waveNumber);
        _enemies.Add(enemy);
    }

    private EnemyType GetRandomEnemyType(int wave)
    {
        int roll = _random.Next(100);
        if (wave >= 6 && roll < 12) return EnemyType.Kamikaze;
        if (wave >= 5 && roll < 27) return EnemyType.Tank;
        if (wave >= 4 && roll < 42) return EnemyType.Shooter;
        if (wave >= 3 && roll < 58) return EnemyType.Zigzag;
        if (wave >= 2 && roll < 75) return EnemyType.Fast;
        return EnemyType.Basic;
    }

    private void ApplyWaveDifficulty(Enemy enemy, int wave)
    {
        float multiplier = 1.0f + (wave * 0.08f);
        enemy.SpeedX *= multiplier;
        enemy.Health *= multiplier;
        enemy.MaxHealth = enemy.Health;
        enemy.PointValue = (int)(enemy.PointValue * multiplier);
    }

    public void SpawnBossPublic()
    {
        _currentBoss = new Boss
        {
            X = FieldW / 2 - 65,
            Y = 50,
            Health = 800 + (_level * 200),
            MaxHealth = 800 + (_level * 200)
        };
        _enemies.Clear();
        _soundService.PlaySound("boss");
    }

    public void ActivateBomb()
    {
        foreach (var enemy in _enemies.ToList())
        {
            RegisterKill(enemy.PointValue, enemy.X + enemy.Width / 2, enemy.Y, Color.Orange);
            _run.EnemiesKilledThisRun++;
            _gameState.TotalEnemiesKilled++;
            _particleSystem.CreateExplosion(enemy.X + enemy.Width / 2, enemy.Y + enemy.Height / 2, Color.Orange, 15);
            _enemies.Remove(enemy);
        }

        foreach (var bullet in _bullets.Where(b => b.IsEnemyBullet))
            bullet.IsActive = false;

        _soundService.PlaySound("explosion");
        AddScreenShake(1.5f, 20.0f);
    }

    private void SpawnPowerUp(float x, float y)
    {
        if (_random.NextDouble() > 0.30) return; // 30% drop chance

        var types = Enum.GetValues<PowerUpType>();
        var type = types[_random.Next(types.Length)];

        _powerUps.Add(new PowerUp(type) { X = x, Y = y, SpeedY = 2.0f });
    }

    // ------------------------------------------------------------- Game loop

    private void GameLoop(object? sender, EventArgs e)
    {
        _deltaTime = _stopwatch.ElapsedMilliseconds / 1000f;
        if (_deltaTime > 0.1f) _deltaTime = 0.1f; // clamp after stalls
        _gameTime += _deltaTime;
        _stopwatch.Restart();

        _titlePulse += _deltaTime;
        UpdateStarfield();

        if (_screen == GameScreen.Playing)
            UpdateGame();

        UpdateToasts();
        Invalidate();
    }

    private void UpdateStarfield()
    {
        foreach (var s in _stars)
        {
            s.Y += s.Speed;
            if (s.Y > FieldH)
            {
                s.Y -= FieldH;
                s.X = (float)_random.NextDouble() * FieldW;
            }
        }
    }

    private void UpdateToasts()
    {
        foreach (var t in _toasts) t.Time -= _deltaTime;
        _toasts.RemoveAll(t => t.Time <= 0);
    }

    private void UpdateGame()
    {
        if (_screenShakeTimer > 0) _screenShakeTimer -= _deltaTime;

        _player.Update();

        // Feed homing targets.
        float pcx = _player.X + _player.Width / 2;
        float pcy = _player.Y + _player.Height / 2;
        foreach (var enemy in _enemies)
        {
            if (enemy.Type == EnemyType.Kamikaze)
            {
                enemy.TargetX = pcx;
                enemy.TargetY = pcy;
            }
        }
        if (_currentBoss != null)
        {
            _currentBoss.TargetX = pcx;
            _currentBoss.TargetY = pcy;
        }

        UpdateEnemies();
        UpdateBullets();
        UpdatePowerUps();
        UpdateBoss();
        _particleSystem.Update();

        foreach (var ft in _floatingTexts) ft.Update();
        _floatingTexts.RemoveAll(f => !f.IsActive);

        if (_comboTimer > 0)
        {
            _comboTimer -= _deltaTime;
            if (_comboTimer <= 0) _comboCount = 0;
        }

        UpdateWaveSystem();
        CheckCollisions();
        HandleInput();

        // Occasional free power-up drift-in.
        if (_random.NextDouble() < 0.0015)
            SpawnPowerUp(_random.Next(80, (int)FieldW - 80), -30);

        CheckAchievements();
    }

    private void UpdateWaveSystem()
    {
        if (_currentBoss != null) return;

        if (_enemies.Count == 0 && !_waitingForWave)
        {
            _waitingForWave = true;
            _waveTimer = 3.0f;
        }

        if (_waitingForWave)
        {
            _waveTimer -= _deltaTime;
            if (_waveTimer <= 0)
            {
                _level++;
                _run.Wave = _level;
                if (_level > _gameState.HighestWave) _gameState.HighestWave = _level;

                if (_level % 5 == 0)
                    SpawnBossPublic();
                else
                    SpawnEnemyWavePublic(_level);
            }
        }
    }

    private void UpdateEnemies()
    {
        bool changeDirection = false;

        foreach (var enemy in _enemies.ToList())
        {
            if (!enemy.IsActive)
            {
                _enemies.Remove(enemy);
                continue;
            }

            enemy.Update();

            if (enemy.X <= 0 || enemy.X >= FieldW - enemy.Width)
                changeDirection = true;

            if (enemy.Y >= FieldH - 60)
            {
                if (enemy.Type == EnemyType.Kamikaze)
                {
                    enemy.IsActive = false; // missed its dive
                    continue;
                }
                GameOver();
                return;
            }

            if (enemy.CanShootNow())
            {
                _bullets.Add(new Bullet
                {
                    X = enemy.X + enemy.Width / 2 - 2.5f,
                    Y = enemy.Y + enemy.Height,
                    Width = 6, Height = 6,
                    SpeedY = 4.0f,
                    Damage = 1,
                    IsEnemyBullet = true
                });
                _soundService.PlaySound("enemyShoot");
            }
        }

        if (changeDirection)
        {
            foreach (var enemy in _enemies)
            {
                // Kamikaze steer via homing; don't bounce them.
                if (enemy.Type == EnemyType.Kamikaze) continue;
                enemy.SpeedX *= -1;
                enemy.Y += 22;
            }
        }
    }

    private void UpdateBullets()
    {
        foreach (var bullet in _bullets.ToList())
        {
            if (!bullet.IsActive)
            {
                _bullets.Remove(bullet);
                continue;
            }

            bullet.Update();
            if (bullet.Y < -50 || bullet.Y > FieldH + 50 || bullet.X < -50 || bullet.X > FieldW + 50)
                bullet.IsActive = false;
        }
    }

    private void UpdatePowerUps()
    {
        foreach (var powerUp in _powerUps.ToList())
        {
            if (!powerUp.IsActive)
            {
                _powerUps.Remove(powerUp);
                continue;
            }

            powerUp.Update();
            if (powerUp.Y > FieldH + 50)
                powerUp.IsActive = false;
        }
    }

    private void UpdateBoss()
    {
        if (_currentBoss == null) return;

        _currentBoss.Update();

        foreach (var bullet in _currentBoss.GetBullets())
        {
            if (bullet.Y > FieldH + 50 || bullet.Y < -80 || bullet.X < -80 || bullet.X > FieldW + 80)
                bullet.IsActive = false;
        }

        if (_currentBoss.Health <= 0)
        {
            RegisterKill(_currentBoss.PointValue, _currentBoss.X + _currentBoss.Width / 2, _currentBoss.Y, Color.Magenta);
            _run.BossesKilledThisRun++;
            _gameState.BossesDefeated++;
            _particleSystem.CreateExplosion(_currentBoss.X + _currentBoss.Width / 2,
                _currentBoss.Y + _currentBoss.Height / 2, Color.Magenta, 90);
            _soundService.PlaySound("explosion");
            AddScreenShake(2.0f, 14.0f);
            _currentBoss = null;
            _waitingForWave = true;
            _waveTimer = 2.5f;
        }
    }

    private void HandleInput()
    {
        _player.IsMovingLeft = _pressedKeys.Contains(Keys.Left) || _pressedKeys.Contains(Keys.A);
        _player.IsMovingRight = _pressedKeys.Contains(Keys.Right) || _pressedKeys.Contains(Keys.D);
        _player.IsMovingUp = _pressedKeys.Contains(Keys.Up) || _pressedKeys.Contains(Keys.W);
        _player.IsMovingDown = _pressedKeys.Contains(Keys.Down) || _pressedKeys.Contains(Keys.S);

        if (_pressedKeys.Contains(Keys.Space))
        {
            var newBullets = _player.Shoot(_gameTime);
            if (newBullets.Count > 0)
            {
                _bullets.AddRange(newBullets);
                _soundService.PlaySound("shoot");
                foreach (var bullet in newBullets)
                    _particleSystem.CreateExplosion(bullet.X + bullet.Width / 2, bullet.Y + bullet.Height, Color.Yellow, 2);
            }
        }
    }

    // ------------------------------------------------------------ Collisions

    private void CheckCollisions()
    {
        // Player bullets vs enemies / boss
        foreach (var bullet in _bullets.Where(b => !b.IsEnemyBullet).ToList())
        {
            bool consumed = false;
            foreach (var enemy in _enemies.ToList())
            {
                if (bullet.CollidesWith(enemy))
                {
                    HandleBulletHit(bullet, enemy);
                    consumed = true;
                    break;
                }
            }
            if (consumed) continue;

            if (_currentBoss != null && bullet.CollidesWith(_currentBoss))
            {
                _currentBoss.Health -= bullet.Damage;
                bullet.IsActive = false;
                _particleSystem.CreateExplosion(bullet.X, bullet.Y, Color.Magenta, 6);
                _soundService.PlaySound("hit");
            }
        }

        // Enemy bullets vs player
        foreach (var bullet in _bullets.Where(b => b.IsEnemyBullet).ToList())
        {
            if (bullet.CollidesWith(_player))
            {
                DamagePlayer(bullet.X, bullet.Y, Color.Red);
                bullet.IsActive = false;
                if (_screen == GameScreen.GameOver) return;
            }
        }

        // Boss bullets vs player
        if (_currentBoss != null)
        {
            foreach (var bullet in _currentBoss.GetBullets().ToList())
            {
                if (bullet.CollidesWith(_player))
                {
                    DamagePlayer(bullet.X, bullet.Y, Color.Magenta);
                    bullet.IsActive = false;
                    if (_screen == GameScreen.GameOver) return;
                }
            }
        }

        // Enemies vs player (ramming)
        foreach (var enemy in _enemies.ToList())
        {
            if (enemy.CollidesWith(_player))
            {
                bool wasInvuln = _player.InvulnerabilityTimer > 0 || _player.IsDashing || _player.HasShield;
                DamagePlayer(enemy.X + enemy.Width / 2, enemy.Y + enemy.Height / 2, Color.Red);
                // Dashing through an enemy destroys it.
                if (_player.IsDashing || !wasInvuln)
                {
                    _particleSystem.CreateExplosion(enemy.X + enemy.Width / 2, enemy.Y + enemy.Height / 2, Color.Red, 18);
                    _enemies.Remove(enemy);
                }
                if (_screen == GameScreen.GameOver) return;
                break;
            }
        }

        // Power-ups vs player
        foreach (var powerUp in _powerUps.ToList())
        {
            if (powerUp.CollidesWith(_player))
            {
                powerUp.ApplyEffect(_player, this);
                _floatingTexts.Add(new FloatingText(powerUp.X, powerUp.Y - 6,
                    PowerUp.LabelFor(powerUp.Type), PowerUp.ColorFor(powerUp.Type), 12f, 1.1f));
                _powerUps.Remove(powerUp);
                _soundService.PlaySound("powerup");
                _particleSystem.CreateExplosion(powerUp.X + powerUp.Width / 2, powerUp.Y + powerUp.Height / 2, Color.Gold, 15);
            }
        }
    }

    private void DamagePlayer(float x, float y, Color color)
    {
        if (_player.InvulnerabilityTimer > 0 || _player.IsDashing) return;

        _player.TakeDamage();
        _run.NoDamageRun = false;
        _comboCount = 0;
        _comboTimer = 0;
        _particleSystem.CreateExplosion(x, y, color, 10);
        _soundService.PlaySound("explosion");
        AddScreenShake(0.5f, 9.0f);

        if (_player.Lives <= 0)
            GameOver();
    }

    private void HandleBulletHit(Bullet bullet, Enemy enemy)
    {
        enemy.Health -= bullet.Damage;
        // Laser pierces basic enemies once; normal bullets are consumed.
        if (!bullet.IsLaser)
            bullet.IsActive = false;

        if (enemy.Health <= 0)
        {
            _enemies.Remove(enemy);
            _run.EnemiesKilledThisRun++;
            _gameState.TotalEnemiesKilled++;

            RegisterKill(enemy.PointValue, enemy.X + enemy.Width / 2, enemy.Y, Color.White);

            _particleSystem.CreateExplosion(enemy.X + enemy.Width / 2, enemy.Y + enemy.Height / 2, Color.OrangeRed, 15);
            _soundService.PlaySound("explosion");
            AddScreenShake(0.25f, 4.0f);
            SpawnPowerUp(enemy.X, enemy.Y);
        }
        else
        {
            _particleSystem.CreateExplosion(bullet.X, bullet.Y, Color.Orange, 4);
            _soundService.PlaySound("hit");
        }
    }

    // -------------------------------------------------------- Score / combo

    private void RegisterKill(int basePoints, float x, float y, Color popupColor)
    {
        _comboCount++;
        _comboTimer = 2.5f;
        if (_comboCount > _run.Combo) _run.Combo = _comboCount;
        if (_comboCount > _gameState.BestCombo) _gameState.BestCombo = _comboCount;

        float mult = ComboMultiplier();
        int gained = (int)Math.Round(basePoints * mult);
        _player.Score += gained;
        _run.Score = _player.Score;

        _floatingTexts.Add(new FloatingText(x, y, $"+{gained}", popupColor, 11f, 0.9f));
        if (_comboCount >= 3)
            _floatingTexts.Add(new FloatingText(x, y - 16, $"{_comboCount}x", Color.Gold, 13f, 0.9f));
    }

    private float ComboMultiplier() => 1f + Math.Min(_comboCount - 1, 30) * 0.1f;

    private void CheckAchievements()
    {
        var newly = _achievements.CheckUnlocks(_gameState, _run);
        if (newly.Count == 0) return;

        foreach (var a in newly)
        {
            _toasts.Add(new ToastMsg { Title = a.Title, Description = a.Description, Time = 4f });
            _soundService.PlaySound("powerup");
        }
        _saveService.SaveGame(_gameState);
    }

    private void AddScreenShake(float duration, float intensity)
    {
        _screenShakeTimer = duration;
        _screenShakeIntensity = intensity;
    }

    private void GameOver()
    {
        _screen = GameScreen.GameOver;

        _particleSystem.CreateExplosion(_player.X + _player.Width / 2, _player.Y + _player.Height / 2, Color.White, 50);
        AddScreenShake(2.0f, 20.0f);
        _soundService.PlaySound("explosion");

        if (_player.Score > _gameState.HighScore)
        {
            _gameState.HighScore = _player.Score;
            _newHighScore = true;
        }
        _gameState.TotalGamesPlayed++;
        _gameState.LastPlayed = DateTime.Now;
        CheckAchievements();
        _saveService.SaveGame(_gameState);
    }

    // -------------------------------------------------------------- Painting

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        float shakeX = 0, shakeY = 0;
        if (_screenShakeTimer > 0)
        {
            shakeX = (float)(_random.NextDouble() - 0.5) * _screenShakeIntensity;
            shakeY = (float)(_random.NextDouble() - 0.5) * _screenShakeIntensity;
        }
        g.TranslateTransform(shakeX, shakeY);

        DrawBackground(g);

        if (_screen == GameScreen.Menu)
        {
            DrawMenu(g);
            DrawToasts(g);
            return;
        }

        foreach (var enemy in _enemies) enemy.Draw(g);
        foreach (var bullet in _bullets) bullet.Draw(g);
        foreach (var powerUp in _powerUps) powerUp.Draw(g);
        _currentBoss?.Draw(g);
        _player.Draw(g);
        _particleSystem.Draw(g);
        foreach (var ft in _floatingTexts) ft.Draw(g, _gameFont);

        DrawHUD(g);

        if (_waitingForWave && _currentBoss == null)
            DrawWaveTransitionMessage(g);

        if (_screen == GameScreen.GameOver) DrawGameOverScreen(g);
        if (_screen == GameScreen.Paused) DrawPauseScreen(g);

        DrawToasts(g);
    }

    private void DrawBackground(Graphics g)
    {
        g.Clear(Color.FromArgb(6, 6, 18));

        foreach (var s in _stars)
        {
            using var b = new SolidBrush(Color.FromArgb(s.Brightness, s.Brightness, Math.Min(255, s.Brightness + 25)));
            g.FillRectangle(b, s.X, s.Y, s.Size, s.Size);
        }

        using var nebula = new SolidBrush(Color.FromArgb(26, 40, 10, 70));
        g.FillRectangle(nebula, 0, 0, FieldW, FieldH);
    }

    private void DrawHUD(Graphics g)
    {
        g.DrawString($"SCORE {_player.Score}", _gameFont, Brushes.White, 10, 10);
        g.DrawString($"BEST  {_gameState.HighScore}", _smallFont, Brushes.Gold, 10, 32);
        g.DrawString($"WAVE {_level}", _gameFont, Brushes.Cyan, 10, 52);

        // Lives as little ships
        g.DrawString("LIVES", _smallFont, Brushes.Lime, 10, 78);
        for (int i = 0; i < _player.Lives; i++)
        {
            float lx = 70 + i * 18;
            g.FillPolygon(Brushes.LimeGreen, new[]
            {
                new PointF(lx + 6, 78),
                new PointF(lx + 12, 90),
                new PointF(lx, 90)
            });
        }

        // Combo meter
        if (_comboCount >= 2)
        {
            string ctxt = $"COMBO x{_comboCount}  ({ComboMultiplier():0.0}x)";
            g.DrawString(ctxt, _gameFont, Brushes.Gold, 10, 100);
            float w = 150 * Math.Clamp(_comboTimer / 2.5f, 0, 1);
            g.FillRectangle(Brushes.DarkGoldenrod, 10, 122, 150, 5);
            g.FillRectangle(Brushes.Gold, 10, 122, w, 5);
        }

        // Active buff bars (top-right)
        float by = 10;
        by = DrawBuffBar(g, by, "WEAPON " + WeaponName(), _player.WeaponTimer, 12f, Color.Orange);
        by = DrawBuffBar(g, by, "SHIELD", _player.ShieldTimer, 10f, Color.Cyan);
        by = DrawBuffBar(g, by, "SPEED", _player.SpeedBoostTimer, 8f, Color.Yellow);
        by = DrawBuffBar(g, by, "RAPID", _player.RapidFireTimer, 8f, Color.HotPink);

        // Dash cooldown indicator
        string dash = _player.DashCooldown > 0 ? $"DASH {_player.DashCooldown:0.0}s" : "DASH READY";
        g.DrawString(dash, _smallFont, _player.DashCooldown > 0 ? Brushes.Gray : Brushes.LightGreen, FieldW - 130, FieldH - 48);

        string bombHint = _player.Score >= 1000 ? "BOMB READY [B]" : "BOMB 1000pts";
        g.DrawString(bombHint, _smallFont, _player.Score >= 1000 ? Brushes.Orange : Brushes.Gray, FieldW - 130, FieldH - 30);

        // Boss health bar
        if (_currentBoss != null)
        {
            float pct = _currentBoss.Health / _currentBoss.MaxHealth;
            int barWidth = 320, barHeight = 18;
            float barX = FieldW / 2 - barWidth / 2, barY = 34;
            g.FillRectangle(Brushes.DarkRed, barX, barY, barWidth, barHeight);
            g.FillRectangle(Brushes.Red, barX, barY, barWidth * pct, barHeight);
            g.DrawRectangle(Pens.White, barX, barY, barWidth, barHeight);
            var label = "BOSS";
            var ls = g.MeasureString(label, _smallFont);
            g.DrawString(label, _smallFont, Brushes.White, FieldW / 2 - ls.Width / 2, barY - 16);
        }

        g.DrawString($"SFX:{(_soundService.IsSoundEnabled ? "ON" : "OFF")} [M]", _smallFont, Brushes.Gray, 10, FieldH - 24);
    }

    private float DrawBuffBar(Graphics g, float y, string label, float timer, float max, Color color)
    {
        if (timer <= 0) return y;
        float x = FieldW - 170;
        using (var lb = new SolidBrush(color))
            g.DrawString(label, _smallFont, lb, x, y);
        float pct = Math.Clamp(timer / max, 0, 1);
        g.FillRectangle(Brushes.DimGray, x, y + 15, 150, 5);
        using var b = new SolidBrush(color);
        g.FillRectangle(b, x, y + 15, 150 * pct, 5);
        return y + 26;
    }

    private string WeaponName() => _player.CurrentWeapon.Type switch
    {
        WeaponType.Triple => "TRIPLE",
        WeaponType.Laser => "LASER",
        WeaponType.Spread => "SPREAD",
        _ => "STANDARD"
    };

    private void DrawToasts(Graphics g)
    {
        float y = 60;
        foreach (var t in _toasts)
        {
            float alpha = Math.Clamp(t.Time, 0, 1);
            int a = (int)(220 * Math.Min(1f, alpha + 0.3f));
            string line1 = "ACHIEVEMENT UNLOCKED";
            string line2 = t.Title;
            var s2 = g.MeasureString(line2, _gameFont);
            float boxW = Math.Max(240, s2.Width + 40);
            float x = FieldW / 2 - boxW / 2;

            using (var bg = new SolidBrush(Color.FromArgb(Math.Min(200, a), 30, 30, 10)))
                g.FillRectangle(bg, x, y, boxW, 46);
            using (var pen = new Pen(Color.FromArgb(a, Color.Gold), 2))
                g.DrawRectangle(pen, x, y, boxW, 46);
            using (var b1 = new SolidBrush(Color.FromArgb(a, Color.Gold)))
                g.DrawString(line1, _smallFont, b1, x + 12, y + 6);
            using (var b2 = new SolidBrush(Color.FromArgb(a, Color.White)))
                g.DrawString(line2, _gameFont, b2, x + 12, y + 22);
            y += 54;
        }
    }

    private void DrawMenu(Graphics g)
    {
        float pulse = (float)(Math.Sin(_titlePulse * 2) * 0.5 + 0.5);

        string title = "SPACE SHOOTER";
        var ts = g.MeasureString(title, _titleFont);
        float tx = FieldW / 2 - ts.Width / 2;
        float ty = 70;
        for (int i = 4; i >= 1; i--)
        {
            using var glow = new SolidBrush(Color.FromArgb(40, Color.Cyan));
            g.DrawString(title, _titleFont, glow, tx - i, ty - i);
            g.DrawString(title, _titleFont, glow, tx + i, ty + i);
        }
        g.DrawString(title, _titleFont, Brushes.White, tx, ty);

        string sub = "D E L U X E   E D I T I O N";
        var ss = g.MeasureString(sub, _gameFont);
        g.DrawString(sub, _gameFont, Brushes.Cyan, FieldW / 2 - ss.Width / 2, ty + ts.Height);

        // Controls
        string[] controls =
        {
            "MOVE   WASD / Arrow Keys",
            "SHOOT  Space (hold)",
            "DASH   Shift (brief i-frames)",
            "BOMB   B  (costs 1000 pts)",
            "PAUSE  P   |   MUTE  M"
        };
        float cy = 250;
        foreach (var c in controls)
        {
            var cs = g.MeasureString(c, _smallFont);
            g.DrawString(c, _smallFont, Brushes.LightGray, FieldW / 2 - cs.Width / 2, cy);
            cy += 22;
        }

        // Stats
        string stats = $"High Score {_gameState.HighScore}    Games {_gameState.TotalGamesPlayed}    " +
                       $"Kills {_gameState.TotalEnemiesKilled}    Bosses {_gameState.BossesDefeated}";
        var sts = g.MeasureString(stats, _smallFont);
        g.DrawString(stats, _smallFont, Brushes.Gray, FieldW / 2 - sts.Width / 2, cy + 8);

        string ach = $"Achievements  {_gameState.UnlockedAchievements.Count} / {_achievements.TotalCount}";
        var achs = g.MeasureString(ach, _smallFont);
        g.DrawString(ach, _smallFont, Brushes.Gold, FieldW / 2 - achs.Width / 2, cy + 28);

        // Prompt
        string prompt = "PRESS  ENTER  TO  PLAY";
        var ps = g.MeasureString(prompt, _bigFont);
        int pa = (int)(120 + pulse * 135);
        using var pb = new SolidBrush(Color.FromArgb(pa, Color.Lime));
        g.DrawString(prompt, _bigFont, pb, FieldW / 2 - ps.Width / 2, 470);

        string quit = "ESC to quit";
        var qs = g.MeasureString(quit, _smallFont);
        g.DrawString(quit, _smallFont, Brushes.DimGray, FieldW / 2 - qs.Width / 2, 540);
    }

    private void DrawWaveTransitionMessage(Graphics g)
    {
        var message = _level == 1 ? "GET READY!" : (_level % 5 == 4 ? "BOSS APPROACHING!" : $"WAVE {_level + 1}");
        var textSize = g.MeasureString(message, _bigFont);
        float x = FieldW / 2 - textSize.Width / 2;
        float y = FieldH / 2 - textSize.Height / 2;

        using (var bg = new SolidBrush(Color.FromArgb(120, 0, 0, 50)))
            g.FillRectangle(bg, x - 20, y - 20, textSize.Width + 40, textSize.Height + 40);

        for (int i = 0; i < 3; i++)
        {
            g.DrawString(message, _bigFont, Brushes.Cyan, x - i, y - i);
            g.DrawString(message, _bigFont, Brushes.Cyan, x + i, y + i);
        }
        g.DrawString(message, _bigFont, Brushes.White, x, y);

        var countdown = $"Starting in {_waveTimer:F1}";
        var cs = g.MeasureString(countdown, _gameFont);
        g.DrawString(countdown, _gameFont, Brushes.Yellow, FieldW / 2 - cs.Width / 2, y + textSize.Height + 20);
    }

    private void DrawGameOverScreen(Graphics g)
    {
        using var overlay = new SolidBrush(Color.FromArgb(190, 0, 0, 0));
        g.FillRectangle(overlay, ClientRectangle);

        var text = "GAME OVER";
        var ts = g.MeasureString(text, _bigFont);
        float x = FieldW / 2 - ts.Width / 2;
        float y = 120;
        for (int i = 0; i < 5; i++)
        {
            g.DrawString(text, _bigFont, Brushes.DarkRed, x - i, y - i);
            g.DrawString(text, _bigFont, Brushes.DarkRed, x + i, y + i);
        }
        g.DrawString(text, _bigFont, Brushes.Red, x, y);

        string[] lines =
        {
            $"Final Score : {_player.Score}",
            $"High Score  : {_gameState.HighScore}" + (_newHighScore ? "   NEW!" : ""),
            $"Wave Reached: {_level}",
            $"Best Combo  : {_run.Combo}x",
            $"Enemies     : {_run.EnemiesKilledThisRun}"
        };
        float ly = y + ts.Height + 20;
        foreach (var line in lines)
        {
            var ls = g.MeasureString(line, _gameFont);
            var brush = line.Contains("NEW!") ? Brushes.Gold : Brushes.White;
            g.DrawString(line, _gameFont, brush, FieldW / 2 - ls.Width / 2, ly);
            ly += 28;
        }

        string prompt = "R  Restart      ENTER  Menu";
        var ps = g.MeasureString(prompt, _gameFont);
        g.DrawString(prompt, _gameFont, Brushes.Lime, FieldW / 2 - ps.Width / 2, ly + 20);
    }

    private void DrawPauseScreen(Graphics g)
    {
        using var overlay = new SolidBrush(Color.FromArgb(140, 0, 0, 0));
        g.FillRectangle(overlay, ClientRectangle);

        var text = "PAUSED";
        var ts = g.MeasureString(text, _bigFont);
        g.DrawString(text, _bigFont, Brushes.White, FieldW / 2 - ts.Width / 2, FieldH / 2 - ts.Height);

        string[] lines = { "P / ESC  Resume", "Q  Quit to Menu", "M  Toggle Sound" };
        float ly = FieldH / 2 + 10;
        foreach (var line in lines)
        {
            var ls = g.MeasureString(line, _gameFont);
            g.DrawString(line, _gameFont, Brushes.Yellow, FieldW / 2 - ls.Width / 2, ly);
            ly += 26;
        }
    }

    // ----------------------------------------------------------------- Input

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Windows fires KeyDown repeatedly while a key is held; edge-trigger
        // one-shot actions (dash, bomb, menu selection) on the first press only.
        bool isRepeat = _pressedKeys.Contains(e.KeyCode);
        _pressedKeys.Add(e.KeyCode);

        if (e.KeyCode == Keys.M && !isRepeat)
            _soundService.ToggleSound();

        switch (_screen)
        {
            case GameScreen.Menu:
                if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && !isRepeat) StartNewGame();
                else if (e.KeyCode == Keys.Escape) Close();
                break;

            case GameScreen.Playing:
                if ((e.KeyCode == Keys.P || e.KeyCode == Keys.Escape) && !isRepeat)
                    _screen = GameScreen.Paused;
                else if (e.KeyCode == Keys.ShiftKey && !isRepeat)
                {
                    if (_player.TryDash())
                    {
                        _soundService.PlaySound("dash");
                        _particleSystem.CreateExplosion(_player.X + _player.Width / 2, _player.Y + _player.Height, Color.Cyan, 12);
                    }
                }
                else if (e.KeyCode == Keys.B && !isRepeat && _player.Score >= 1000)
                {
                    _player.Score -= 1000;
                    ActivateBomb();
                }
                break;

            case GameScreen.Paused:
                if ((e.KeyCode == Keys.P || e.KeyCode == Keys.Escape) && !isRepeat) _screen = GameScreen.Playing;
                else if (e.KeyCode == Keys.Q) _screen = GameScreen.Menu;
                break;

            case GameScreen.GameOver:
                if (e.KeyCode == Keys.R && !isRepeat) StartNewGame();
                else if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape) && !isRepeat) _screen = GameScreen.Menu;
                break;
        }

        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        _pressedKeys.Remove(e.KeyCode);
        base.OnKeyUp(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _gameTimer?.Stop();
        _gameFont?.Dispose();
        _bigFont?.Dispose();
        _titleFont?.Dispose();
        _smallFont?.Dispose();
        base.OnFormClosed(e);
    }

    // Small helper types
    private sealed class Star
    {
        public float X, Y, Speed;
        public int Size;
        public int Brightness;
    }

    private sealed class ToastMsg
    {
        public string Title = "";
        public string Description = "";
        public float Time;
    }
}
