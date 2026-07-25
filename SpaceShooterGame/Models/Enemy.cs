using SpaceShooterGame.Enums;
using System.Drawing;

namespace SpaceShooterGame.Models
{
    public class Enemy : GameObject
    {
        public EnemyType Type { get; set; }
        public int PointValue { get; set; } = 100;
        public float MaxHealth { get; set; } = 1;

        // For homing enemies (set by the game each frame).
        public float TargetX { get; set; } = 400;
        public float TargetY { get; set; } = 550;

        private readonly Image? _enemyImage;
        private float _animationTimer;
        private float _shootCooldown;
        private readonly float _phase;

        public Enemy(EnemyType type = EnemyType.Basic)
        {
            Type = type;
            _phase = (float)(Random.Shared.NextDouble() * Math.PI * 2);

            switch (type)
            {
                case EnemyType.Fast:
                    Width = 35; Height = 35; SpeedX = 3.0f; PointValue = 150; Health = 1; break;
                case EnemyType.Tank:
                    Width = 60; Height = 60; SpeedX = 0.7f; PointValue = 200; Health = 3; Damage = 2; break;
                case EnemyType.Shooter:
                    Width = 40; Height = 40; SpeedX = 1.8f; PointValue = 250; Health = 2; CanShoot = true; break;
                case EnemyType.Zigzag:
                    Width = 38; Height = 38; SpeedX = 2.2f; PointValue = 220; Health = 2; break;
                case EnemyType.Kamikaze:
                    Width = 34; Height = 34; SpeedX = 1.0f; PointValue = 300; Health = 1; Damage = 2; break;
                case EnemyType.Basic:
                default:
                    Width = 40; Height = 40; SpeedX = 1.5f; PointValue = 100; Health = 1; break;
            }

            MaxHealth = Health;
            _enemyImage = CreateEnemyImage();
        }

        private Bitmap CreateEnemyImage()
        {
            var bitmap = new Bitmap((int)Width, (int)Height);
            using var g = Graphics.FromImage(bitmap);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            Color enemyColor = Type switch
            {
                EnemyType.Fast => Color.Orange,
                EnemyType.Tank => Color.MediumPurple,
                EnemyType.Shooter => Color.DodgerBlue,
                EnemyType.Zigzag => Color.MediumSpringGreen,
                EnemyType.Kamikaze => Color.Crimson,
                _ => Color.Red
            };

            using (var body = new SolidBrush(enemyColor))
                g.FillEllipse(body, 5, 5, Width - 10, Height - 10);
            g.DrawEllipse(Pens.White, 5, 5, Width - 10, Height - 10);

            // Eyes
            g.FillEllipse(Brushes.White, 10, 15, 8, 8);
            g.FillEllipse(Brushes.White, Width - 18, 15, 8, 8);
            g.FillEllipse(Brushes.Black, 12, 17, 4, 4);
            g.FillEllipse(Brushes.Black, Width - 16, 17, 4, 4);

            switch (Type)
            {
                case EnemyType.Shooter:
                    g.FillRectangle(Brushes.Yellow, Width / 2 - 3, Height - 8, 6, 3);
                    break;
                case EnemyType.Tank:
                    g.FillRectangle(Brushes.Gray, 5, 5, Width - 10, 3);
                    g.FillRectangle(Brushes.Gray, 5, Height - 8, Width - 10, 3);
                    break;
                case EnemyType.Kamikaze:
                    // Angry brows
                    g.DrawLine(new Pen(Color.White, 2), 8, 12, 16, 16);
                    g.DrawLine(new Pen(Color.White, 2), Width - 8, 12, Width - 16, 16);
                    break;
                case EnemyType.Zigzag:
                    g.DrawLine(new Pen(Color.White, 2), 6, Height - 6, Width / 2, Height - 12);
                    g.DrawLine(new Pen(Color.White, 2), Width / 2, Height - 12, Width - 6, Height - 6);
                    break;
            }

            return bitmap;
        }

        public override void Update()
        {
            base.Update();
            _animationTimer += 0.1f;

            switch (Type)
            {
                case EnemyType.Fast:
                    Y += (float)Math.Sin(_animationTimer + _phase) * 1.0f;
                    break;
                case EnemyType.Tank:
                    Y += (float)Math.Sin(_animationTimer * 0.5f + _phase) * 0.3f;
                    break;
                case EnemyType.Shooter:
                    Y += (float)Math.Sin(_animationTimer + _phase) * 0.7f;
                    break;
                case EnemyType.Zigzag:
                    // Sharp horizontal weaving plus steady descent.
                    X += (float)Math.Sin(_animationTimer * 2.0f + _phase) * 3.2f;
                    Y += 1.1f;
                    break;
                case EnemyType.Kamikaze:
                    // Home toward the player's position.
                    float dx = TargetX - (X + Width / 2);
                    float dy = TargetY - (Y + Height / 2);
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist > 0.1f)
                    {
                        X += dx / dist * 2.4f;
                        Y += dy / dist * 2.4f + 0.6f;
                    }
                    break;
                default:
                    Y += (float)Math.Sin(_animationTimer + _phase) * 0.5f;
                    break;
            }

            if (CanShoot)
                _shootCooldown -= 0.016f;
        }

        public bool CanShootNow()
        {
            if (!CanShoot) return false;
            if (_shootCooldown > 0) return false;
            _shootCooldown = 2.0f;
            return true;
        }

        public override void Draw(Graphics g)
        {
            if (_enemyImage != null)
                g.DrawImage(_enemyImage, X, Y, Width, Height);

            // Small health pips for multi-hit enemies.
            if (MaxHealth > 1 && Health > 0)
            {
                float pct = Math.Max(0, Health / MaxHealth);
                g.FillRectangle(Brushes.DarkRed, X, Y - 6, Width, 3);
                using var hp = new SolidBrush(pct > 0.5f ? Color.LimeGreen : Color.Orange);
                g.FillRectangle(hp, X, Y - 6, Width * pct, 3);
            }
        }
    }
}
