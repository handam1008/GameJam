using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>놓아준 달팽이들이 큰 꽃 둘레를 천천히 돌아다닌다. 누구였는지 저장해 둔다.</summary>
    public class FreedSnails : MonoBehaviour
    {
        const float Near = 5f, Far = 15f, Speed = 0.55f, Seen = 90f;

        class Walker
        {
            public Transform body;
            public float angle, reach, way, rest, phase;
        }

        readonly List<Walker> walkers = new List<Walker>();

        static GameManager Game => GameManager.Instance;
        static string Key(int i) => "놓아준 달팽이 " + i;

        void Start()
        {
            for (int i = 0; i < PaleLand.Whole; i++)
            {
                int kind = Game.Places[Key(i)];
                if (kind > 0 && kind <= Game.database.species.Length) Walk(Game.database.species[kind - 1], i);
            }
        }

        public void Add(SpeciesData species, int number)
        {
            Game.Places[Key(number)] = System.Array.IndexOf(Game.database.species, species) + 1;
            var walker = Walk(species, number);
            Fx.Burst(walker.body.position + Vector3.up, Palette.Gold, 24, 5f);
        }

        Walker Walk(SpeciesData species, int number)
        {
            var body = MeshMerge.Copy(species.model, transform).transform;
            var walker = new Walker { body = body, angle = number * 137f, reach = Mathf.Lerp(Near, Far, (number * 0.38f) % 1f), way = number % 2 == 0 ? 1f : -1f, phase = number * 1.3f };
            walkers.Add(walker);
            Step(walker, 0f);
            return walker;
        }

        void Update()
        {
            if ((Game.player.transform.position - transform.position).sqrMagnitude > Seen * Seen) return;
            foreach (var walker in walkers) Step(walker, Time.deltaTime);
        }

        void Step(Walker w, float dt)
        {
            // 조금 가다가 쉬고, 가끔 방향을 바꾼다
            w.rest -= dt;
            bool still = w.rest > 0f;
            if (!still && dt > 0f && Random.value < dt * 0.12f) w.rest = Random.Range(2f, 5f);
            if (!still && dt > 0f && Random.value < dt * 0.04f) w.way = -w.way;
            if (!still) w.angle += w.way * Speed / w.reach * Mathf.Rad2Deg * dt;
            var side = Quaternion.Euler(0f, w.angle, 0f) * Vector3.forward;
            var at = transform.position + side * (w.reach + Mathf.Sin(w.angle * 0.05f + w.phase) * 1.4f);
            w.body.position = WorldLayout.OnGround(new Vector2(at.x, at.z));
            var look = Quaternion.LookRotation(Vector3.Cross(Vector3.up, side) * w.way);
            w.body.rotation = dt > 0f ? Quaternion.Slerp(w.body.rotation, look, 3f * dt) : look;
            float breath = Mathf.Sin(Time.time * (still ? 2.2f : 4.5f) + w.phase);
            w.body.localScale = new Vector3(1f - breath * 0.02f, 1f + breath * 0.035f, 1f + breath * 0.02f);
        }
    }
}
