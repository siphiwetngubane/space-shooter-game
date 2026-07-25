using System.Drawing;

namespace SpaceShooterGame.Models
{
    /// <summary>
    /// Short-lived text that drifts upward and fades — used for score gains,
    /// combo call-outs and power-up pickups.
    /// </summary>
    public class FloatingText
    {
        public float X { get; set; }
        public float Y { get; set; }
        public string Text { get; set; }
        public Color Color { get; set; }
        public bool IsActive { get; private set; } = true;

        private readonly float _lifeTime;
        private float _age;
        private readonly float _size;

        public FloatingText(float x, float y, string text, Color color, float size = 12f, float lifeTime = 1.0f)
        {
            X = x;
            Y = y;
            Text = text;
            Color = color;
            _size = size;
            _lifeTime = lifeTime;
        }

        public void Update()
        {
            _age += 0.016f;
            Y -= 0.9f;
            if (_age >= _lifeTime) IsActive = false;
        }

        public void Draw(Graphics g, Font baseFont)
        {
            int alpha = (int)(255 * (1 - _age / _lifeTime));
            alpha = Math.Max(0, Math.Min(255, alpha));
            using var font = new Font(baseFont.FontFamily, _size, FontStyle.Bold);
            using var shadow = new SolidBrush(Color.FromArgb(alpha, Color.Black));
            using var brush = new SolidBrush(Color.FromArgb(alpha, Color));
            g.DrawString(Text, font, shadow, X + 1, Y + 1);
            g.DrawString(Text, font, brush, X, Y);
        }
    }
}
