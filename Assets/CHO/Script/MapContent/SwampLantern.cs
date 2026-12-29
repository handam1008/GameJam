using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>늪 안개와 손에 든 등불. 등불을 들면 늪에서 두 배 멀리 보인다.</summary>
    public class SwampLantern : MonoBehaviour
    {
        const string Key = "늪 등불";

        static readonly int FogParams = Shader.PropertyToID("_TWFogParams");

        [Tooltip("플레이어를 따라다니는 등불 모양")] public Transform lantern;
        public Vector3 hold = new Vector3(-0.75f, 1.05f, 0.35f);
        [Tooltip("등불이 없을 때 늪에서 보이는 거리의 비율")] public float dim = 0.55f;
        [Tooltip("꺼진 등불 둘레에서 한 번 더 줄어드는 비율")] public float dimmer = 0.24f;

        Vector4 clear, written;
        float far = 1f, heavy;

        static GameManager Game => GameManager.Instance;

        /// <summary>등불 가게에서 등불을 받았다</summary>
        public static bool Owned { get => Game.Places[Key] > 0; set => Game.Places[Key] = value ? 1 : 0; }

        void LateUpdate()
        {
            var at = Game.player.transform.position;
            float share = Game.atmosphere.moods.First(m => m.region == "swamp").Share;
            bool outside = !Game.WatchingTank && !Game.InTitle && HouseDoor.Inside == null;
            bool shown = Owned && outside && share > 0.35f && !Game.player.Submerged;
            if (lantern.gameObject.activeSelf != shown) { lantern.gameObject.SetActive(shown); lantern.position = Goal(at); }
            if (shown) lantern.position = Vector3.Lerp(lantern.position, Goal(at), 1f - Mathf.Exp(-14f * Time.deltaTime));

            // 분위기가 안개를 새로 정하면 그 값을 바탕으로 다시 계산한다
            Vector4 now = Shader.GetGlobalVector(FogParams);
            if (now != written) clear = now;
            float ease = 1f - Mathf.Exp(-1.6f * Time.deltaTime);
            heavy = Mathf.Lerp(heavy, outside ? SwampLamp.Thick(at) : 0f, ease);
            float goal = dim * Mathf.Lerp(1f, dimmer, heavy) * (Owned ? 2f : 1f);
            far = Mathf.Lerp(far, goal, ease);
            float scale = outside ? Mathf.Lerp(1f, far, share) : 1f;
            written = new Vector4(clear.x * scale, clear.y * scale, Mathf.Lerp(clear.z, 1f, outside ? heavy * share : 0f), clear.w);
            Shader.SetGlobalVector(FogParams, written);
        }

        Vector3 Goal(Vector3 at) => at + Game.player.transform.rotation * hold + Vector3.up * (Mathf.Sin(Time.time * 2.4f) * 0.05f);

        void OnDisable()
        {
            if (clear != Vector4.zero) Shader.SetGlobalVector(FogParams, clear);
        }
    }
}
