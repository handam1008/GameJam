using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// 바람 수호신 바람보스 (바람개비 언덕, 레벨 72)
    /// 1. 회오리 쏘기: 몸 둘레에 바람이 감기고 앞으로 줄이 그어진 뒤, 따라오는 회오리를 쏜다. 화나면 세 개.
    /// 2. 돌풍: 앞쪽 부채꼴로 바람이 빨려 들어오다가 한꺼번에 밀어낸다.
    /// 3. (화났을 때) 빨아들인 뒤 큰 회오리: 큰 원 안으로 끌어당기고, 가운데에서 큰 회오리가 솟는다.
    public class WindGuardian : BossBrain
    {
        protected override int Patterns => 2;
        protected override Color Tone => Palette.Wind;

        protected override IEnumerator Pattern(int index)
        {
            switch (index)
            {
                case 0: return Tornadoes();
                case 1: return Gust();
                default: return Vortex();
            }
        }

        IEnumerator Tornadoes()
        {
            var aim = FoeAt - Ground;
            Fx.WarnLine(Ground, aim, 16f, 2.6f, Tempo(0.9f), Palette.Danger);
            Sfx.Play(Sound.Wind, 0.7f);
            StartCoroutine(Coil(Tempo(0.9f)));
            yield return Charge(0.9f);
            int count = Angry ? 3 : 1;
            for (int i = 0; i < count; i++)
            {
                var way = Quaternion.Euler(0f, (i - (count - 1) * 0.5f) * 28f, 0f) * new Vector3(aim.x, 0f, aim.z).normalized;
                var zone = BossHazard.Open(Me, Ground + way * (Me.Radius + 1.5f), 2.2f, 5.5f, Power(0.55f), Element.Wind);
                zone.velocity = way * 5f;
                zone.follow = Foe;
                zone.speed = Angry ? 8.5f : 7.5f;
                zone.followTurn = 1.1f;
                zone.pull = 3.5f;
                zone.paint = Twister;
            }
            Fx.Ring(Ground, Palette.Wind, Me.Radius * 3f, 0.5f);
            Fx.Burst(Me.Center, Palette.Wind, 24, 10f);
            Sfx.Play(Sound.Wind, 1f);
            Feel.Shake(0.35f, Ground);
            Me.Pulse(2f);
            yield return new WaitForSeconds(0.4f);
        }

        IEnumerator Gust()
        {
            var forward = FoeAt - Ground;
            forward.y = 0f;
            forward.Normalize();
            float reach = 15f, width = 75f;
            Fx.WarnCone(Ground, forward, reach, width, Tempo(1.1f), Palette.Danger);
            Sfx.Play(Sound.Warning, 0.8f);
            float charge = Tempo(1.1f);
            for (float t = 0f; t < charge; t += Time.deltaTime)
            {
                Me.Pulse(Mathf.Lerp(0.4f, 1.8f, t / charge));
                if (Random.value < 50f * Time.deltaTime)
                {
                    var from = Ground + Quaternion.Euler(0f, Random.Range(-width, width) * 0.5f, 0f) * forward * reach + Vector3.up * Random.Range(0.3f, 3f);
                    Fx.Particle(FxKind.Streak, from, (Me.Center - from).normalized * 22f, Color.Lerp(Palette.Wind, Palette.Cream, Random.value * 0.6f), 0.2f, 0.6f);
                    if (Random.value < 0.4f) Fx.Particle(FxKind.Leaf, from, (Me.Center - from).normalized * 12f, Color.Lerp(Palette.Leaf, Palette.GrassTip, Random.value), 0.3f, 1f);
                }
                yield return null;
            }

            Sfx.Play(Sound.Wind, 1f, 0f, 0.8f);
            Feel.Shake(0.6f, Ground);
            Fx.Flash(Me.Center + forward * Me.Radius, Palette.Cream, 5f, 0.3f);
            var hurt = new System.Collections.Generic.HashSet<Combatant>();
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                for (int i = Combatant.All.Count - 1; i >= 0; i--)
                {
                    var c = Combatant.All[i];
                    if (c.Team != Team.Player || !c.Targetable) continue;
                    var to = c.transform.position - Ground;
                    to.y = 0f;
                    if (to.magnitude > reach || Vector3.Angle(forward, to) > width * 0.5f) continue;
                    c.Push(to, 11f);
                    if (hurt.Add(c)) c.TakeDamage(Power(0.8f), Element.Wind, Me);
                }
                for (int i = 0; i < 4; i++)
                {
                    var way = Quaternion.Euler(0f, Random.Range(-width, width) * 0.5f, 0f) * forward;
                    var from = Me.Center + way * Me.Radius + Vector3.up * Random.Range(-1f, 1.5f);
                    Fx.Particle(i % 2 == 0 ? FxKind.Streak : FxKind.Leaf, from, way * Random.Range(18f, 30f), Color.Lerp(Palette.Wind, Palette.Cream, Random.value * 0.6f), Random.Range(0.18f, 0.4f), 0.7f);
                }
                if (Random.value < 12f * Time.deltaTime)
                    Fx.Particle(FxKind.Swoosh, Ground + forward * Random.Range(2f, reach) + Vector3.up * Random.Range(0.5f, 2.5f), forward * 10f, Palette.Cream, Random.Range(2.5f, 4f), 0.35f);
                yield return null;
            }
        }

        IEnumerator Vortex()
        {
            float wide = 12f;
            Fx.Warn(Ground, wide, Tempo(1.6f), Palette.Danger);
            Sfx.Play(Sound.Roar, 0.8f);
            var draw = BossHazard.Open(Me, Ground, wide, Tempo(1.6f), 0f, Element.Wind);
            draw.pull = 6f;
            draw.paint = (center, radius) =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float angle = Random.value * Mathf.PI * 2f;
                    var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    var from = center + side * radius + Vector3.up * Random.Range(0.2f, 2f);
                    var inward = (-side * 14f + new Vector3(-side.z, 0f, side.x) * 9f);
                    Fx.Particle(i == 0 ? FxKind.Leaf : FxKind.Streak, from, inward, Color.Lerp(Palette.Wind, Palette.Cream, Random.value * 0.5f), Random.Range(0.2f, 0.35f), 0.8f);
                }
            };
            yield return Charge(1.6f);

            var storm = BossHazard.Open(Me, Ground, 5f, 3.5f, Power(1f), Element.Wind);
            storm.pull = -4f;
            storm.paint = (center, radius) => Twister(center, radius * 1.4f);
            Fx.Rage(Ground, 5f, Palette.Wind);
            Combatant.DamageArea(Ground, 5f, Power(1.2f), Element.Wind, Team.Player, Me);
            Sfx.Play(Sound.Wind, 1f, 0f, 0.7f);
            yield return new WaitForSeconds(1f);
        }

        /// 패턴을 모으는 동안 몸 둘레에 감기는 바람
        IEnumerator Coil(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float angle = t * 14f;
                for (int i = 0; i < 2; i++)
                {
                    float a = angle + i * Mathf.PI;
                    var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    var at = Ground + side * (Me.Radius + 0.8f) + Vector3.up * (t / seconds * 3f * Size);
                    Fx.Particle(FxKind.Streak, at, new Vector3(-side.z, 0.6f, side.x) * 9f, Color.Lerp(Palette.Wind, Palette.Cream, 0.3f), 0.18f, 0.35f);
                }
                yield return null;
            }
        }

        /// 회오리 한 기둥. 위로 갈수록 넓어지는 바람 고리와 도는 나뭇잎
        static void Twister(Vector3 center, float radius)
        {
            float rate = Time.deltaTime;
            if (Random.value < 28f * rate)
            {
                float h = Random.value;
                Fx.Particle(FxKind.Swoosh, center + Vector3.up * (h * 6f + 0.2f), Vector3.up * 1.5f, Color.Lerp(Palette.Wind, Palette.Cream, Random.value * 0.7f), Mathf.Lerp(1.4f, radius * 2.2f, h), 0.32f);
            }
            if (Random.value < 30f * rate)
            {
                float angle = Random.value * Mathf.PI * 2f, r = Random.Range(0.4f, 1f) * radius;
                var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Fx.Particle(FxKind.Leaf, center + side * r + Vector3.up * Random.Range(0.3f, 4f), new Vector3(-side.z, 1.2f, side.x) * 8f, Color.Lerp(Palette.Leaf, Palette.GrassTip, Random.value), Random.Range(0.2f, 0.4f), 0.8f);
            }
            if (Random.value < 8f * rate) Fx.Particle(FxKind.Puff, center + Vector3.up * 0.3f, Random.insideUnitSphere * 2f, Palette.Path, Random.Range(0.6f, 1f), 0.5f);
        }

        protected override void Ambient(Vector3 ground, float radius, bool angry)
        {
            int count = angry ? 4 : 2;
            for (int i = 0; i < count; i++)
            {
                var top = Around(ground, radius * 1.5f) + Vector3.up * Random.Range(3f, 6f) * Size * 0.4f;
                Fx.Particle(FxKind.Leaf, top, new Vector3(Random.Range(-2f, 2f), -1.5f, Random.Range(-2f, 2f)), Color.Lerp(Palette.Wind, Palette.GrassTip, Random.value), Random.Range(0.2f, 0.35f), 2.2f);
            }
            float angle = Time.time * 3f;
            var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Fx.Particle(FxKind.Streak, ground + side * radius + Vector3.up * 0.4f, new Vector3(-side.z, 1.5f, side.x) * 7f, Palette.Cream.Alpha(0.8f), 0.14f, 0.5f);
            if (angry) Fx.Particle(FxKind.Swoosh, ground + Vector3.up * Random.Range(0.5f, 2f) * Size, Vector3.up * 2f, Palette.Wind, radius * 1.6f, 0.3f);
        }
    }
}
