using UnityEngine;

namespace TinyWorld
{
    /// 비바리움 안쪽 공간. 실제로 작아지는 대신 거대한 책상 위의 유리병 세트로 이동한다.
    public class VivariumRoom : MonoBehaviour
    {
        public Transform entry;
        public Transform exit;
        public Renderer ground;
        public TerrariumView land;
        public Renderer glassRim;
        public Transform residents;
        public float radius = 11f;

        public Vivarium Current { get; private set; }

        void Awake() => land.SoilChanged = Settle;

        public void Show(Vivarium jar)
        {
            Clear();
            Current = jar;
            land.Show(jar.Land);
            Color theme = ElementChart.Color(jar.Theme);
            float amount = jar.Theme == Element.None ? 0f : 0.55f;
            ground.material.SetColor("_BaseColor", Color.Lerp(Palette.Grass, theme, amount));
            glassRim.material.SetColor("_RimColor", Color.Lerp(Palette.Cream, theme, amount).Bright(1.2f).Alpha(0.5f));

            for (int i = 0; i < jar.Props.Count; i++)
            {
                Vector3 offset = Quaternion.Euler(0f, 30f + i * 60f, 0f) * Vector3.forward * (radius * 0.72f);
                Instantiate(jar.Props[i].model, transform.position + offset, Quaternion.Euler(0f, i * 60f, 0f), residents);
            }
            foreach (var c in jar.Creatures) AddCreature(c);
            Settle();
        }

        /// 땅 높이가 바뀌면 그 위의 것들을 함께 올리고 내린다.
        void Settle()
        {
            foreach (Transform child in residents)
            {
                if (child.GetComponent<Combatant>() != null) continue;
                var p = child.position;
                child.position = new Vector3(p.x, land.HeightAt(p), p.z);
            }
            foreach (var c in Combatant.All)
            {
                var p = c.transform.position;
                if (Vector3.Distance(p, transform.position) > radius + 4f) continue;
                float height = land.HeightAt(p);
                if (p.y < height) c.Teleport(new Vector3(p.x, height + 0.03f, p.z));
            }
        }

        public void AddCreature(CreatureInstance creature)
        {
            Vector2 offset = Random.insideUnitCircle * (radius * 0.5f);
            Vector3 position = transform.position + new Vector3(offset.x, 0f, offset.y);
            position.y = land.HeightAt(position) + 0.05f;
            Creature.SpawnResident(creature, transform.position, position, radius * 0.7f).transform.SetParent(residents, true);
        }

        /// 엔딩용: 거대했던 보스가 작아진 채 병 안에 서 있다.
        public Transform AddBoss(GameObject model)
        {
            var boss = Instantiate(model, transform.position, Quaternion.Euler(0f, 180f, 0f), residents).transform;
            boss.localScale = Vector3.one * 0.45f;
            Settle();
            return boss;
        }

        void Clear()
        {
            for (int i = residents.childCount - 1; i >= 0; i--) Destroy(residents.GetChild(i).gameObject);
        }
    }
}
