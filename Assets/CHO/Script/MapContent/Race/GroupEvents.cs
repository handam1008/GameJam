using System.Collections;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    public class RainEvent : RaceEvent
    {
        public override string Title => "소나기!";

        public override IEnumerator Play(RaceStage stage)
        {
            stage.Announce(Title, "물 달팽이는 신나고 불 달팽이는 시무룩합니다", null);
            Sfx.Play(Sound.Water, 0.7f);
            stage.rain.Play();
            foreach (var racer in stage.Racers)
                racer.Boost = racer.Element == Element.Water ? 1.5f : racer.Element == Element.Fire ? 0.6f : 1f;
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                stage.rain.transform.position = Camera.main.transform.position + Camera.main.transform.forward * 12f + Vector3.up * 7f;
                yield return null;
            }
            stage.rain.Stop();
            foreach (var racer in stage.Racers) racer.Boost = 1f;
        }
    }

    public class GustEvent : RaceEvent
    {
        public override string Title => "돌풍!";

        public override IEnumerator Play(RaceStage stage)
        {
            var pushed = Enumerable.Reverse(stage.Free).Take(3).ToList();
            stage.Announce(Title, "뒤처진 달팽이들이 바람을 타고 따라붙습니다", pushed[pushed.Count / 2]);
            Sfx.Play(Sound.Wind, 0.8f);
            foreach (var racer in pushed) racer.Boost = 1.9f;
            for (float t = 0f; t < 3.5f; t += Time.deltaTime)
            {
                foreach (var racer in pushed)
                    Fx.Trail(racer.Center - racer.transform.forward * 1.5f + Random.insideUnitSphere, Color.Lerp(Palette.Wind, Palette.Cream, Random.value), 0.4f);
                yield return null;
            }
            foreach (var racer in pushed) racer.Boost = 1f;
        }
    }

    public class LettuceEvent : RaceEvent
    {
        const float Ahead = 5f, Meal = 2.6f;

        public override string Title => "상추다!";

        public override IEnumerator Play(RaceStage stage)
        {
            var eaters = stage.Free.OrderBy(_ => Random.value).Take(3).ToList();
            var spots = eaters.Select(r => r.Progress + Ahead).ToArray();
            var leaves = eaters.Select((r, i) => stage.Bring(stage.lettuce, stage.track.At(spots[i], r.Lane))).ToArray();
            var eaten = new float[eaters.Count];
            stage.Announce(Title, "먹보들이 길에 떨어진 상추를 봤습니다", eaters[0]);
            Sfx.Play(Sound.Orb, 0.8f);
            while (eaten.Any(e => e < Meal))
            {
                for (int i = 0; i < eaters.Count; i++)
                {
                    var racer = eaters[i];
                    if (eaten[i] >= Meal || racer.Progress < spots[i] - 1.4f) continue;
                    if (eaten[i] == 0f) Sfx.Play(Sound.Eat, 0.6f);
                    eaten[i] = racer.Cheering ? Meal : eaten[i] + Time.deltaTime;
                    bool done = eaten[i] >= Meal;
                    racer.Boost = done ? 1f : 0f;
                    racer.Flat = done ? 1f : 1f + Mathf.Sin(Time.time * 16f) * 0.08f;
                    leaves[i].localScale = Vector3.one * (1f - Mathf.Clamp01(eaten[i] / Meal));
                }
                yield return null;
            }
        }
    }

    public class LoveEvent : RaceEvent
    {
        const float Seconds = 3.2f;

        public override string Title => "첫눈에 반했다!";

        public override IEnumerator Play(RaceStage stage)
        {
            var free = stage.Free;
            int i = Random.Range(0, free.Count - 1);
            Racer one = free[i], other = free[i + 1];
            stage.Announce(Title, $"{one.Name}, {other.Name} 눈이 마주쳤습니다", one);
            Sfx.Play(Sound.Birth, 0.7f);
            float side = one.Lane < other.Lane ? 90f : -90f, beat = 0f;
            one.Boost = other.Boost = 0f;
            for (float t = 0f; t < Seconds && !one.Cheering && !other.Cheering; t += Time.deltaTime)
            {
                one.Turn = Mathf.MoveTowards(one.Turn, side, 400f * Time.deltaTime);
                other.Turn = Mathf.MoveTowards(other.Turn, -side, 400f * Time.deltaTime);
                if ((beat -= Time.deltaTime) <= 0f)
                {
                    beat = 0.45f;
                    Fx.WorldText(one.Top, "♥", Palette.Danger, 0.2f);
                    Fx.WorldText(other.Top, "♥", Palette.Danger, 0.2f);
                }
                yield return null;
            }
            one.Turn = other.Turn = 0f;
            one.Boost = other.Boost = 1f;
        }
    }

    public class DanceEvent : RaceEvent
    {
        const float Seconds = 3f;

        public override string Title => "댄스 타임!";

        public override IEnumerator Play(RaceStage stage)
        {
            var dancers = stage.Free;
            var deaf = Any(dancers, 1);
            dancers.Remove(deaf);
            stage.Announce(Title, $"모두 춤추는데 {deaf.Name}만 그냥 달립니다", dancers[0]);
            Sfx.Play(Sound.Fanfare, 0.6f);
            float note = 0f;
            for (float t = 0f; t < Seconds; t += Time.deltaTime)
            {
                foreach (var racer in dancers)
                {
                    bool dancing = !racer.Cheering;
                    racer.Boost = dancing ? 0f : 1f;
                    racer.Turn = dancing ? Mathf.Sin(t * 9f) * 50f : 0f;
                    racer.Flat = dancing ? 1f + Mathf.Sin(t * 18f) * 0.15f : 1f;
                    racer.Lift = dancing ? Mathf.Abs(Mathf.Sin(t * 9f)) * 0.5f : 0f;
                }
                if ((note -= Time.deltaTime) <= 0f)
                {
                    note = 0.25f;
                    Fx.WorldText(Any(dancers).Top, Random.value < 0.5f ? "♪" : "♬", Palette.Gold, 0.18f);
                }
                yield return null;
            }
            foreach (var racer in dancers)
            {
                racer.Boost = racer.Flat = 1f;
                racer.Turn = racer.Lift = 0f;
            }
        }
    }
}
