using System.Drawing;
using SpaceShooterGame.Enums;

namespace SpaceShooterGame.Models
{
    public class Boss : Enemy
    {
        public int Phase { get; private set; } = 1;
        private float _shootTimer;
        private float _telegraph;      // brief warning flash before a big attack
        private float _burstTimer;
        private float _wobble;
        private readonly List<Bullet> _bossBullets = new();

        public Boss() : base(EnemyType.Basic)
        {
            Type = EnemyType.Boss;
            Width = 130;
            Height = 84;
            SpeedX = 1.6f;
            PointValue = 5000;
            Health = 1000;
            MaxHealth = 1000;
        }

        public override void Update()
        {
            // Horizontal patrol (don't call Enemy's per-type vertical wander).
            X += SpeedX;
            if (X <= 10 || X >= Player.FieldWidth - Width - 10)
                SpeedX *= -1;

            _wobble += 0.03f;
            Y = 50 + (float)Math.Sin(_wobble) * 20;

            _shootTimer += 0.016f;
            float interval = 1.5f / Phase;
            if (_telegraph > 0) _telegraph -= 0.016f;

            if (_shootTimer >= interval)
            {
                Shoot();
                _shootTimer = 0;
            }

            // Phase 3 also fires periodic radial bursts (telegraphed).
            if (Phase == 3)
            {
                _burstTimer += 0.016f;
                if (_burstTimer >= 3.5f && _telegraph <= 0)
                    _telegraph = 0.7f;
                if (_burstTimer >= 4.2f)
                {
                    RadialBurst();
                    _burstTimer = 0;
                }
            }

            foreach (var bullet in _bossBullets)
                bullet.Update();
            _bossBullets.RemoveAll(b => !b.IsActive);

            if (Health <= MaxHealth * 0.66f && Phase == 1)
            {
                Phase = 2;
                SpeedX *= 1.4f;
            }
            else if (Health <= MaxHealth * 0.33f && Phase == 2)
            {
                Phase = 3;
                SpeedX *= 1.2f;
            }
        }

        private void Shoot()
        {
            float cx = X + Width / 2 - 2.5f;
            float by = Y + Height;

            if (Phase == 1)
            {
                _bossBullets.Add(NewBullet(cx, by, 0, 4.2f, 2));
            }
            else if (Phase == 2)
            {
                for (int i = -1; i <= 1; i++)
                    _bossBullets.Add(NewBullet(cx + i * 22, by, i * 0.6f, 4.2f, 2));
            }
            else // Phase 3: aimed shot at the player
            {
                float dx = TargetX - (X + Width / 2);
                float dy = TargetY - by;
                float dist = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
                float sp = 4.6f;
                _bossBullets.Add(NewBullet(cx, by, dx / dist * sp, dy / dist * sp, 2));
            }
        }

        private void RadialBurst()
        {
            float cx = X + Width / 2 - 2.5f;
            float cy = Y + Height / 2;
            for (int i = 0; i < 12; i++)
            {
                double a = Math.PI * 2 * i / 12;
                _bossBullets.Add(NewBullet(cx, cy, (float)Math.Cos(a) * 3.2f, (float)Math.Sin(a) * 3.2f, 1));
            }
        }

        private static Bullet NewBullet(float x, float y, float sx, float sy, int dmg) => new()
        {
            X = x,
            Y = y,
            Width = 8,
            Height = 8,
            SpeedX = sx,
            SpeedY = sy,
            Damage = dmg,
            IsEnemyBullet = true
        };

        public override void Draw(Graphics g)
        {
            // Telegraph flash
            if (_telegraph > 0 && (int)(_telegraph * 12) % 2 == 0)
            {
                using var warn = new SolidBrush(Color.FromArgb(60, Color.Red));
                g.FillEllipse(warn, X - 30, Y - 30, Width + 60, Height + 60);
            }

            using var bossBrush = new SolidBrush(Color.FromArgb(120, 20, 20));
            g.FillRectangle(bossBrush, X, Y, Width, Height);
            using var bossPen = new Pen(Color.Red, 3);
            g.DrawRectangle(bossPen, X, Y, Width, Height);

            using var detailBrush = new SolidBrush(Color.Yellow);
            g.FillRectangle(detailBrush, X + 12, Y + 12, Width - 24, 10);
            g.FillRectangle(detailBrush, X + 12, Y + Height - 22, Width - 24, 10);

            // Core "eye"
            Color coreColor = Phase switch { 3 => Color.Magenta, 2 => Color.Orange, _ => Color.Cyan };
            using (var core = new SolidBrush(coreColor))
                g.FillEllipse(core, X + Width / 2 - 14, Y + Height / 2 - 14, 28, 28);
            g.DrawEllipse(Pens.White, X + Width / 2 - 14, Y + Height / 2 - 14, 28, 28);

            using var phaseFont = new Font("Consolas", 9, FontStyle.Bold);
            g.DrawString($"PHASE {Phase}", phaseFont, Brushes.White, X + Width / 2 - 26, Y + Height + 2);

            foreach (var bullet in _bossBullets)
                bullet.Draw(g);
        }

        public List<Bullet> GetBullets() => _bossBullets;
    }
}
