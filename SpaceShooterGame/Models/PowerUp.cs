using SpaceShooterGame.Enums;
using System.Drawing;

namespace SpaceShooterGame.Models
{
    public class PowerUp : GameObject
    {
        public PowerUpType Type { get; set; }
        private float _bobTimer;
        private readonly Image _icon;

        public PowerUp(PowerUpType type)
        {
            Type = type;
            Width = 30;
            Height = 30;
            SpeedY = 1;
            _icon = CreateIcon();
        }

        public static Color ColorFor(PowerUpType type) => type switch
        {
            PowerUpType.Health => Color.Red,
            PowerUpType.TripleShot => Color.DodgerBlue,
            PowerUpType.Shield => Color.Cyan,
            PowerUpType.Speed => Color.Yellow,
            PowerUpType.Bomb => Color.Orange,
            PowerUpType.LaserBeam => Color.MediumPurple,
            PowerUpType.SpreadShot => Color.LimeGreen,
            PowerUpType.RapidFire => Color.HotPink,
            _ => Color.White
        };

        public static string LabelFor(PowerUpType type) => type switch
        {
            PowerUpType.Health => "+1 LIFE",
            PowerUpType.TripleShot => "TRIPLE SHOT",
            PowerUpType.Shield => "SHIELD",
            PowerUpType.Speed => "SPEED",
            PowerUpType.Bomb => "BOMB",
            PowerUpType.LaserBeam => "LASER",
            PowerUpType.SpreadShot => "SPREAD",
            PowerUpType.RapidFire => "RAPID FIRE",
            _ => ""
        };

        private Image CreateIcon()
        {
            var bitmap = new Bitmap((int)Width, (int)Height);
            using var g = Graphics.FromImage(bitmap);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            using (var brush = new SolidBrush(ColorFor(Type)))
                g.FillEllipse(brush, 2, 2, Width - 4, Height - 4);
            g.DrawEllipse(Pens.White, 2, 2, Width - 4, Height - 4);

            DrawSymbol(g);
            return bitmap;
        }

        private void DrawSymbol(Graphics g)
        {
            var w = Brushes.White;
            switch (Type)
            {
                case PowerUpType.Health:
                    g.FillRectangle(w, Width / 2 - 3, Height / 2 - 6, 6, 12);
                    g.FillRectangle(w, Width / 2 - 6, Height / 2 - 3, 12, 6);
                    break;
                case PowerUpType.TripleShot:
                    g.FillRectangle(w, Width / 2 - 8, Height / 2 - 1, 4, 10);
                    g.FillRectangle(w, Width / 2 - 2, Height / 2 - 1, 4, 10);
                    g.FillRectangle(w, Width / 2 + 4, Height / 2 - 1, 4, 10);
                    break;
                case PowerUpType.Shield:
                    g.DrawEllipse(new Pen(Color.White, 2), Width / 2 - 6, Height / 2 - 6, 12, 12);
                    break;
                case PowerUpType.Speed:
                    g.FillPolygon(w, new PointF[]
                    {
                        new(Width / 2 - 2, Height / 2 - 8),
                        new(Width / 2 + 6, Height / 2),
                        new(Width / 2 - 2, Height / 2 + 8)
                    });
                    break;
                case PowerUpType.Bomb:
                    g.FillEllipse(w, Width / 2 - 5, Height / 2 - 5, 10, 10);
                    g.FillRectangle(w, Width / 2 - 1, Height / 2 - 9, 2, 4);
                    break;
                case PowerUpType.LaserBeam:
                    g.FillRectangle(w, Width / 2 - 2, Height / 2 - 8, 4, 16);
                    break;
                case PowerUpType.SpreadShot:
                    g.FillPolygon(w, new PointF[] { new(Width / 2, Height / 2 - 7), new(Width / 2 - 6, Height / 2 + 6), new(Width / 2, Height / 2 + 3) });
                    g.FillPolygon(w, new PointF[] { new(Width / 2, Height / 2 - 7), new(Width / 2 + 6, Height / 2 + 6), new(Width / 2, Height / 2 + 3) });
                    break;
                case PowerUpType.RapidFire:
                    for (int i = 0; i < 3; i++)
                        g.FillRectangle(w, Width / 2 - 6 + i * 5, Height / 2 - 6, 3, 12);
                    break;
            }
        }

        public override void Update()
        {
            base.Update();
            _bobTimer += 0.1f;
            X += (float)Math.Sin(_bobTimer) * 0.5f;
        }

        public override void Draw(Graphics g)
        {
            var pulse = (Math.Sin(_bobTimer * 3) + 1) * 0.3f + 0.4f;
            using (var glow = new SolidBrush(Color.FromArgb((int)(90 * pulse), ColorFor(Type))))
                g.FillEllipse(glow, X - 6, Y - 6, Width + 12, Height + 12);
            g.DrawImage(_icon, X, Y, Width, Height);
        }

        public void ApplyEffect(Player player, MainForm gameForm)
        {
            switch (Type)
            {
                case PowerUpType.Health:
                    player.Lives = Math.Min(player.Lives + 1, player.MaxLives);
                    break;
                case PowerUpType.TripleShot:
                    player.EquipWeapon(WeaponType.Triple, 0.32f, 12f);
                    break;
                case PowerUpType.Shield:
                    player.GrantShield(10f);
                    break;
                case PowerUpType.Speed:
                    player.GrantSpeed(8f);
                    break;
                case PowerUpType.Bomb:
                    gameForm?.ActivateBomb();
                    break;
                case PowerUpType.LaserBeam:
                    player.EquipWeapon(WeaponType.Laser, 0.5f, 12f);
                    break;
                case PowerUpType.SpreadShot:
                    player.EquipWeapon(WeaponType.Spread, 0.4f, 12f);
                    break;
                case PowerUpType.RapidFire:
                    player.GrantRapidFire(8f);
                    break;
            }
        }
    }
}
