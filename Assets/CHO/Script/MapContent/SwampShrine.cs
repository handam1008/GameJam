using System.Collections;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>물에 잠긴 사당: 늪의 꺼진 등불 세 개를 켜고 제단에 불을 옮기면 못의 물이 빠지고 물속 문이 드러난다.</summary>
    public class SwampShrine : Landmark
    {
        public const string Key = "물에 잠긴 사당";
        const float DrainSeconds = 7f;

        static readonly int Dry = Shader.PropertyToID("_TWDry");

        public SwampLamp[] lamps;
        [Tooltip("문 위에 하나씩 켜지는 불")] public GameObject[] sockets;
        [Tooltip("물이 빠지는 동안만 보이는 수면")] public Transform water;
        public float radius = 21f, depth = 2.3f;
        [Tooltip("물이 있을 때 문을 막은 돌")] public GameObject lid;
        [Tooltip("물이 빠지면 나타나는 문")] public GameObject door;

        bool draining;
        Vector2 centre;

        static GameManager Game => GameManager.Instance;
        public static bool Open => Game.Places[Key] > 0;
        public int Lit => lamps.Count(l => l.Lit);

        public override string Prompt => draining ? "" : Lit < lamps.Length ? $"E 제단 살펴보기 ({Lit}/{lamps.Length})" : "E 제단에 불 옮기기";

        IEnumerator Start()
        {
            centre = new Vector2(water.position.x, water.position.z);
            water.gameObject.SetActive(false);
            lid.SetActive(!Open);
            door.SetActive(Open);
            if (Open) { Restore(); Empty(); }
            // 등불이 저장된 모습으로 켜진 다음에 센다
            yield return null;
            Refresh();
        }

        public void Refresh()
        {
            for (int i = 0; i < sockets.Length; i++) sockets[i].SetActive(i < Lit);
        }

        void Empty()
        {
            Shader.SetGlobalVector(Dry, new Vector4(centre.x, centre.y, radius));
            AirDome.Drain(centre, radius);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Shader.SetGlobalVector(Dry, Vector4.zero);
            AirDome.Fill(centre);
        }

        public override bool Use()
        {
            if (draining) return true;
            if (Lit == lamps.Length) StartCoroutine(Drain());
            else
            {
                Sfx.Play(Sound.Deny, 0.6f);
                GameUI.Instance.Toast($"늪에 흩어진 꺼진 등불을 모두 켜야 합니다 ({Lit}/{lamps.Length})");
            }
            return true;
        }

        IEnumerator Drain()
        {
            draining = true;
            Game.Places[Key] = 1;
            Fx.LevelUp(point.position, 2.4f);
            Sfx.Play(Sound.Gate, 0.8f, 0f, 0.7f);
            GameUI.Instance.Banner(Key, "사당의 물이 빠집니다");
            Empty();
            water.gameObject.SetActive(true);
            var top = new Vector3(water.position.x, WorldLayout.WaterLevel, water.position.z);
            float splash = 0f;
            yield return Ease.Tween(DrainSeconds, t =>
            {
                water.position = top + Vector3.down * (depth * Mathf.SmoothStep(0f, 1f, t));
                if ((splash -= Time.deltaTime) > 0f) return;
                splash = 0.5f;
                Feel.Shake(0.12f);
                Sfx.Play(Sound.Water, 0.5f, 0.05f, 0.7f);
                Fx.Ring(door.transform.position + door.transform.forward * 2f + Vector3.up * (water.position.y - door.transform.position.y), Palette.Water, 3f, 0.8f);
            });
            water.gameObject.SetActive(false);
            lid.SetActive(false);
            door.SetActive(true);
            Fx.LevelUp(door.transform.position + door.transform.forward, 2.2f);
            Sfx.Play(Sound.Fanfare, 0.8f, 0f);
            GameUI.Instance.Toast("물속에 있던 문이 열렸습니다. 돌계단으로 내려가 보세요");
            Finish();
        }
    }
}
