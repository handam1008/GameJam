using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    public class WildZone : MonoBehaviour
    {
        public SpeciesData[] species;
        public PropData[] props;
        public float radius = 19f;
        public float propRadius = 26f;
        public int creatureCount = 4;
        public float respawnSeconds = 20f;
        public SpeciesData guardian;
        public Transform guardianPoint;

        void Start()
        {
            for (int i = 0; i < creatureCount; i++) SpawnCreature(species[i % species.Length]);
            foreach (var prop in props)
                for (int i = 0; i < prop.population; i++) SpawnProp(prop);
            if (guardian != null) Creature.SpawnWild(guardian, guardianPoint.position, true, null);
        }

        void SpawnCreature(SpeciesData species) =>
            Creature.SpawnWild(species, RandomPoint(radius), false,
                (creature, captured) => StartCoroutine(After(respawnSeconds, () => SpawnCreature(species))));

        void SpawnProp(PropData prop) =>
            ShrinkableProp.Spawn(prop, RandomPoint(propRadius), () => StartCoroutine(After(respawnSeconds, () => SpawnProp(prop))));

        static IEnumerator After(float seconds, System.Action action)
        {
            yield return new WaitForSeconds(seconds);
            action();
        }

        Vector3 RandomPoint(float range)
        {
            for (int i = 0; i < 40; i++)
            {
                Vector2 offset = Random.insideUnitCircle * range;
                float x = transform.position.x + offset.x, z = transform.position.z + offset.y;
                var surface = WorldLayout.SurfaceAt(x, z);
                if (surface == Surface.Road || surface == Surface.Lava || !WorldLayout.CanStand(x, z)) continue;
                return WorldLayout.OnGround(new Vector2(x, z), 0.05f);
            }
            return transform.position + Vector3.up * 0.05f;
        }
    }
}
