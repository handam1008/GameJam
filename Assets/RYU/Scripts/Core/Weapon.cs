namespace TinyWorld
{
    /// <summary>때리는 방법. 채는 휘두르고, 총은 솜뭉치를 쏘고, 새총은 튕기는 돌을, 검은 세 번 이어 베기를, 마법봉은 터지는 물방울을 쓴다.</summary>
    public enum WeaponStyle { Net, Gun, Sling, Sword, Wand }

    public class Weapon
    {
        public float damage, reach, interval, halfAngle, catchReach;
        public bool shoots;
        public WeaponStyle style;
        public Element element;
        /// <summary>마법이 터지는 넓이</summary>
        public float splash;

        /// <summary>멀리서 쓰는 무기는 달려들지 않는다</summary>
        public bool Far => shoots || style == WeaponStyle.Wand;

        public static readonly Weapon[] All =
        {
            new Weapon { damage = 1f, reach = 3.4f, interval = 0.45f, halfAngle = 75f, catchReach = 5f },
            new Weapon { damage = 1.3f, reach = 4.5f, interval = 0.45f, halfAngle = 75f, catchReach = 6f },
            new Weapon { damage = 1.7f, reach = 5f, interval = 0.5f, halfAngle = 100f, catchReach = 6.5f },
            new Weapon { damage = 2.2f, reach = 12f, interval = 0.55f, catchReach = 12f, shoots = true, style = WeaponStyle.Gun },
        };

        /// <summary>마을에서 설계도를 얻어 만드는 무기. Craft.Slingshot부터 같은 차례다.</summary>
        public static readonly Weapon[] Drawn =
        {
            new Weapon { damage = 1.6f, reach = 18f, interval = 0.42f, catchReach = 5f, shoots = true, style = WeaponStyle.Sling },
            new Weapon { damage = 2.3f, reach = 5.2f, interval = 0.42f, halfAngle = 95f, catchReach = 5f, style = WeaponStyle.Sword, element = Element.Fire },
            new Weapon { damage = 2.2f, reach = 15f, interval = 0.85f, catchReach = 5f, style = WeaponStyle.Wand, element = Element.Water, splash = 3.4f },
        };
    }
}
