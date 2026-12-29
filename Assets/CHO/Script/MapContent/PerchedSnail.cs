using UnityEngine;

namespace TinyWorld
{
    /// <summary>높은 둥지에 혼자 사는 드문 달팽이. 가까이 가면 나와 있고, 사라지면 한참 뒤에 다시 온다.</summary>
    public class PerchedSnail : MonoBehaviour
    {
        const float Wake = 70f, Sleep = 95f;

        public SpeciesData species;
        public string title;
        public int level = 18;
        public Rank rank = Rank.Alpha;
        public float respawnSeconds = 300f;

        Creature live;
        float wait;

        static GameManager Game => GameManager.Instance;

        void Update()
        {
            float far = Vector3.Distance(Game.player.transform.position, transform.position);
            if (live == null)
            {
                if (Time.time < wait || far > Wake) return;
                live = Creature.SpawnWild(species, level, rank, title, transform.position, captured =>
                {
                    Game.player.ForgetTarget(live);
                    live = null;
                    wait = Time.time + respawnSeconds;
                });
                return;
            }
            if (far < Sleep) return;
            Game.player.ForgetTarget(live);
            live.Release();
            live = null;
        }
    }
}
