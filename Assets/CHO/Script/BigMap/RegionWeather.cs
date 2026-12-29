using System;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>카메라를 따라다니며 지금 있는 지역의 눈, 재, 낙엽 같은 것을 날린다.</summary>
    public class RegionWeather : MonoBehaviour
    {
        [Serializable]
        public class Air
        {
            [Tooltip("지역 열쇠말. 물속은 undersea")] public string region;
            public ParticleSystem particles;
            [Tooltip("1초에 나오는 수")] public float rate;
            [NonSerialized] public float share;
        }

        public Air[] airs = new Air[0];
        [Tooltip("지역이 바뀔 때 서서히 바뀌는 시간(초)")] public float fade = 3f;

        void LateUpdate()
        {
            var eye = Camera.main;
            if (eye == null) return;
            var at = eye.transform.position;
            transform.position = at;
            // 사육장은 맵에서 멀리 떨어져 있어 아무것도 날리지 않는다. 집 안에서도 날리지 않는다
            bool home = HouseDoor.Inside != null;
            string region = home || at.x > 2000f ? "" : at.y < WorldLayout.WaterLevel ? "undersea" : WorldLayout.RegionAt(at.x, at.z).key;
            foreach (var air in airs)
            {
                air.share = home ? 0f : Mathf.MoveTowards(air.share, air.region == region ? 1f : 0f, Time.deltaTime / fade);
                var emission = air.particles.emission;
                emission.rateOverTimeMultiplier = air.rate * air.share;
            }
        }
    }
}
