using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>나선길의 밧줄. 위에서 한 번 내려 두면 아래에서 바로 타고 오른다.</summary>
    public class ClimbRope : MonoBehaviour
    {
        const float Speed = 11f;

        [Tooltip("저장할 이름")] public string key;
        [Tooltip("감겨 있는 밧줄")] public GameObject coil;
        [Tooltip("드리운 밧줄. 위 끝이 원점이다")] public Transform line;
        [Tooltip("아래에서 위로 지나는 자리")] public Transform[] path = new Transform[0];

        bool riding;

        static GameManager Game => GameManager.Instance;

        public bool Down => Game.Places[key] > 0;
        public bool Free => !riding;

        void Start()
        {
            coil.SetActive(!Down);
            line.gameObject.SetActive(Down);
        }

        public void Use(bool top)
        {
            if (!Down) StartCoroutine(Drop());
            else StartCoroutine(Ride(top));
        }

        IEnumerator Drop()
        {
            riding = true;
            Game.Places[key] = 1;
            coil.SetActive(false);
            line.gameObject.SetActive(true);
            Sfx.Play(Sound.Dodge, 0.8f, 0f, 0.7f);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 1.6f)
            {
                line.localScale = new Vector3(1f, Mathf.Max(0.01f, t * t), 1f);
                yield return null;
            }
            line.localScale = Vector3.one;
            Fx.Dust(path[0].position, 14);
            Sfx.Play(Sound.Slam, 0.5f);
            GameUI.Instance.Banner("밧줄을 내렸습니다", "이제 아래에서 바로 올라올 수 있습니다");
            riding = false;
        }

        IEnumerator Ride(bool top)
        {
            riding = true;
            var player = Game.player;
            var motor = (IMotor)player;
            player.Dismount();
            Sfx.Play(Sound.Jump, 0.6f);
            for (int i = 0; i + 1 < path.Length && Game.CanControl; i++)
            {
                Vector3 a = path[top ? path.Length - 1 - i : i].position, b = path[top ? path.Length - 2 - i : i + 1].position;
                float gone = 0f, all = Vector3.Distance(a, b);
                while (gone < all && Game.CanControl)
                {
                    gone += Time.deltaTime * Speed;
                    player.Teleport(Vector3.Lerp(a, b, gone / all));
                    motor.FallSpeed = 0f;
                    motor.Face(line.position - player.transform.position, 20f);
                    yield return null;
                }
            }
            Fx.Dust(player.transform.position, 6);
            Sfx.Play(Sound.Step, 0.8f);
            riding = false;
        }
    }
}
