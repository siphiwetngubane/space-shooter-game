using System.Drawing;

namespace SpaceShooterGame.Models
{
    public abstract class GameObject
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Width { get; set; }
        public float Height { get; set; }
        public float SpeedX { get; set; }
        public float SpeedY { get; set; }
        public bool IsActive { get; set; } = true;
        public float Health { get; set; } = 1;
        public int Damage { get; set; } = 1;
        public bool IsEnemyBullet { get; set; }
        public bool CanShoot { get; set; }

        public RectangleF Bounds => new(X, Y, Width, Height);

        public virtual bool CollidesWith(GameObject other)
        {
            return Bounds.IntersectsWith(other.Bounds);
        }

        public virtual void Update()
        {
            X += SpeedX;
            Y += SpeedY;
        }

        public abstract void Draw(Graphics g);
    }
}