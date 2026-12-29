using UnityEngine;

namespace TinyWorld
{
    /// <summary>길을 따라 흐르는 해류. 어디에서 들어와도 끝까지 실어다 준다.</summary>
    public class SeaCurrent : SeaStream
    {
        [Tooltip("흐르는 길 (월드 좌표)")] public Vector3[] path = new Vector3[0];
        public float halfWidth = 5.6f;
        public float halfDepth = 3.4f;
        public float speed = 21f;
        [Tooltip("탔을 때 뜨는 글")] public string message;

        Bounds reach;
        bool riding;

        void Awake()
        {
            reach = new Bounds(path[0], Vector3.zero);
            foreach (var p in path) reach.Encapsulate(p);
            reach.Expand(new Vector3(halfWidth, halfDepth, halfWidth) * 2f);
        }

        protected override Vector3 Flow(Vector3 at)
        {
            if (!reach.Contains(at) || AirDome.Holds(at)) return Vector3.zero;
            float best = halfWidth * halfWidth;
            Vector3 along = Vector3.zero, middle = Vector3.zero;
            for (int i = 0; i + 1 < path.Length; i++)
            {
                Vector3 a = path[i], b = path[i + 1], way = b - a;
                float t = Vector3.Dot(at - a, way) / way.sqrMagnitude;
                // 길의 양 끝 밖에서는 끌어당기지 않는다
                if (t < 0f && i == 0 || t > 1f && i + 2 == path.Length) continue;
                Vector3 near = a + way * Mathf.Clamp01(t), away = near - at;
                if (Mathf.Abs(away.y) > halfDepth) continue;
                away.y = 0f;
                if (away.sqrMagnitude >= best) continue;
                best = away.sqrMagnitude;
                along = way.normalized;
                middle = away;
            }
            float edge = Mathf.Sqrt(best) / halfWidth;
            // 가운데가 가장 빠르고, 가장자리로 갈수록 약해서 옆으로 빠져나올 수 있다
            return along * (speed * Mathf.Clamp01((1f - edge) * 3f)) + middle * 0.5f;
        }

        void Update()
        {
            bool now = Game.CanControl && Flow(Game.player.transform.position).sqrMagnitude > 16f;
            if (now && !riding)
            {
                Sfx.Play(Sound.Water, 0.7f, 0f, 0.7f);
                GameUI.Instance.Toast(message);
            }
            if (now && Random.value < Time.deltaTime * 14f) Fx.Trail(Game.player.Center + Random.insideUnitSphere * 1.6f, Palette.Cream, 0.3f);
            riding = now;
        }
    }
}
