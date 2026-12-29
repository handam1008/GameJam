using System.Collections;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    public class MoleEvent : RaceEvent
    {
        public override string Title => "쑥!";

        public override IEnumerator Play(RaceStage stage)
        {
            var star = Any(stage.Free);
            var hole = star.transform.position;
            stage.Announce(Title, $"{star.Name}, 두더지 굴에 빠졌습니다", star);
            Sfx.Play(Sound.Earth, 0.7f);
            star.Boost = 0f;
            Fx.Dust(hole, 12);
            yield return Ease.Tween(0.5f, t =>
            {
                star.Scale = 1f - t * 0.95f;
                star.Turn = 540f * t;
            });
            yield return new WaitForSeconds(0.7f);

            float from = star.Progress;
            star.Progress = stage.Within(from + (Random.value < 0.6f ? Random.Range(8f, 18f) : Random.Range(-14f, -6f)));
            bool lucky = star.Progress > from;
            star.Turn = 0f;
            var exit = stage.track.At(star.Progress, star.Lane);
            var mole = stage.Bring(stage.mole, exit + star.transform.forward * -1.6f);
            mole.rotation = stage.track.Facing(star.Progress, star.Lane) * Quaternion.Euler(0f, -90f, 0f);
            stage.lens.Look(star);
            Fx.Dust(exit, 14);
            Sfx.Play(Sound.Jump, 0.8f);
            stage.Announce("뿅!", lucky ? $"{star.Name}, 굴이 앞쪽으로 이어졌습니다" : $"{star.Name}, 굴이 뒤쪽으로 이어졌습니다", null);
            yield return Ease.Tween(0.6f, t =>
            {
                star.Scale = Mathf.Lerp(0.05f, 1f, t * 2f);
                star.Lift = Mathf.Sin(t * Mathf.PI) * 2.5f;
                mole.localScale = Vector3.one * Ease.OutBack(t);
            });
            star.Lift = 0f;
            star.Scale = star.Boost = 1f;
            yield return new WaitForSeconds(0.8f);
            yield return Ease.Tween(0.25f, t => mole.localScale = Vector3.one * (1f - t));
            Object.Destroy(mole.gameObject);
        }
    }

    public class SaltEvent : RaceEvent
    {
        const float Ahead = 5f, Seconds = 1.9f;

        public override string Title => "소금이다!";

        public override IEnumerator Play(RaceStage stage)
        {
            var front = stage.Free.Take(3).ToList();
            var spots = front.Select(r => r.Progress + Ahead).ToArray();
            var burning = new float[front.Count];
            for (int i = 0; i < front.Count; i++) Fx.Puddle(stage.track.At(spots[i], front[i].Lane), 1.5f, Color.white, Palette.Cream, 5f);
            stage.Announce(Title, "앞서가던 달팽이들이 소금 길을 만났습니다", front[0]);
            Sfx.Play(Sound.Warning, 0.5f);
            while (burning.Any(b => b < Seconds))
            {
                for (int i = 0; i < front.Count; i++)
                {
                    var racer = front[i];
                    if (burning[i] >= Seconds || racer.Progress < spots[i] - 1f) continue;
                    if (burning[i] == 0f)
                    {
                        Fx.WorldText(racer.Top, "따가워!", Palette.Danger, 0.13f);
                        Sfx.Play(Sound.Dodge, 0.6f);
                    }
                    burning[i] = racer.Cheering ? Seconds : burning[i] + Time.deltaTime;
                    bool done = burning[i] >= Seconds;
                    racer.Boost = done ? 1f : 0.35f;
                    racer.Scale = done ? 1f : 0.7f;
                    racer.Turn = done ? 0f : Mathf.Sin(Time.time * 45f) * 12f;
                }
                yield return null;
            }
        }
    }

    public class CannonEvent : RaceEvent
    {
        const float Ahead = 7f, MissChance = 0.3f, MuzzleHeight = 1.9f;

        public override string Title => "대포 발사!";

        public override IEnumerator Play(RaceStage stage)
        {
            var star = Any(stage.Free, 1);
            float spot = star.Progress + Ahead;
            var cannon = stage.Bring(stage.cannon, stage.track.At(spot, star.Lane));
            cannon.rotation = stage.track.Facing(spot, star.Lane);
            stage.Announce("웬 대포?", $"{star.Name}, 대포 속으로 들어갑니다", star);
            while (star.Progress < spot - 1.6f) yield return null;

            star.Boost = 0f;
            var muzzle = cannon.position + Vector3.up * MuzzleHeight + cannon.forward;
            var entry = star.transform.position;
            yield return Ease.Tween(0.4f, t =>
            {
                star.Held = Vector3.Lerp(entry, muzzle, t) + Vector3.up * Mathf.Sin(t * Mathf.PI);
                star.Scale = 1f - t * 0.7f;
            });
            Sfx.Play(Sound.Warning, 0.6f);
            yield return Ease.Tween(0.6f, t => cannon.localScale = new Vector3(1f + t * 0.15f, 1f - t * 0.12f, 1f + t * 0.15f));
            cannon.localScale = Vector3.one;
            Fx.Burst(muzzle, Palette.Fire, 26, 8f);
            Fx.Dust(muzzle, 10);
            Sfx.Play(Sound.Slam, 0.9f);

            bool missed = Random.value < MissChance;
            var up = cannon.forward * 22f + Vector3.up * 30f;
            float goal = stage.Within(star.Progress + Random.Range(14f, 24f));
            var landing = stage.track.At(goal, star.Lane);
            stage.Announce(Title, missed ? $"{star.Name}, 너무 세게 날아갑니다" : $"{star.Name}, 앞으로 날아갑니다", null);
            yield return Ease.Tween(1.4f, t =>
            {
                star.Scale = Mathf.Lerp(0.3f, 1f, t * 4f) * (missed ? 1f - t * 0.8f : 1f);
                star.Roll = 1080f * t;
                star.Held = missed ? muzzle + up * t : Vector3.Lerp(muzzle, landing, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 6f;
            });
            if (missed)
            {
                Fx.Flash(star.Center, Palette.Gold, 6f, 0.4f);
                star.Retire();
                Sfx.Play(Sound.Orb, 0.9f);
                stage.Announce("반짝!", $"{star.Name}, 하늘의 별이 되어 탈락했습니다", null);
            }
            else
            {
                star.Progress = goal;
                star.Held = null;
                star.Roll = 0f;
                star.Scale = star.Boost = 1f;
                Fx.Dust(landing, 12);
            }
            yield return Ease.Tween(0.3f, t => cannon.localScale = Vector3.one * (1f - t));
            Object.Destroy(cannon.gameObject);
        }
    }
}
