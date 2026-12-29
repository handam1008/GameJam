using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>번갈아 입을 여는 진주조개. 열려 있는 동안에만 구슬을 꺼낼 수 있고, 꺼내면 새 구슬이 자랄 때까지 다물고 있다.</summary>
    public class PearlClam : MonoBehaviour
    {
        public static readonly List<PearlClam> All = new List<PearlClam>();

        public const float Shut = 3f, Wide = -58f;
        const float Cycle = 8.6f, OpenSeconds = 4.4f, WarnSeconds = 0.8f, GrowSeconds = 150f, Bite = 1.5f;

        [Tooltip("위쪽 껍데기")] public Transform lid;
        [Tooltip("열린 동안에만 꺼낼 수 있는 구슬")] public ClamPearl pearl;

        float angle = Shut;
        bool open;
        double grownAt;

        static GameManager Game => GameManager.Instance;

        /// <summary>구슬을 꺼내 가서 비어 있다</summary>
        public bool Empty => Time.timeAsDouble < grownAt;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        void Start() => pearl.gameObject.SetActive(false);

        void Update()
        {
            // 놓인 자리에 따라 여는 때가 달라서 옆 조개와 번갈아 열린다
            float time = Mathf.Repeat(Time.time + (transform.position.x - transform.position.z) * 0.0115f * Cycle, Cycle);
            bool now = !Empty && time < OpenSeconds;
            if (now != open) Turn(now);
            float target = open ? Wide : Shut;
            // 다물기 바로 전에 떨어서 알려 준다
            if (open && time > OpenSeconds - WarnSeconds) target += 14f + Mathf.Sin(Time.time * 55f) * 4f;
            angle = Mathf.MoveTowards(angle, target, (open ? 150f : 420f) * Time.deltaTime);
            lid.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }

        void Turn(bool now)
        {
            open = now;
            pearl.gameObject.SetActive(now);
            var player = Game.player;
            Vector3 away = player.transform.position - transform.position;
            if (away.sqrMagnitude > 900f) return;
            Sfx.Play(now ? Sound.Orb : Sound.ShieldBlock, now ? 0.25f : 0.35f, 0f, now ? 0.7f : 0.8f);
            if (now || Empty || away.magnitude > Bite * transform.lossyScale.x || !Game.CanTakeDamage) return;
            player.TakeDamage(player.MaxHp * 0.06f, Element.None, null);
            player.Push(away, 14f);
        }

        public void Take()
        {
            grownAt = Time.timeAsDouble + GrowSeconds;
            Fx.Burst(pearl.point.position, Palette.Cream, 14, 4f);
        }
    }
}
