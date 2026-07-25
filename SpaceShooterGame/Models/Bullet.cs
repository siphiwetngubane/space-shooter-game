using System.Drawing;

namespace SpaceShooterGame.Models
{
    public class Bullet : GameObject
    {
        public float LifeTime { get; set; } = 3.0f;
        public bool IsLaser { get; set; }
        private float _age;

        public Bullet()
        {
            Width = 5;
            Height = 15;
        }

        public override void Update()
        {
            base.Update();
            _age += 0.016f;

            if (_age >= LifeTime)
                IsActive = false;
        }

        public override void Draw(Graphics g)
        {
            if (IsEnemyBullet)
            {
                using var glow = new SolidBrush(Color.FromArgb(90, Color.OrangeRed));
                g.FillEllipse(glow, X - 3, Y - 3, Width + 6, Height + 6);
                using var core = new SolidBrush(Color.FromArgb(255, 255, 90, 60));
                g.FillRectangle(core, X, Y, Width, Height);
                return;
            }

            if (IsLaser)
            {
                using var glow = new SolidBrush(Color.FromArgb(120, Color.Magenta));
                g.FillRectangle(glow, X - 3, Y - 3, Width + 6, Height + 6);
                using var core = new SolidBrush(Color.FromArgb(255, 230, 150, 255));
                g.FillRectangle(core, X, Y, Width, Height);
                return;
            }

            using var glow2 = new SolidBrush(Color.FromArgb(110, Color.Yellow));
            g.FillRectangle(glow2, X - 2, Y - 2, Width + 4, Height + 4);
            g.FillRectangle(Brushes.Gold, X, Y, Width, Height);
            using var tip = new SolidBrush(Color.White);
            g.FillRectangle(tip, X + 1, Y, Width - 2, 4);
        }
    }
}
