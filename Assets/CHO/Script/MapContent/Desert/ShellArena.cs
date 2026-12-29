using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>거대 껍데기 안의 결투장. 벽의 굴에서 달팽이 무리가 차례로 나오고, 마지막에 껍데기 지킴이가 나온다.</summary>
    public class ShellArena : MonoBehaviour
    {
        const string Key = "껍데기 결투장";
        static readonly string[] order = { "첫째 무리", "둘째 무리", "마지막 무리" };

        [System.Serializable]
        public class Wave
        {
            public SpeciesData[] species;
            public int count = 3, level = 55;
            [Tooltip("무리를 이끄는 우두머리. 없으면 비운다")] public SpeciesData chief;
            public string chiefName;
            public int chiefLevel;
        }

        public Wave[] waves;
        [Tooltip("달팽이가 나오는 굴 앞")] public Transform[] holes;
        [Tooltip("굴마다 무리가 나올 때 켜지는 빛")] public GameObject[] glows;
        public Treasure chest;
        [Tooltip("다시 이겼을 때 나오는 재료")] public TownPlace.Cost[] again = new TownPlace.Cost[0];

        readonly List<Creature> live = new List<Creature>();

        static GameManager Game => GameManager.Instance;

        void Awake()
        {
            foreach (var glow in glows) glow.SetActive(false);
            chest.gameObject.SetActive(false);
        }

        IEnumerator Start()
        {
            // 이겼는데 상자를 못 열고 나갔으면 상자부터 준다
            if (Game.Places[Key] > 0 && Game.Places[chest.key] == 0) { chest.gameObject.SetActive(true); yield break; }
            while (!Game.CanControl) yield return null;
            yield return new WaitForSeconds(1.6f);
            for (int i = 0; i < waves.Length; i++)
            {
                GameUI.Instance.Banner(order[Mathf.Min(i, order.Length - 1)], waves[i].chief != null ? $"{waves[i].chiefName}를 이기세요" : $"달팽이 {waves[i].count}마리를 이기세요");
                Sfx.Play(waves[i].chief != null ? Sound.Roar : Sound.Warning, 0.7f, 0f);
                foreach (var glow in glows) glow.SetActive(true);
                yield return new WaitForSeconds(1.4f);
                Send(waves[i]);
                while (live.Count > 0) yield return null;
                foreach (var glow in glows) glow.SetActive(false);
                yield return new WaitForSeconds(1.8f);
            }
            Win();
        }

        void Send(Wave wave)
        {
            int from = Random.Range(0, holes.Length);
            for (int i = 0; i < wave.count; i++)
            {
                var kind = wave.species[i % wave.species.Length];
                Spawn(kind, wave.level + i % 2, Rank.Normal, kind.displayName, holes[(from + i * 2) % holes.Length].position);
            }
            if (wave.chief == null) return;
            Spawn(wave.chief, wave.chiefLevel, Rank.Alpha, wave.chiefName, Vector3.Lerp(holes[holes.Length / 2].position, transform.position, 0.45f));
            Feel.Shake(0.5f);
        }

        void Spawn(SpeciesData kind, int level, Rank rank, string title, Vector3 at)
        {
            Creature one = null;
            // 가운데를 집으로 삼아야 구멍에서 나와 몰려온다
            one = Creature.SpawnWild(kind, level, rank, title, Vector3.Lerp(transform.position, at, 0.15f) + Vector3.up * 0.1f, captured =>
            {
                Game.player.ForgetTarget(one);
                live.Remove(one);
            });
            live.Add(one);
            one.Teleport(at + Vector3.up * 0.1f);
            one.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.position - at, Vector3.up));
            Fx.Dust(at, 14);
            Fx.Burst(at + Vector3.up, ElementChart.Color(kind.element), 18, 6f);
        }

        void Win()
        {
            Game.Places[Key]++;
            GameUI.Instance.Banner("껍데기 결투장", "모든 무리를 이겼습니다");
            Sfx.Play(Sound.Fanfare, 0.9f, 0f);
            Fx.Confetti(Game.player.Center, 50);
            var at = chest.transform.position;
            Fx.LevelUp(at, 2.4f);
            if (Game.Places[chest.key] == 0) { chest.gameObject.SetActive(true); return; }
            for (int i = 0; i < again.Length; i++)
            {
                Game.Gather(again[i].mat, at + Vector3.up * (0.8f + 0.5f * i), again[i].count);
                Fx.WorldText(at + Vector3.up * (1.6f + 0.7f * i), $"+{again[i].count} {Materials.Name(again[i].mat)}", Materials.Color(again[i].mat), 0.14f);
            }
        }

        // 나가거나 쓰러지면 남은 무리도 사라진다
        void OnDestroy()
        {
            if (Game == null) return;
            foreach (var one in live)
            {
                if (one == null) continue;
                Game.player.ForgetTarget(one);
                one.Release();
            }
        }
    }
}
