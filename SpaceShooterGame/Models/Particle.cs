using System.Drawing;

namespace SpaceShooterGame.Models
{
    public class Particle : GameObject
    {
        private readonly Color _color;
        private readonly float _lifeTime;
        private float _age;

        public Particle(float x, float y, Color color)
        {
            X = x;
            Y = y;
            Width = 4;
            Height = 4;
            _color = color;
            _lifeTime = 0.5f + (float)Random.Shared.NextDouble() * 0.5f;
            
            // Random direction
            var angle = Random.Shared.NextDouble() * Math.PI * 2;
            var speed = 2 + Random.Shared.NextDouble() * 3;
            SpeedX = (float)(Math.Cos(angle) * speed);
            SpeedY = (float)(Math.Sin(angle) * speed);
        }

        public override void Update()
        {
            base.Update();
            _age += 0.016f; // ~60fps
            SpeedY += 0.1f; // Gravity
            
            if (_age >= _lifeTime)
                IsActive = false;
        }

        public override void Draw(Graphics g)
        {
            var alpha = (int)(255 * (1 - _age / _lifeTime));
            using var brush = new SolidBrush(Color.FromArgb(alpha, _color));
            g.FillEllipse(brush, X, Y, Width, Height);
        }
    }
}