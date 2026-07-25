using SpaceShooterGame.Models;
using System.Drawing;

namespace SpaceShooterGame.Services
{
    public class ParticleSystem
    {
        private readonly List<Particle> _particles = new();

        public void CreateExplosion(float x, float y, Color color, int count = 20)
        {
            for (int i = 0; i < count; i++)
            {
                _particles.Add(new Particle(x, y, color));
            }
        }

        public void CreateTrail(float x, float y, Color color)
        {
            if (Random.Shared.NextDouble() < 0.7f) // 70% chance per frame
            {
                _particles.Add(new Particle(x, y, color)
                {
                    SpeedX = (float)(Random.Shared.NextDouble() - 0.5) * 2,
                    SpeedY = (float)Random.Shared.NextDouble() * 2
                });
            }
        }

        public void Update()
        {
            foreach (var particle in _particles.ToList())
            {
                particle.Update();
            }
            _particles.RemoveAll(p => !p.IsActive);
        }

        public void Draw(Graphics g)
        {
            foreach (var particle in _particles)
            {
                particle.Draw(g);
            }
        }

        public void Clear() => _particles.Clear();
    }
}