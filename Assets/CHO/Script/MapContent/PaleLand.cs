using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>잿빛으로 바랜 반도. 달팽이를 놓아줄 때마다 가운데에서 색이 번져 나가고 꽃이 핀다. 셰이더의 TinyPale에 값을 넣는다.</summary>
    public class PaleLand : MonoBehaviour
    {
        public const int Whole = 12;
        public const string Key = "놓아준 달팽이";
        const float First = 25f, Last = 285f, Cell = 3f, FarAway = 420f, SpotSeconds = 1.3f, SpotRadius = 5f;

        static readonly int MapId = Shader.PropertyToID("_TWPaleMap"), RectId = Shader.PropertyToID("_TWPaleRect"),
            HeartId = Shader.PropertyToID("_TWPaleHeart"), SpotsId = Shader.PropertyToID("_TWPaleSpots");

        static PaleLand land;

        [Tooltip("색이 번지는 가운데")] public Transform heart;
        [Tooltip("색이 닿으면 피는 꽃")] public ColorBlossom[] blossoms = new ColorBlossom[0];
        [Range(0f, 1f)] public float strength = 0.92f;

        readonly Vector4[] spots = new Vector4[4];
        readonly float[] spotLeft = new float[4];
        readonly Dictionary<Creature, float> health = new Dictionary<Creature, float>();
        readonly Dictionary<Creature, float> shownUntil = new Dictionary<Creature, float>();
        Texture2D map;
        float[] shares;
        int columns, rows;
        Vector2 corner;
        float radius;

        static GameManager Game => GameManager.Instance;
        static float Goal => First + (Last - First) * Mathf.Pow(Mathf.Clamp01(Game.Places[Key] / (float)Whole), 0.8f);

        void Start()
        {
            land = this;
            Draw();
            radius = Goal;
        }

        // 반도가 어디까지인지 부드러운 그림으로 만들어 셰이더에 준다
        void Draw()
        {
            Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity, end = WorldLayout.Origin + WorldLayout.Size;
            for (float x = WorldLayout.Origin.x; x < end.x; x += 8f)
                for (float z = WorldLayout.Origin.y; z < end.y; z += 8f)
                    if (WorldLayout.RegionAt(x, z).key == "pen")
                    {
                        low = Vector2.Min(low, new Vector2(x, z));
                        high = Vector2.Max(high, new Vector2(x, z));
                    }
            corner = low - Vector2.one * 30f;
            columns = Mathf.CeilToInt((high.x - low.x + 60f) / Cell);
            rows = Mathf.CeilToInt((high.y - low.y + 60f) / Cell);
            var raw = new float[columns * rows];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                    raw[r * columns + c] = WorldLayout.RegionAt(corner.x + c * Cell, corner.y + r * Cell).key == "pen" ? 1f : 0f;
            shares = Smooth(Smooth(raw, 1), columns);
            map = new Texture2D(columns, rows, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new byte[shares.Length];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = (byte)(shares[i] * 255f);
            map.SetPixelData(pixels, 0);
            map.Apply();
        }

        float[] Smooth(float[] from, int step)
        {
            var to = new float[from.Length];
            for (int i = 0; i < from.Length; i++)
            {
                float sum = 0f;
                for (int k = -4; k <= 4; k++)
                {
                    int j = i + k * step;
                    if (j >= 0 && j < from.Length) sum += from[j];
                }
                to[i] = sum / 9f;
            }
            return to;
        }

        float Share(Vector3 at)
        {
            int c = Mathf.RoundToInt((at.x - corner.x) / Cell), r = Mathf.RoundToInt((at.z - corner.y) / Cell);
            if (c < 0 || r < 0 || c >= columns || r >= rows) return 0f;
            Vector3 away = at - heart.position;
            away.y = 0f;
            return away.magnitude < radius ? 0f : shares[r * columns + c];
        }

        /// <summary>색을 잃어 속성을 알아볼 수 없는 야생 달팽이. 맞은 동안에는 보인다.</summary>
        public static bool Hides(Creature creature) =>
            land != null && creature.Team == Team.Wild && land.Share(creature.transform.position) > 0.5f
            && !(land.shownUntil.TryGetValue(creature, out float until) && Time.time < until);

        /// <summary>한 마리를 놓아줘 색이 더 번지게 한다</summary>
        public static void Grow()
        {
            Game.Places[Key]++;
            if (land == null) return;
            Fx.Ring(land.heart.position, Palette.Gold, 14f, 1.4f);
            Fx.Ring(land.heart.position, Palette.Heal, 24f, 2f);
        }

        void Splash(Vector3 at)
        {
            int oldest = 0;
            for (int i = 1; i < spotLeft.Length; i++) if (spotLeft[i] < spotLeft[oldest]) oldest = i;
            spots[oldest] = at;
            spotLeft[oldest] = SpotSeconds;
        }

        void Update()
        {
            Vector3 away = Game.player.transform.position - heart.position;
            away.y = 0f;
            bool near = away.magnitude < FarAway;
            radius = Mathf.MoveTowards(radius, Goal, 11f * Time.deltaTime);
            Shader.SetGlobalVector(HeartId, new Vector4(heart.position.x, heart.position.z, radius, near ? strength : 0f));
            if (!near) return;
            Shader.SetGlobalTexture(MapId, map);
            Shader.SetGlobalVector(RectId, new Vector4(corner.x - Cell * 0.5f, corner.y - Cell * 0.5f, 1f / (columns * Cell), 1f / (rows * Cell)));
            Watch();
            for (int i = 0; i < spots.Length; i++)
            {
                spotLeft[i] = Mathf.Max(0f, spotLeft[i] - Time.deltaTime);
                float t = 1f - spotLeft[i] / SpotSeconds;
                spots[i].w = SpotRadius * Mathf.Sin(Mathf.Sqrt(t) * Mathf.PI);
            }
            Shader.SetGlobalVectorArray(SpotsId, spots);
            foreach (var blossom in blossoms) blossom.Tick(radius);
        }

        // 잿빛 달팽이가 맞으면 그 자리에서만 잠깐 색이 튄다
        void Watch()
        {
            foreach (var one in Combatant.All)
            {
                if (!(one is Creature creature) || creature.Team != Team.Wild) continue;
                float before = health.TryGetValue(creature, out float hp) ? hp : creature.Hp;
                health[creature] = creature.Hp;
                if (creature.Hp >= before - 0.01f || Share(creature.transform.position) < 0.5f) continue;
                shownUntil[creature] = Time.time + SpotSeconds;
                Splash(creature.transform.position + Vector3.up * 0.7f);
            }
            if (health.Count > 200) health.Clear();
        }

        void OnDisable()
        {
            Shader.SetGlobalVector(HeartId, Vector4.zero);
            if (land == this) land = null;
        }
    }
}
