using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// 한 속성 지역. 생물과 환경물을 채우고, 잡아가면 시간이 지나 다시 채운다.
    public class WildZone : MonoBehaviour
    {
        public Element element;
        public float radius = 19f;
        public int creatureCount = 4;
        public int propCount = 5;
        public float respawnSeconds = 20f;
        public Transform guardianPoint;

        void Start()
        {
            // 같은 속성의 종을 번갈아 채워 모든 종이 나오게 한다.
            var species = GameManager.Instance.database.AllSpeciesOf(element);
            for (int i = 0; i < creatureCount; i++) SpawnCreature(species[i % species.Length]);
            for (int i = 0; i < propCount; i++) SpawnProp();
            Creature.SpawnWild(GameManager.Instance.database.SpeciesOf(element), guardianPoint.position, true, null);
        }

        void SpawnCreature(SpeciesData species) =>
            Creature.SpawnWild(species, RandomPoint(), false,
                (creature, captured) => StartCoroutine(After(respawnSeconds, () => SpawnCreature(species))));

        void SpawnProp() =>
            ShrinkableProp.Spawn(GameManager.Instance.database.PropOf(element), RandomPoint(),
                () => StartCoroutine(After(respawnSeconds, SpawnProp)));

        static IEnumerator After(float seconds, System.Action action)
        {
            yield return new WaitForSeconds(seconds);
            action();
        }

        Vector3 RandomPoint()
        {
            Vector2 offset = Random.insideUnitCircle * radius;
            return transform.position + new Vector3(offset.x, 0.05f, offset.y);
        }
    }
}
