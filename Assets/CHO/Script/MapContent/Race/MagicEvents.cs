using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    public class BoltEvent : RaceEvent
    {
        public override string Title => "번쩍!";

        public override IEnumerator Play(RaceStage stage)
        {
            var star = stage.Free[0];
            stage.Announce(Title, $"{star.Name}, 벼락을 맞고 납작해졌습니다", star);
            yield return new WaitForSeconds(0.5f);
            var bolt = stage.Bring(stage.bolt, star.transform.position);
            Fx.Flash(star.Center, Palette.Cream, 5f);
            Fx.Burst(star.Center, Palette.Gold, 20, 6f);
            Sfx.Play(Sound.Slam, 0.8f);
            star.Boost = 0f;
            star.Flat = 0.16f;
            yield return new WaitForSeconds(0.25f);
            Object.Destroy(bolt.gameObject);
            for (float t = 0f; t < 2.8f && !star.Cheering; t += Time.deltaTime) yield return null;
            Sfx.Play(Sound.Jump, 0.8f);
            yield return Ease.Tween(0.35f, t => star.Flat = Mathf.LerpUnclamped(0.16f, 1f, Ease.OutBack(t)));
            star.Flat = star.Boost = 1f;
        }
    }

    public class BubbleEvent : RaceEvent
    {
        const float Rise = 2.6f;

        public override string Title => "둥실둥실~";

        public override IEnumerator Play(RaceStage stage)
        {
            var star = Any(stage.Free);
            bool ahead = Random.value < 0.5f;
            var bubble = stage.Bring(stage.bubble, star.Center);
            stage.Announce(Title, ahead ? $"{star.Name}, 비눗방울을 타고 앞으로 떠갑니다" : $"{star.Name}, 비눗방울에 갇혀 뒤로 떠갑니다", star);
            Sfx.Play(Sound.Water, 0.6f);
            star.Boost = ahead ? 1.7f : -0.4f;
            float size = star.Height * 0.8f + 0.5f;
            for (float t = 0f; t < 3.2f && !star.Finished; t += Time.deltaTime)
            {
                star.Lift = Rise * Mathf.SmoothStep(0f, 1f, t / 0.8f) + Mathf.Sin(t * 3f) * 0.25f;
                star.Turn = Mathf.Sin(t * 2.2f) * 35f;
                bubble.position = star.Center;
                bubble.localScale = Vector3.one * (size * Ease.OutBack(Mathf.Clamp01(t / 0.4f)));
                yield return null;
            }
            Object.Destroy(bubble.gameObject);
            Fx.Burst(star.Center, Palette.Water, 24, 5f);
            Sfx.Play(Sound.Orb, 0.8f);
            star.Drop(star.Lift);
            star.Lift = star.Turn = 0f;
            star.Boost = 1f;
        }
    }

    public class GiantEvent : RaceEvent
    {
        const float Ahead = 5f, Size = 2.1f, SquashSeconds = 1.6f;

        public override string Title => "커졌다!";

        public override IEnumerator Play(RaceStage stage)
        {
            var star = Any(stage.Free, 2);
            float spot = star.Progress + Ahead;
            var mushroom = stage.Bring(stage.mushroom, stage.track.At(spot, star.Lane));
            stage.Announce("수상한 버섯", $"{star.Name} 앞에 버섯이 있습니다", star);
            while (star.Progress < spot - 1.2f) yield return null;
            Object.Destroy(mushroom.gameObject);
            Sfx.Play(Sound.Eat, 0.8f);
            stage.Announce(Title, $"{star.Name}, 옆 달팽이를 밟고 지나갑니다", star);
            Sfx.Play(Sound.LevelUp, 0.6f);
            star.Boost = 1.6f;
            var squashed = new Dictionary<Racer, float>();
            for (float t = 0f; t < 4f && !star.Finished; t += Time.deltaTime)
            {
                star.Scale = Mathf.LerpUnclamped(1f, Size, Ease.OutBack(Mathf.Clamp01(t / 0.4f)));
                foreach (var racer in stage.Free.Where(r => r != star && !squashed.ContainsKey(r) && Near(r, star)))
                {
                    squashed[racer] = 0f;
                    racer.Boost = 0.2f;
                    racer.Flat = 0.25f;
                    Fx.Dust(racer.transform.position, 8);
                    Sfx.Play(Sound.Slam, 0.5f);
                }
                foreach (var racer in squashed.Keys.ToList()) Recover(racer, squashed);
                yield return null;
            }
            star.Boost = 1f;
            Sfx.Play(Sound.Deny, 0.5f);
            yield return Ease.Tween(0.3f, t => star.Scale = Mathf.Lerp(Size, 1f, t));
            while (squashed.Values.Any(s => s < SquashSeconds))
            {
                foreach (var racer in squashed.Keys.ToList()) Recover(racer, squashed);
                yield return null;
            }
        }

        static bool Near(Racer racer, Racer star) => Mathf.Abs(racer.Progress - star.Progress) < 1.6f && Mathf.Abs(racer.Lane - star.Lane) < 0.17f;

        static void Recover(Racer racer, Dictionary<Racer, float> squashed)
        {
            if (squashed[racer] >= SquashSeconds) return;
            squashed[racer] += Time.deltaTime;
            if (squashed[racer] >= SquashSeconds) racer.Boost = racer.Flat = 1f;
        }
    }

    public class SwapEvent : RaceEvent
    {
        public override string Title => "뒤바뀜!";

        public override IEnumerator Play(RaceStage stage)
        {
            var free = stage.Free;
            Racer first = free[0], last = free[free.Count - 1];
            stage.Announce(Title, $"맨 앞 {first.Name}, 맨 뒤 {last.Name} 자리가 바뀝니다", first);
            Sfx.Play(Sound.Beam, 0.6f);
            first.Boost = last.Boost = 0f;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                foreach (var racer in new[] { first, last })
                {
                    racer.Scale = 1f - t / 0.9f * 0.9f;
                    racer.Turn = 900f * t;
                    if (Random.value < 0.3f) Fx.Swirl(racer.transform.position, 1.4f, 2f, t * 9f, Palette.Magic, true);
                }
                yield return null;
            }
            (first.Progress, last.Progress) = (last.Progress, first.Progress);
            Sfx.Play(Sound.Summon, 0.8f);
            foreach (var racer in new[] { first, last }) racer.Turn = 0f;
            stage.lens.Look(last);
            yield return Ease.Tween(0.35f, t => first.Scale = last.Scale = Ease.OutBack(t));
            first.Scale = last.Scale = first.Boost = last.Boost = 1f;
        }
    }

    public class GhostEvent : RaceEvent
    {
        public override string Title => "으악, 유령!";

        public override IEnumerator Play(RaceStage stage)
        {
            var star = Any(stage.Free, 1);
            var ghost = stage.Bring(stage.ghost, star.transform.position);
            stage.Announce(Title, $"{star.Name}, 무서워서 냅다 도망칩니다", star);
            Sfx.Play(Sound.Warning, 0.6f);
            star.Boost = 2.1f;
            for (float t = 0f; t < 3f && !star.Finished; t += Time.deltaTime)
            {
                star.Turn = Mathf.Sin(t * 40f) * 9f;
                var behind = -star.transform.forward;
                ghost.SetPositionAndRotation(star.transform.position + behind * (2.6f + Mathf.Sin(t * 5f) * 0.4f) + Vector3.up * (0.7f + Mathf.Sin(t * 4f) * 0.25f), Quaternion.LookRotation(-behind));
                ghost.localScale = Vector3.one * Ease.OutBack(Mathf.Clamp01(t / 0.3f));
                yield return null;
            }
            star.Turn = 0f;
            star.Boost = 1f;
            yield return Ease.Tween(0.3f, t => ghost.localScale = Vector3.one * (1f - t));
            Object.Destroy(ghost.gameObject);
        }
    }
}
