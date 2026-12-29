using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 잊힌 반도 우두머리 잊혀진 왕 왕팽이 (레벨 92). 모델은 SDG의 ForgotKingBoss.
    /// 1. 뿌리 세 갈래: 플레이어 쪽으로 줄 세 개가 깔리고 뿌리가 차례로 솟는다. 맞으면 뿌리에 묶여 2초 느려진다.
    /// 2. 덩굴 채찍: 앞쪽 부채꼴이 깔린 뒤 덩굴이 휘둘러진다. 맞으면 보스 쪽으로 끌려온다.
    /// 3. (화났을 때) 옛 왕국의 부름: 플레이어 둘레에 뿌리 기둥 여섯 개가 차례로 솟고, 왕관이 빛나며 잊힌 빛이 쏟아진다.
    public class ForgotKing : BossBrain
    {
        static readonly Color Moss = new Color(0.45f, 0.62f, 0.38f);
        static readonly Color Root = new Color(0.45f, 0.33f, 0.24f);
        static readonly Color Faded = new Color(0.78f, 0.78f, 0.74f);

        protected override int Patterns => 2;
        protected override Color Tone => Moss;

        protected override IEnumerator Pattern(int index)
        {
            switch (index)
            {
                case 0: return Roots();
                case 1: return Whip();
                default: return Kingdom();
            }
        }

        IEnumerator Roots()
        {
            const float length = 16f, width = 1.8f;
            var aim = FoeAt - Ground;
            aim.y = 0f;
            aim.Normalize();
            var ways = new List<Vector3>();
            int count = Angry ? 5 : 3;
            for (int i = 0; i < count; i++) ways.Add(Quaternion.Euler(0f, (i - (count - 1) * 0.5f) * 22f, 0f) * aim);
            foreach (var w in ways) Fx.WarnLine(Ground, w, length, width, Tempo(0.9f), Palette.Danger);
            Sfx.Play(Sound.Warning, 0.6f);
            yield return Charge(0.9f);
            Sfx.Play(Sound.Earth, 0.9f, 0.1f, 0.8f);
            var hit = new HashSet<Combatant>();
            for (float d = Me.Radius + 1f; d <= length; d += 1.4f)
            {
                foreach (var w in ways)
                {
                    var at = Ground + w * d;
                    at.y = WorldLayout.Height(at.x, at.z);
                    Sprout(at, 1f);
                    Bind(at, width * 0.6f, Power(0.9f), hit);
                }
                yield return new WaitForSeconds(0.04f);
            }
        }

        /// 뿌리 하나가 솟는 모습
        void Sprout(Vector3 at, float size)
        {
            for (int i = 0; i < 3; i++)
                Fx.Particle(FxKind.Crystal, at + Random.insideUnitSphere * 0.4f * size, Vector3.up * 0.5f, Random.value < 0.6f ? Root : Moss, Random.Range(0.9f, 1.6f) * size, 0.8f);
            Fx.Particle(FxKind.Leaf, at + Vector3.up * size, Random.insideUnitSphere * 2f + Vector3.up * 3f, Moss, 0.3f, 1f);
            Fx.Dust(at, 3);
        }

        void Bind(Vector3 at, float radius, float damage, HashSet<Combatant> hit)
        {
            for (int i = Combatant.All.Count - 1; i >= 0; i--)
            {
                var c = Combatant.All[i];
                if (c.Team != Team.Player || !c.Targetable || hit.Contains(c)) continue;
                var to = c.transform.position - at;
                to.y = 0f;
                if (to.magnitude > radius + c.Radius) continue;
                hit.Add(c);
                c.TakeDamage(damage, Element.Grass, Me);
                c.Slow(2f);
                if (!c.Evading) Fx.WorldText(c.Center + Vector3.up, "뿌리에 묶임", Moss, 0.15f);
                for (int k = 0; k < 8; k++)
                {
                    float a = k / 8f * Mathf.PI * 2f;
                    Fx.Particle(FxKind.Leaf, c.transform.position + new Vector3(Mathf.Cos(a), 0.3f, Mathf.Sin(a)) * 0.8f, Vector3.up * 2f, Root, 0.35f, 1.5f);
                }
            }
        }

        IEnumerator Whip()
        {
            const float reach = 11f, degrees = 100f;
            var forward = FoeAt - Ground;
            forward.y = 0f;
            forward.Normalize();
            Me.TurnTo(FoeAt);
            Fx.WarnCone(Ground, forward, reach, degrees, Tempo(1f), Palette.Danger);
            Sfx.Play(Sound.Warning, 0.7f);
            yield return Charge(1f);
            Sfx.Play(Sound.Wind, 1f, 0.1f, 0.6f);
            Me.Pulse(2f);
            var hit = new HashSet<Combatant>();
            float seconds = 0.45f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                var dir = Quaternion.Euler(0f, Mathf.Lerp(-degrees * 0.5f, degrees * 0.5f, k), 0f) * forward;
                for (int i = 0; i < 6; i++)
                {
                    var p = Me.Center + dir * Random.Range(Me.Radius, reach);
                    Fx.Particle(i % 2 == 0 ? FxKind.Leaf : FxKind.Swoosh, p, Vector3.Cross(Vector3.up, dir) * 6f, i % 3 == 0 ? Root : Moss, Random.Range(0.3f, 0.8f), 0.4f);
                }
                for (int i = Combatant.All.Count - 1; i >= 0; i--)
                {
                    var c = Combatant.All[i];
                    if (c.Team != Team.Player || !c.Targetable || hit.Contains(c)) continue;
                    var to = c.transform.position - Ground;
                    to.y = 0f;
                    if (to.magnitude > reach + c.Radius || Vector3.Angle(dir, to) > 12f) continue;
                    hit.Add(c);
                    c.TakeDamage(Power(1.1f), Element.Grass, Me);
                    c.Push(-to, 9f);
                    Fx.Burst(c.Center, Moss, 12, 5f);
                }
                yield return null;
            }
            Feel.Shake(0.3f, Ground);
        }

        IEnumerator Kingdom()
        {
            var crown = Me.Center + Vector3.up * (Me.Radius + 1f);
            Fx.WorldText(crown + Vector3.up * 0.6f, "옛 왕국이 깨어난다", Palette.Gold, 0.2f);
            Fx.Flash(crown, Palette.Gold, 3f, 0.5f);
            Sfx.Play(Sound.Roar, 0.9f, 0f, 0.7f);
            yield return Charge(0.8f);
            var hit = new HashSet<Combatant>();
            for (int i = 0; i < 6; i++)
            {
                var at = i % 2 == 0 ? FoeAt : Around(FoeAt, 4f);
                at.y = WorldLayout.Height(at.x, at.z);
                StartCoroutine(Pillar(at, Tempo(0.8f), hit));
                Fx.Particle(FxKind.Streak, crown, (at - crown).normalized * 14f, Palette.Gold, 0.6f, 0.3f);
                yield return new WaitForSeconds(Tempo(0.35f));
            }
            yield return new WaitForSeconds(Tempo(1f));
        }

        IEnumerator Pillar(Vector3 at, float warn, HashSet<Combatant> hit)
        {
            const float radius = 2.2f;
            Fx.Warn(at, radius, warn, Palette.Danger);
            yield return new WaitForSeconds(warn);
            for (int i = 0; i < 4; i++) Sprout(at + Random.insideUnitSphere * 0.6f, 1.6f);
            for (int i = 0; i < 10; i++)
                Fx.Particle(FxKind.Puff, at + Vector3.up * Random.Range(0f, 3f), Vector3.up * 2f + Random.insideUnitSphere, Faded.Alpha(0.7f), Random.Range(0.6f, 1f), 1.2f);
            Fx.Ring(at, Palette.Gold, radius * 1.4f, 0.35f);
            Sfx.Play(Sound.Earth, 0.6f, 0.1f, 1.1f);
            Feel.Shake(0.2f, at);
            hit.Clear();
            Bind(at, radius, Power(1f), hit);
        }

        protected override void Ambient(Vector3 ground, float radius, bool angry)
        {
            Fx.Particle(FxKind.Puff, Around(ground, radius) + Vector3.up * Random.Range(0.2f, 1.5f), Vector3.up * Random.Range(0.3f, 0.7f), Faded.Alpha(0.6f), Random.Range(0.2f, 0.4f), 2.2f);
            Fx.Particle(FxKind.Leaf, Around(ground, radius) + Vector3.up * (Me.Radius * 2f + 1.5f), new Vector3(Random.Range(-0.6f, 0.6f), -1f, Random.Range(-0.6f, 0.6f)), Random.value < 0.6f ? Moss : Root, Random.Range(0.15f, 0.3f), 2.2f);
            if (Random.value < 0.35f) Fx.Particle(FxKind.Crystal, Me.Center + Vector3.up * (Me.Radius + 0.8f) + Random.insideUnitSphere * 0.4f, Vector3.up * 0.8f, Palette.Gold, 0.15f, 0.7f);
            if (angry && Random.value < 0.4f) Fx.Particle(FxKind.Cloud, Around(ground, radius * 1.2f), Vector3.up * 0.3f, Faded.Alpha(0.35f), Random.Range(1.5f, 2.5f), 2f);
        }
    }
}
