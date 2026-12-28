using System.Collections.Generic;
using UnityEngine;

namespace TinyPalworld
{
    // 밸런스 수치는 전부 이 파일에서 조절합니다.
    public enum Mat { Soil, Sand, Stone, Water, Honey, Fiber, Wood, Pearl, Glow }
    public enum Biome { Meadow, Forest, Rocky, Pond }

    public class Species
    {
        public string id, name, habitat; // habitat: 좋아하는 비바리움 환경 설명
        public Biome biome;
        public Mat[] gathers;
        public float hp, atk, speed, size, range = 1.6f, hover, catchRate;
        public int population;
        public bool swims, timid, aggressive, boss;
    }

    public class WeaponDef
    {
        public string id, name;
        public float damage, range, cooldown;
        public bool ranged;
        public (Mat mat, int n)[] cost;
    }

    /// <summary>월드에서 통째로 채집해 비바리움에 놓는 자연물.</summary>
    public class PropDef
    {
        public string id, name;
        public Biome biome;
        public int population;          // 월드에 자라는 수 (0이면 재료로만 놓음)
        public bool floats, grows, underwater, tree, flower, rock;
        public (Vector3 center, Vector3 radius)[] solid; // 물길을 막는 부분(타원체들, 크기 1 기준)
        public Mat? fromMat;            // 재료 1개를 그대로 놓는 경우
        public (Mat mat, int n)? bonus; // 채집할 때 함께 얻는 재료
    }

    /// <summary>생물 한 마리의 데이터.</summary>
    public class Pal
    {
        public Species species;
        public int level = 1, xp;
        public float hp;
        public bool down; // 쓰러진 뒤 충분히 회복하기 전까지 소환 불가

        public Pal(Species s, int lv) { species = s; level = lv; hp = MaxHp; }
        public float MaxHp => Mathf.Round(species.hp * (1 + 0.15f * (level - 1)));
        public float Atk => species.atk * (1 + 0.12f * (level - 1));
        public int XpToNext => 15 + level * 10;

        public bool AddXp(int amount)
        {
            xp += amount;
            bool up = false;
            while (xp >= XpToNext) { xp -= XpToNext; level++; up = true; }
            return up;
        }
    }

    public static class Db
    {
        public const int MatCount = 9;
        public static readonly string[] MatNames = { "흙", "모래", "돌", "물", "꿀", "풀씨", "나무", "물방울구슬", "빛가루" };
        public static readonly string[] MatHex = { "#9A6A45", "#E6CF93", "#9AA3AE", "#4DB8F0", "#F2A422", "#8BC34A", "#B9824F", "#B7E6FF", "#FFE24D" };
        public static readonly string[] MatHelp =
        {
            "쌓아서 땅을 만듭니다. 젖으면 풀이 자랍니다.", "잘 무너지는 완만한 땅. 물가나 사막에.", "가파르게 쌓입니다. 둑과 절벽에.",
            "낮은 곳으로 흐르고 고입니다. 주변 흙을 적십니다.", "천천히 흐르는 끈적한 액체. 물 밑에 깔립니다.", "흙에 뿌리면 풀밭이 됩니다. 젖은 흙에서 번집니다.",
            "나뭇가지로 놓습니다. 물에 뜹니다.", "반짝이는 구슬로 놓습니다.", "빛나는 구슬로 놓습니다.",
        };

        public static readonly string[] BiomeNames = { "초원", "이끼 숲", "바위 지대", "연못" };

        static Mat[] G(params Mat[] m) => m;
        static (Mat, int)[] Cost(params (Mat, int)[] c) => c;

        public static readonly Species[] AllSpecies =
        {
            new Species { id="ladybug", name="무당벌레", habitat="풀밭", biome=Biome.Meadow, gathers=G(Mat.Fiber, Mat.Soil), hp=30, atk=6, speed=3.2f, size=0.9f, catchRate=0.95f, population=9 },
            new Species { id="butterfly", name="나비", habitat="꽃", biome=Biome.Meadow, gathers=G(Mat.Honey, Mat.Fiber), hp=22, atk=5, speed=4.6f, size=0.9f, hover=1.1f, catchRate=0.85f, population=7, timid=true },
            new Species { id="snail", name="달팽이", habitat="젖은 땅", biome=Biome.Forest, gathers=G(Mat.Soil, Mat.Stone), hp=60, atk=7, speed=1.5f, size=1.0f, catchRate=0.85f, population=6 },
            new Species { id="stag", name="사슴벌레", habitat="나무", biome=Biome.Forest, gathers=G(Mat.Wood), hp=48, atk=11, speed=3.8f, size=1.1f, catchRate=0.65f, population=6, aggressive=true },
            new Species { id="firefly", name="반딧불이", habitat="물가와 나무", biome=Biome.Forest, gathers=G(Mat.Glow), hp=28, atk=8, speed=4.6f, size=0.8f, hover=1.3f, catchRate=0.65f, population=5, timid=true },
            new Species { id="goldfish", name="금붕어", habitat="물", biome=Biome.Pond, gathers=G(Mat.Water, Mat.Pearl), hp=32, atk=7, speed=3.8f, size=0.9f, catchRate=0.85f, population=7, swims=true, timid=true },
            new Species { id="puffer", name="복어", habitat="넓은 물", biome=Biome.Pond, gathers=G(Mat.Pearl, Mat.Water), hp=55, atk=12, speed=2.8f, size=1.1f, catchRate=0.6f, population=4, swims=true, aggressive=true },
            new Species { id="scorpion", name="전갈", habitat="모래밭", biome=Biome.Rocky, gathers=G(Mat.Sand, Mat.Stone), hp=58, atk=15, speed=4.0f, size=1.2f, range=2.0f, catchRate=0.5f, population=6, aggressive=true },
            new Species { id="king", name="장수풍뎅이 왕", habitat="나무와 바위", biome=Biome.Rocky, gathers=G(Mat.Glow, Mat.Honey), hp=220, atk=20, speed=3.4f, size=2.6f, range=3.4f, catchRate=0.35f, population=1, aggressive=true, boss=true },
        };

        public static readonly WeaponDef[] Weapons =
        {
            new WeaponDef { id="twig", name="나뭇가지", damage=7, range=2.8f, cooldown=0.45f },
            new WeaponDef { id="spear", name="가시창", damage=13, range=4.0f, cooldown=0.5f, cost=Cost((Mat.Fiber,3), (Mat.Wood,4)) },
            new WeaponDef { id="hammer", name="돌망치", damage=26, range=3.0f, cooldown=0.95f, cost=Cost((Mat.Wood,4), (Mat.Stone,8)) },
            new WeaponDef { id="bubblegun", name="물방울총", damage=11, range=26f, cooldown=0.32f, ranged=true, cost=Cost((Mat.Wood,4), (Mat.Pearl,5), (Mat.Water,10)) },
            new WeaponDef { id="glowsword", name="반딧불검", damage=30, range=3.4f, cooldown=0.42f, cost=Cost((Mat.Stone,8), (Mat.Honey,4), (Mat.Glow,8)) },
        };

        public static readonly (Mat, int)[] NetCost = Cost((Mat.Fiber, 2));
        public const int NetsPerCraft = 3;

        public static readonly PropDef[] Props =
        {
            new PropDef { id="oak", name="참나무", biome=Biome.Forest, population=8, grows=true, tree=true, bonus=(Mat.Wood,2) },
            new PropDef { id="pine", name="소나무", biome=Biome.Forest, population=7, grows=true, tree=true, bonus=(Mat.Wood,2) },
            new PropDef { id="willow", name="버드나무", biome=Biome.Pond, population=4, grows=true, tree=true, bonus=(Mat.Wood,2) },
            new PropDef { id="cactus", name="선인장", biome=Biome.Rocky, population=6, grows=true, bonus=(Mat.Water,2) },
            new PropDef { id="bush", name="덤불", biome=Biome.Meadow, population=7, grows=true, bonus=(Mat.Fiber,2) },
            new PropDef { id="fern", name="고사리", biome=Biome.Forest, population=7, grows=true, bonus=(Mat.Fiber,1) },
            new PropDef { id="daisy", name="데이지", biome=Biome.Meadow, population=8, grows=true, flower=true, bonus=(Mat.Honey,1) },
            new PropDef { id="tulip", name="튤립", biome=Biome.Meadow, population=8, grows=true, flower=true, bonus=(Mat.Honey,1) },
            new PropDef { id="mushroom", name="버섯", biome=Biome.Forest, population=8, grows=true },
            new PropDef { id="log", name="통나무", biome=Biome.Forest, population=5, floats=true, bonus=(Mat.Wood,1) },
            new PropDef { id="boulder", name="바위", biome=Biome.Rocky, population=8, rock=true, solid=new[] { (new Vector3(0, 0.3f, 0), new Vector3(0.5f, 0.37f, 0.43f)), (new Vector3(0.38f, 0.16f, 0.22f), new Vector3(0.25f, 0.2f, 0.25f)) }, bonus=(Mat.Stone,3) },
            new PropDef { id="arch", name="바위 아치", biome=Biome.Rocky, population=3, rock=true, solid=new[] { (new Vector3(0.65f, 0.55f, 0), new Vector3(0.25f, 0.3f, 0.23f)), (new Vector3(-0.65f, 0.55f, 0), new Vector3(0.25f, 0.3f, 0.23f)) }, bonus=(Mat.Stone,3) },
            new PropDef { id="crystal", name="수정", biome=Biome.Rocky, population=4, rock=true, solid=new[] { (new Vector3(0, 0.3f, 0), new Vector3(0.24f, 0.35f, 0.24f)) }, bonus=(Mat.Glow,2) },
            new PropDef { id="lily", name="연잎", biome=Biome.Pond, population=6, floats=true, underwater=true },
            new PropDef { id="reed", name="부들", biome=Biome.Pond, population=6, grows=true, bonus=(Mat.Fiber,1) },
            new PropDef { id="weed", name="물풀", biome=Biome.Pond, population=6, underwater=true, grows=true },
            new PropDef { id="coral", name="산호", biome=Biome.Pond, population=5, underwater=true, bonus=(Mat.Pearl,1) },
            new PropDef { id="shell", name="조개", biome=Biome.Pond, population=6, bonus=(Mat.Pearl,1) },
            new PropDef { id="spring", name="샘돌", biome=Biome.Pond, population=2, rock=true, bonus=(Mat.Stone,2) },
            new PropDef { id="branch", name="나뭇가지", fromMat=Mat.Wood, floats=true },
            new PropDef { id="pearl", name="물방울구슬", fromMat=Mat.Pearl },
            new PropDef { id="orb", name="빛구슬", fromMat=Mat.Glow },
        };
        public static int PropIndex(string id) => System.Array.FindIndex(Props, p => p.id == id);

        // 보유 생물 수가 이 값에 도달할 때마다 비바리움 레벨 상승
        public static readonly int[] VivariumLevels = { 0, 3, 6, 10, 15, 21 };
        public const float UnitVolume = 0.4f;        // 재료 1개의 부피(비바리움 안 m³)
        public const float GatherSeconds = 12f;      // 한 마리가 재료를 모으는 시간
        public const float HealPerSecond = 0.035f;   // 비바리움 회복(최대 체력 비율)
        public const float ReviveRatio = 0.3f;       // 쓰러진 생물이 다시 나올 수 있는 체력
        public const int QuickSlots = 3;

        /// <summary>받침에 맞는 조사를 붙입니다. Ko("나비", "이", "가") → 나비가</summary>
        public static string Ko(string word, string closed, string open)
        {
            char c = word[word.Length - 1];
            return word + (c >= 0xAC00 && c <= 0xD7A3 && (c - 0xAC00) % 28 > 0 ? closed : open);
        }

        public static string CostText((Mat mat, int n)[] cost)
        {
            var parts = new List<string>();
            foreach (var (m, n) in cost) parts.Add($"{MatNames[(int)m]} {n}");
            return string.Join(" · ", parts);
        }
    }
}
