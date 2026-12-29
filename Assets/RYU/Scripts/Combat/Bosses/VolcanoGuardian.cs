using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 불 수호신 화산달팽이 (잿불 분지, 레벨 82). 용암 우두머리 화산달팽이도 같은 패턴을 쓴다.
    /// 1. 운석 비: 그림자가 깔린 자리에 불덩이가 떨어지고 잠깐 용암이 남는다.
    /// 2. 용암 뿜기: 플레이어와 양옆에 원이 깔리고 용암 덩이가 날아와 웅덩이가 된다.
    /// 3. (화났을 때) 불꽃 파동: 보스에서 불 고리가 퍼져 나간다. 점프해서 넘어야 한다.
    public class VolcanoGuardian : BossBrain
    {
        static readonly Color Lava = new Color(1f, 0.42f, 0.12f);
        static readonly Color Ash = new Color(0.32f, 0.29f, 0.3f);

        protected override int Patterns => 2;
        protected override Color Tone => Palette.Fire;

        protected override IEnumerator Pattern(int index)
        {
            switch (index)
            {
                case 0: return Meteors();
                case 1: return Spit();
                default: return Waves();
            }
        }

        IEnumerator Meteors()
        {
            int count = Angry ? 10 : 6;
            Sfx.Play(Sound.Roar, 0.6f, 0.1f, 1.3f);
            yield return Charge(0.6f);
            for (int i = 0; i < 12; i++)
            {
                var v = Random.insideUnitSphere * 2f;
                Fx.Particle(FxKind.Flame, Me.Center + Vector3.up * Me.Radius, new Vector3(v.x, Random.Range(10f, 16f), v.z), Lava, Random.Range(0.6f, 1f), 0.8f);
            }
            for (int i = 0; i < count; i++)
            {
                var at = i == 0 ? FoeAt : Around(FoeAt, 7f);
                at.y = WorldLayout.Height(at.x, at.z);
                StartCoroutine(Meteor(at, Tempo(1.2f)));
                yield return new WaitForSeconds(Tempo(0.22f));
            }
            yield return new WaitForSeconds(Tempo(1.3f));
        }

        IEnumerator Meteor(Vector3 at, float warn)
        {
            const float radius = 2.5f;
            Fx.Shadow(at, radius, warn);
            Fx.Circle(at, Palette.Fire.Alpha(0.35f), radius, warn);
            yield return new WaitForSeconds(warn - 0.45f);
            var sky = at + new Vector3(Random.Range(-4f, 4f), 22f, Random.Range(-4f, 4f));
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                var p = Vector3.Lerp(sky, at, t / 0.45f);
                Fx.Particle(FxKind.Flame, p, Vector3.up * 2f, Lava, 1.3f, 0.35f);
                Fx.Particle(FxKind.Puff, p + Random.insideUnitSphere * 0.4f, Vector3.up, Ash, 0.9f, 0.7f);
                if (Random.value < 0.5f) Fx.Particle(FxKind.Streak, p, (at - sky).normalized * 6f, Palette.Sun, 0.5f, 0.2f);
                yield return null;
            }
            Fx.Skill(Element.Fire, at, radius);
            Fx.Flash(at + Vector3.up * 0.5f, Palette.Sun, radius * 2.2f);
            Fx.Ring(at, Lava, radius * 1.6f, 0.45f);
            for (int i = 0; i < 10; i++)
            {
                var v = Random.onUnitSphere * 4f;
                Fx.Particle(i % 2 == 0 ? FxKind.Rock : FxKind.Flame, at + Vector3.up * 0.3f, new Vector3(v.x, Random.Range(5f, 9f), v.z), i % 2 == 0 ? Palette.StoneDark : Lava, Random.Range(0.25f, 0.6f), 0.9f);
            }
            Sfx.Play(Sound.Fire, 0.7f);
            Feel.Shake(0.35f, at);
            Combatant.DamageArea(at, radius, Power(1f), Element.Fire, Team.Player, Me);
            Pool(at, 1.6f, 2.5f, 0.25f);
        }

        IEnumerator Spit()
        {
            var foe = FoeAt;
            var way = foe - Ground;
            way.y = 0f;
            var side = Vector3.Cross(Vector3.up, way.normalized) * 5f;
            var spots = new List<Vector3> { foe, foe + side, foe - side };
            if (Angry) { spots.Add(foe + way.normalized * 5f); spots.Add(foe - way.normalized * 4f); }
            foreach (var s in spots) Fx.Warn(s, 3f, Tempo(1.1f), Palette.Fire);
            Sfx.Play(Sound.Warning, 0.7f);
            yield return Charge(1.1f);
            Me.Pulse(2.2f);
            Sfx.Play(Sound.Fire, 1f, 0.1f, 0.8f);
            Fx.Burst(Me.Center + Vector3.up * Me.Radius, Lava, 30, 9f);
            for (int i = 0; i < spots.Count; i++) StartCoroutine(Blob(spots[i], 0.55f));
            yield return new WaitForSeconds(0.9f);
        }

        IEnumerator Blob(Vector3 at, float seconds)
        {
            at.y = WorldLayout.Height(at.x, at.z);
            var from = Me.Center + Vector3.up * Me.Radius;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                var p = Vector3.Lerp(from, at, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 7f;
                Fx.Particle(FxKind.Blob, p, Vector3.zero, Lava, 1.1f, 0.12f);
                Fx.Particle(FxKind.Flame, p, Random.insideUnitSphere, Palette.Fire, 0.7f, 0.4f);
                yield return null;
            }
            Fx.Burst(at + Vector3.up * 0.3f, Lava, 20, 6f);
            Fx.Ring(at, Palette.Fire, 3.5f, 0.4f);
            Combatant.DamageArea(at, 3f, Power(0.9f), Element.Fire, Team.Player, Me);
            Feel.Shake(0.25f, at);
            Pool(at, 3f, Angry ? 5f : 4f, 0.45f);
        }

        /// 용암 웅덩이: 밟고 있으면 계속 탄다.
        void Pool(Vector3 at, float radius, float seconds, float dps)
        {
            Fx.Puddle(at, radius, Lava.Alpha(0.85f), Palette.Sun, seconds);
            var pool = BossHazard.Open(Me, at, radius, seconds, Power(dps), Element.Fire);
            pool.slowSeconds = 0.3f;
            pool.paint = (center, r) =>
            {
                if (Random.value < 0.6f) Fx.Particle(FxKind.Flame, Around(center, r * 0.9f) + Vector3.up * 0.1f, Vector3.up * Random.Range(1.5f, 3f), Random.value < 0.5f ? Lava : Palette.Sun, Random.Range(0.3f, 0.6f), 0.6f);
                if (Random.value < 0.15f) Fx.Particle(FxKind.Blob, Around(center, r * 0.7f), Vector3.up * 2f, Lava, 0.35f, 0.35f);
            };
        }

        IEnumerator Waves()
        {
            Fx.Warn(Ground, Me.Radius + 3f, Tempo(1.2f), Palette.Fire);
            Fx.WorldText(Me.Center + Vector3.up * (Me.Radius + 1.2f), "점프!", Palette.Sun, 0.2f);
            Sfx.Play(Sound.Warning, 0.9f);
            yield return Charge(1.2f);
            for (int w = 0; w < 2; w++)
            {
                StartCoroutine(Wave(Ground, 18f, Tempo(1.6f)));
                Me.Pulse(2.5f);
                Sfx.Play(Sound.Slam);
                Feel.Shake(0.5f, Ground);
                yield return new WaitForSeconds(Tempo(0.9f));
            }
            yield return new WaitForSeconds(Tempo(1f));
        }

        /// 퍼져 나가는 불 고리. 땅에 서 있는 것만 맞는다.
        IEnumerator Wave(Vector3 center, float reach, float seconds)
        {
            var hit = new HashSet<Combatant>();
            float start = Me.Radius + 1f, step = 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float r = Mathf.Lerp(start, reach, t / seconds);
                if ((step -= Time.deltaTime) <= 0f)
                {
                    step = 0.05f;
                    int n = Mathf.Clamp((int)(r * 2.5f), 12, 40);
                    for (int i = 0; i < n; i++)
                    {
                        float a = (i + Random.value) / n * Mathf.PI * 2f;
                        var p = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                        p.y = WorldLayout.Height(p.x, p.z) + 0.2f;
                        Fx.Particle(FxKind.Flame, p, Vector3.up * 2.5f, i % 3 == 0 ? Palette.Sun : Lava, 0.7f, 0.3f);
                    }
                }
                for (int i = Combatant.All.Count - 1; i >= 0; i--)
                {
                    var c = Combatant.All[i];
                    if (c.Team != Team.Player || !c.Targetable || hit.Contains(c)) continue;
                    if (c is PlayerController player && !player.Grounded) continue;
                    var to = c.transform.position - center;
                    to.y = 0f;
                    if (Mathf.Abs(to.magnitude - r) > 0.9f + c.Radius) continue;
                    hit.Add(c);
                    c.TakeDamage(Power(1.2f), Element.Fire, Me);
                    c.Push(to.normalized, 6f);
                    Fx.Burst(c.Center, Lava, 12, 5f);
                }
                yield return null;
            }
        }

        protected override void Ambient(Vector3 ground, float radius, bool angry)
        {
            int embers = angry ? 4 : 2;
            for (int i = 0; i < embers; i++)
                Fx.Particle(FxKind.Flame, Around(ground, radius) + Vector3.up * Random.Range(0.2f, 1.5f), new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(2f, 4f), Random.Range(-0.5f, 0.5f)), Random.value < 0.4f ? Palette.Sun : Lava, Random.Range(0.15f, 0.3f), 1.4f);
            Fx.Particle(FxKind.Puff, Around(ground, radius * 1.2f) + Vector3.up * (Me.Radius * 2.5f + 2f), new Vector3(Random.Range(-0.5f, 0.5f), -0.8f, Random.Range(-0.5f, 0.5f)), Ash, Random.Range(0.3f, 0.6f), 2.5f);
            if (Random.value < 0.35f) Fx.Particle(FxKind.Cloud, Me.Center + Vector3.up * Me.Radius * 1.4f, Vector3.up * 1.5f, Ash.Alpha(0.6f), Random.Range(1f, 1.6f), 1.8f);
            if (angry && Random.value < 0.25f) Fx.Particle(FxKind.Blob, Me.Center + Vector3.up * Me.Radius, new Vector3(Random.Range(-3f, 3f), 8f, Random.Range(-3f, 3f)), Lava, 0.4f, 1f);
        }
    }
}
