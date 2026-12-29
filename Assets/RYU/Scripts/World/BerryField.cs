using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public class BerryField : MonoBehaviour
    {
        class Berry
        {
            public Vector3 position;
            public float readyAt;
            public Transform view;
        }

        const float ShowDistance = 60f;
        const float PickDistance = 1.5f;

        public int count = 240;
        public float gap = 16f;
        public float regrowSeconds = 90f;
        [Tooltip("하나를 먹으면 차는 체력 비율")] public float heal = 0.2f;

        static readonly Pool<GameObject, Transform> pool = new Pool<GameObject, Transform>(prefab => MeshMerge.Copy(prefab, null).transform);

        readonly List<Berry> berries = new List<Berry>();
        GameObject prefab;

        void Start()
        {
            prefab = GameManager.Instance.database.berry;
            var random = new System.Random(4);
            for (int i = 0; i < 60000 && berries.Count < count; i++)
            {
                float x = WorldLayout.Origin.x + (float)random.NextDouble() * WorldLayout.Size.x;
                float z = WorldLayout.Origin.y + (float)random.NextDouble() * WorldLayout.Size.y;
                if (!Suits(x, z)) continue;
                var at = WorldLayout.OnGround(new Vector2(x, z), -0.05f);
                if (berries.TrueForAll(b => (b.position - at).sqrMagnitude > gap * gap)) berries.Add(new Berry { position = at });
            }
        }

        static bool Suits(float x, float z)
        {
            if (WorldLayout.SurfaceAt(x, z) != Surface.Ground || !WorldLayout.CanStand(x, z) || WorldLayout.Height(x, z) < 0f) return false;
            const float side = 2.5f;
            return WorldLayout.SurfaceAt(x + side, z) == Surface.Road || WorldLayout.SurfaceAt(x - side, z) == Surface.Road
                || WorldLayout.SurfaceAt(x, z + side) == Surface.Road || WorldLayout.SurfaceAt(x, z - side) == Surface.Road;
        }

        void Update()
        {
            var player = GameManager.Instance.player;
            var here = player.transform.position;
            foreach (var berry in berries)
            {
                float distance = (berry.position - here).sqrMagnitude;
                bool show = distance < ShowDistance * ShowDistance && Time.time >= berry.readyAt;
                if (show != (berry.view != null)) Toggle(berry, show);
                if (!show || distance > PickDistance * PickDistance || player.HpRatio >= 1f || !GameManager.Instance.CanControl) continue;
                berry.readyAt = Time.time + regrowSeconds;
                GameManager.Instance.Achievements.Add(Feats.Berry);
                GameManager.Instance.Eat(heal, berry.position + Vector3.up);
            }
        }

        void Toggle(Berry berry, bool show)
        {
            if (!show)
            {
                pool.Give(prefab, berry.view);
                berry.view = null;
                return;
            }
            berry.view = pool.Take(prefab);
            berry.view.SetPositionAndRotation(berry.position, Quaternion.Euler(0f, berry.position.x * 40f, 0f));
            berry.view.gameObject.SetActive(true);
        }
    }
}
