using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// 안개 늪 버섯달팽이 우두머리 (레벨 62). 거목 숲 갓지기 버섯달팽이도 같은 패턴을 쓴다.
    /// 1. 포자 구름: 원 세 개가 깔린 뒤 포자 덩이가 날아와 5초짜리 독구름이 된다. 안에 있으면 느려지고 독이 든다.
    /// 2. 독버섯 심기: 플레이어 둘레에 버섯이 돋아 3초 뒤 터진다. 버섯에서 멀어진다.
    /// 3. (화났을 때) 포자 폭발: 보스 둘레 큰 원이 1.5초 깔린 뒤 한꺼번에 터지고 독구름 네 개가 남는다.
    public class MushroomChief : BossBrain
    {
        static readonly Color Spore = new Color(0.72f, 0.5f, 0.95f);
        static readonly Color Toxic = new Color(0.55f, 0.9f, 0.35f);

        protected override int Patterns => 2;
        protected override Color Tone => Spore;

        protected override IEnumerator Pattern(int index)
        {
            switch (index)
            {
                case 0: return Clouds();
                case 1: return Plant();
                default: return Nova();
            }
        }

        static Color Mix => Random.value < 0.5f ? Spore : Toxic;

        IEnumerator Clouds()
        {
            var foe = FoeIn(1.5f);
            var spots = new[] { foe, Around(foe, 5f), Around(foe, 5f) };
            foreach (var s in spots) Fx.Warn(s, 3f, Tempo(0.9f), Palette.Danger);
            Sfx.Play(Sound.Warning, 0.6f);
            yield return Charge(0.9f);
            Me.Pulse(2f);
            Sfx.Play(Sound.Summon, 0.8f, 0.1f, 0.7f);
            for (int i = 0; i < 20; i++)
                Fx.Particle(FxKind.Puff, Me.Center + Vector3.up * Me.Radius, Random.insideUnitSphere * 3f + Vector3.up * 5f, Mix, Random.Range(0.5f, 0.9f), 1f);
            foreach (var s in spots) StartCoroutine(Lob(s));
            yield return new WaitForSeconds(0.8f);
        }

        IEnumerator Lob(Vector3 at)
        {
            at.y = WorldLayout.Height(at.x, at.z);
            var from = Me.Center + Vector3.up * Me.Radius;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float k = t / 0.6f;
                var p = Vector3.Lerp(from, at, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 6f;
                Fx.Particle(FxKind.Blob, p, Vector3.zero, Spore, 0.9f, 0.1f);
                Fx.Particle(FxKind.Puff, p, Random.insideUnitSphere, Toxic, 0.5f, 0.5f);
                yield return null;
            }
            Fx.Burst(at + Vector3.up * 0.4f, Spore, 18, 4f);
            Cloud(at, 3f, 5f);
        }

        void Cloud(Vector3 at, float radius, float seconds)
        {
            var cloud = BossHazard.Open(Me, at, radius, seconds, Power(0.3f), Element.Grass);
            cloud.slowSeconds = 0.6f;
            cloud.paint = (center, r) =>
            {
                if (Random.value < 0.7f) Fx.Particle(FxKind.Cloud, Around(center, r * 0.8f) + Vector3.up * Random.Range(0.2f, 1.2f), Vector3.up * 0.4f, Mix.Alpha(0.55f), Random.Range(1f, 1.8f), 1.2f);
                if (Random.value < 0.4f) Fx.Particle(FxKind.Puff, Around(center, r), Vector3.up * Random.Range(0.5f, 1.2f), Mix, Random.Range(0.15f, 0.3f), 1f);
            };
        }

        IEnumerator Plant()
        {
            int count = Angry ? 5 : 3;
            Sfx.Play(Sound.Birth, 0.8f);
            for (int i = 0; i < count; i++)
            {
                var at = i == 0 ? FoeIn(1.4f) : Around(FoeAt, 6f);
                at.y = WorldLayout.Height(at.x, at.z);
                StartCoroutine(Mushroom(at, Tempo(1.6f)));
                yield return new WaitForSeconds(Tempo(0.25f));
            }
            yield return new WaitForSeconds(Tempo(1.2f));
        }

        IEnumerator Mushroom(Vector3 at, float fuse)
        {
            const float radius = 2.6f;
            Fx.Warn(at, radius, fuse, Palette.Danger);
            float blink = 0f;
            for (float t = 0f; t < fuse; t += Time.deltaTime)
            {
                float k = t / fuse;
                Fx.Particle(FxKind.Blob, at + Vector3.up * (0.4f + k * 0.5f), Vector3.zero, Color.Lerp(Toxic, Palette.Danger, k * k), 0.6f + k * 0.9f, 0.06f);
                Fx.Particle(FxKind.Blob, at + Vector3.up * 0.2f, Vector3.zero, Palette.Cream, 0.3f + k * 0.2f, 0.06f);
                if ((blink -= Time.deltaTime) <= 0f)
                {
                    blink = Mathf.Lerp(0.6f, 0.12f, k);
                    Fx.Ring(at, Toxic, radius * (0.5f + k * 0.5f), 0.2f);
                }
                yield return null;
            }
            Fx.Flash(at + Vector3.up, Toxic, 4f, 0.25f);
            Fx.Ring(at, Spore, radius * 1.5f, 0.4f);
            for (int i = 0; i < 26; i++)
            {
                var v = Random.onUnitSphere * 5f;
                Fx.Particle(i % 2 == 0 ? FxKind.Puff : FxKind.Chip, at + Vector3.up * 0.6f, new Vector3(v.x, Mathf.Abs(v.y) + 3f, v.z), Mix, Random.Range(0.3f, 0.7f), 0.9f);
            }
            Sfx.Play(Sound.Slam, 0.6f, 0.1f, 1.3f);
            Feel.Shake(0.25f, at);
            Combatant.DamageArea(at, radius, Power(1f), Element.Grass, Team.Player, Me);
        }

        IEnumerator Nova()
        {
            const float radius = 9f;
            Fx.Warn(Ground, radius, Tempo(1.5f), Palette.Danger);
            Fx.WorldText(Me.Center + Vector3.up * (Me.Radius + 1.2f), "포자가 터진다! 원 밖으로", Spore, 0.18f);
            Sfx.Play(Sound.Warning, 0.9f);
            for (float t = 0f; t < Tempo(1.5f); t += Time.deltaTime)
            {
                Me.Pulse(Mathf.Lerp(0.5f, 2f, t / Tempo(1.5f)));
                var from = Around(Ground, radius);
                Fx.Particle(FxKind.Puff, from + Vector3.up * 0.5f, (Ground - from) * 1.2f + Vector3.up, Mix, 0.35f, 0.7f);
                yield return null;
            }
            Fx.Rage(Ground, radius * 0.6f, Spore);
            for (int i = 0; i < 40; i++)
            {
                float a = i / 40f * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Fx.Particle(FxKind.Cloud, Ground + dir * 1.5f + Vector3.up, dir * 12f + Vector3.up * 2f, Mix.Alpha(0.7f), 1.4f, 0.8f);
            }
            Sfx.Play(Sound.Slam);
            Combatant.DamageArea(Ground, radius, Power(1.3f), Element.Grass, Team.Player, Me);
            for (int i = Combatant.All.Count - 1; i >= 0; i--)
            {
                var c = Combatant.All[i];
                if (c.Team == Team.Player && c.Targetable && (c.transform.position - Ground).sqrMagnitude < radius * radius) c.Slow(2f);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) / 4f * Mathf.PI * 2f;
                var at = Ground + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * 0.6f;
                at.y = WorldLayout.Height(at.x, at.z);
                Cloud(at, 2.5f, 4f);
            }
            yield return new WaitForSeconds(0.6f);
        }

        protected override void Ambient(Vector3 ground, float radius, bool angry)
        {
            int count = angry ? 4 : 2;
            for (int i = 0; i < count; i++)
                Fx.Particle(FxKind.Puff, Around(ground, radius) + Vector3.up * Random.Range(0.3f, 2.5f), new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.2f, 0.6f), Random.Range(-0.4f, 0.4f)), Mix, Random.Range(0.12f, 0.25f), 2.4f);
            if (Random.value < 0.4f) Fx.Particle(FxKind.Puff, Me.Center + Vector3.up * Me.Radius * 1.3f, Vector3.up * 0.8f + Random.insideUnitSphere * 0.5f, Spore.Alpha(0.7f), Random.Range(0.4f, 0.7f), 1.5f);
            if (Random.value < 0.15f) Fx.Particle(FxKind.Cloud, Around(ground, radius * 1.3f), Vector3.up * 0.2f, Toxic.Alpha(0.35f), Random.Range(1.5f, 2.5f), 2.5f);
        }
    }
}
