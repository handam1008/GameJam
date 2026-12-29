using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>거울 신전: 돌기둥 세 개를 거울 바닥에 비친 무늬와 맞추면 안쪽 방이 열린다.</summary>
    public class MirrorPuzzle : MonoBehaviour
    {
        public const string Key = "거울 신전";

        public MirrorPillar[] pillars;
        [Tooltip("풀기 전에 문을 덮은 돌")] public GameObject lid;
        [Tooltip("풀면 나타나는 문")] public GameObject door;

        static GameManager Game => GameManager.Instance;

        void Start()
        {
            bool solved = Game.Places[Key] > 0;
            if (solved) foreach (var pillar in pillars) pillar.Solve();
            Show(solved);
        }

        void Show(bool open)
        {
            lid.SetActive(!open);
            door.SetActive(open);
        }

        public void Check()
        {
            if (Game.Places[Key] > 0 || !pillars.All(p => p.Right)) return;
            Game.Places[Key] = 1;
            foreach (var pillar in pillars) pillar.Solve();
            Show(true);
            Fx.LevelUp(door.transform.position, 2.4f);
            Feel.Shake(0.35f);
            Sfx.Play(Sound.Fanfare, 0.8f, 0f);
            GameUI.Instance.Banner("거울 신전", "안쪽 방이 열렸습니다");
        }
    }
}
