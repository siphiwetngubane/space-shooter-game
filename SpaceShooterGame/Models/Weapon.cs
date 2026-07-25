using SpaceShooterGame.Enums;

namespace SpaceShooterGame.Models
{
    public class Weapon
    {
        public WeaponType Type { get; set; }
        public float FireRate { get; set; } = 0.28f;
        public int Damage { get; set; } = 1;
        public float LastFired { get; set; }

        public List<Bullet> Fire(Player player, float currentTime)
        {
            // Rapid-fire power-up shortens the interval between shots.
            float effectiveRate = player.RapidFireTimer > 0 ? FireRate * 0.45f : FireRate;
            if (currentTime - LastFired < effectiveRate) return new List<Bullet>();

            LastFired = currentTime;

            return Type switch
            {
                WeaponType.Triple => CreateTripleShot(player),
                WeaponType.Laser => CreateLaser(player),
                WeaponType.Spread => CreateSpreadShot(player),
                _ => CreateBasicShot(player)
            };
        }

        private List<Bullet> CreateBasicShot(Player player)
        {
            return new List<Bullet>
            {
                new()
                {
                    X = player.X + player.Width / 2 - 2.5f,
                    Y = player.Y - 10,
                    Width = 5,
                    Height = 15,
                    SpeedY = -11,
                    Damage = Damage
                }
            };
        }

        private List<Bullet> CreateTripleShot(Player player)
        {
            return new List<Bullet>
            {
                new() { X = player.X + player.Width / 2 - 2.5f, Y = player.Y - 10, Width = 5, Height = 15, SpeedY = -11, Damage = Damage },
                new() { X = player.X + player.Width / 4 - 2.5f, Y = player.Y - 6, Width = 5, Height = 15, SpeedY = -11, Damage = Damage },
                new() { X = player.X + player.Width * 3 / 4 - 2.5f, Y = player.Y - 6, Width = 5, Height = 15, SpeedY = -11, Damage = Damage }
            };
        }

        private List<Bullet> CreateSpreadShot(Player player)
        {
            var list = new List<Bullet>();
            float cx = player.X + player.Width / 2 - 2.5f;
            for (int i = -2; i <= 2; i++)
            {
                list.Add(new Bullet
                {
                    X = cx,
                    Y = player.Y - 10,
                    Width = 5,
                    Height = 12,
                    SpeedY = -10,
                    SpeedX = i * 1.6f,
                    Damage = Damage
                });
            }
            return list;
        }

        private List<Bullet> CreateLaser(Player player)
        {
            return new List<Bullet>
            {
                new()
                {
                    X = player.X + player.Width / 2 - 2.5f,
                    Y = player.Y - 24,
                    Width = 6,
                    Height = 28,
                    SpeedY = -16,
                    Damage = Damage * 2,
                    IsLaser = true
                }
            };
        }
    }
}
