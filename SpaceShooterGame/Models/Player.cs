using SpaceShooterGame.Enums;
using System.Drawing;

namespace SpaceShooterGame.Models
{
    public class Player : GameObject
    {
        // Play-area bounds (game is a fixed 800x600 field).
        public const float FieldWidth = 800f;
        public const float FieldHeight = 600f;
        private const float Step = 0.016f; // fixed ~60fps timestep

        public int Lives { get; set; } = 3;
        public int MaxLives { get; set; } = 5;
        public int Score { get; set; }

        public bool IsMovingLeft { get; set; }
        public bool IsMovingRight { get; set; }
        public bool IsMovingUp { get; set; }
        public bool IsMovingDown { get; set; }

        public bool HasShield { get; set; }
        public float ShieldTimer { get; set; }
        public float SpeedBoost { get; set; } = 1.0f;
        public float SpeedBoostTimer { get; set; }
        public float RapidFireTimer { get; set; }

        public Weapon CurrentWeapon { get; set; }
        public float WeaponTimer { get; set; } // 0 => permanent basic weapon
        public float InvulnerabilityTimer { get; set; }

        // Dash ability
        public float DashCooldown { get; set; }
        public float DashTimer { get; set; }
        public bool IsDashing => DashTimer > 0;
        private float _lastDirX = 0f;
        private float _lastDirY = -1f;

        private readonly Image _shipImage;
        private readonly Image _shipWithShieldImage;
        private float _engineFlicker;

        public Player()
        {
            Width = 50;
            Height = 40;
            CurrentWeapon = new Weapon { Type = WeaponType.Basic };
            _shipImage = CreateShipImage();
            _shipWithShieldImage = CreateShipWithShieldImage();
        }

        public List<Bullet> Shoot(float currentTime)
        {
            return CurrentWeapon.Fire(this, currentTime);
        }

        public bool TryDash()
        {
            if (DashCooldown > 0) return false;
            // Need a movement direction to dash into.
            if (_lastDirX == 0 && _lastDirY == 0) return false;
            DashTimer = 0.16f;
            DashCooldown = 1.4f;
            InvulnerabilityTimer = Math.Max(InvulnerabilityTimer, 0.4f);
            return true;
        }

        public override void Update()
        {
            _engineFlicker += 0.4f;

            float dirX = (IsMovingRight ? 1 : 0) - (IsMovingLeft ? 1 : 0);
            float dirY = (IsMovingDown ? 1 : 0) - (IsMovingUp ? 1 : 0);
            if (dirX != 0 || dirY != 0)
            {
                _lastDirX = dirX;
                _lastDirY = dirY;
            }

            float speed = 6.5f * SpeedBoost * (IsDashing ? 3.2f : 1f);

            // Normalise diagonal movement so it isn't faster than cardinal.
            if (dirX != 0 && dirY != 0)
            {
                const float inv = 0.70710678f;
                dirX *= inv;
                dirY *= inv;
            }
            X += dirX * speed;
            Y += dirY * speed;

            // Keep player inside the field.
            X = Math.Max(0, Math.Min(FieldWidth - Width, X));
            Y = Math.Max(FieldHeight * 0.45f, Math.Min(FieldHeight - Height - 6, Y));

            // Timers
            if (InvulnerabilityTimer > 0) InvulnerabilityTimer -= Step;
            if (DashTimer > 0) DashTimer -= Step;
            if (DashCooldown > 0) DashCooldown -= Step;

            if (SpeedBoostTimer > 0)
            {
                SpeedBoostTimer -= Step;
                if (SpeedBoostTimer <= 0) SpeedBoost = 1.0f;
            }

            if (RapidFireTimer > 0) RapidFireTimer -= Step;

            if (ShieldTimer > 0)
            {
                ShieldTimer -= Step;
                if (ShieldTimer <= 0) HasShield = false;
            }

            if (WeaponTimer > 0)
            {
                WeaponTimer -= Step;
                if (WeaponTimer <= 0)
                    CurrentWeapon = new Weapon { Type = WeaponType.Basic };
            }
        }

        public override void Draw(Graphics g)
        {
            // Engine trail
            using (var flame = new SolidBrush(Color.FromArgb(180, 255, (int)(120 + Math.Sin(_engineFlicker) * 60), 0)))
            {
                float flen = 10 + (float)Math.Sin(_engineFlicker) * 4 + (IsDashing ? 14 : 0);
                g.FillPolygon(flame, new[]
                {
                    new PointF(X + Width / 2 - 6, Y + Height - 4),
                    new PointF(X + Width / 2 + 6, Y + Height - 4),
                    new PointF(X + Width / 2, Y + Height + flen)
                });
            }

            var image = HasShield ? _shipWithShieldImage : _shipImage;
            g.DrawImage(image, X, Y, Width, Height);

            if (HasShield)
            {
                int alpha = ShieldTimer < 2f ? (int)(120 + Math.Sin(_engineFlicker * 2) * 100) : 180;
                alpha = Math.Max(40, Math.Min(255, alpha));
                using var shieldPen = new Pen(Color.FromArgb(alpha, Color.Cyan), 3)
                { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
                g.DrawEllipse(shieldPen, X - 6, Y - 6, Width + 12, Height + 12);
            }

            if (InvulnerabilityTimer > 0 && !HasShield && (int)(InvulnerabilityTimer * 10) % 2 == 0)
            {
                using var flash = new SolidBrush(Color.FromArgb(90, Color.White));
                g.FillRectangle(flash, X, Y, Width, Height);
            }
        }

        public void TakeDamage()
        {
            if (InvulnerabilityTimer > 0 || IsDashing) return;

            if (HasShield)
            {
                HasShield = false;
                ShieldTimer = 0;
                InvulnerabilityTimer = 1.0f;
                return;
            }

            Lives--;
            InvulnerabilityTimer = 2.0f;
        }

        // --- Power-up grants ---
        public void EquipWeapon(WeaponType type, float fireRate, float duration)
        {
            CurrentWeapon = new Weapon { Type = type, FireRate = fireRate };
            WeaponTimer = duration;
        }

        public void GrantShield(float duration)
        {
            HasShield = true;
            ShieldTimer = Math.Max(ShieldTimer, duration);
        }

        public void GrantSpeed(float duration)
        {
            SpeedBoost = 1.9f;
            SpeedBoostTimer = Math.Max(SpeedBoostTimer, duration);
        }

        public void GrantRapidFire(float duration)
        {
            RapidFireTimer = Math.Max(RapidFireTimer, duration);
        }

        private Bitmap CreateShipImage() => CreateShipImageBase(Color.LimeGreen);
        private Bitmap CreateShipWithShieldImage() => CreateShipImageBase(Color.Cyan);

        private Bitmap CreateShipImageBase(Color color)
        {
            var bitmap = new Bitmap((int)Width, (int)Height);
            using var g = Graphics.FromImage(bitmap);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            var points = new PointF[]
            {
                new(Width / 2, 0),
                new(Width, Height),
                new(Width / 2, Height - 10),
                new(0, Height)
            };

            using var body = new SolidBrush(color);
            g.FillPolygon(body, points);
            g.DrawPolygon(Pens.White, points);

            // Cockpit
            using var cockpit = new SolidBrush(Color.FromArgb(200, Color.White));
            g.FillEllipse(cockpit, Width / 2 - 5, 8, 10, 14);

            // Wing accents
            using var accent = new SolidBrush(Color.FromArgb(160, Color.White));
            g.FillPolygon(accent, new[] { new PointF(0, Height), new PointF(8, Height - 6), new PointF(8, Height) });
            g.FillPolygon(accent, new[] { new PointF(Width, Height), new PointF(Width - 8, Height - 6), new PointF(Width - 8, Height) });

            g.FillRectangle(Brushes.Yellow, Width / 2 - 5, Height - 5, 10, 5);

            return bitmap;
        }
    }
}
