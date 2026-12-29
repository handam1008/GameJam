namespace TinyWorld
{
    public class Weapon
    {
        public float damage, reach, interval, halfAngle, catchReach;
        public bool shoots;

        public static readonly Weapon[] All =
        {
            new Weapon { damage = 1f, reach = 3.4f, interval = 0.45f, halfAngle = 75f, catchReach = 5f },
            new Weapon { damage = 1.3f, reach = 4.5f, interval = 0.45f, halfAngle = 75f, catchReach = 6f },
            new Weapon { damage = 1.7f, reach = 5f, interval = 0.5f, halfAngle = 100f, catchReach = 6.5f },
            new Weapon { damage = 2.2f, reach = 12f, interval = 0.55f, catchReach = 12f, shoots = true },
        };
    }
}
