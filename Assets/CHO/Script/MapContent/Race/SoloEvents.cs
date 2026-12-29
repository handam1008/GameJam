using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    public class BoosterEvent : RaceEvent
    {
        public override string Title => "부스터!";

        public override IEnumerator Play(RaceStage stage)
        {
            var star = Any(stage.Free, 1);
            stage.Announce(Title, $"{star.Name}, 불꽃을 뿜으며 튀어 나갑니다", star);
            Sfx.Play(Sound.Fire, 0.8f);
            star.Boost = 2.5f;
            for (float t = 0f; t < 3f && !star.Finished; t += Time.deltaTime)
            {
                Fx.Trail(star.Center - star.transform.forward * 1.2f, Color.Lerp(Palette.Fire, Palette.Gold, Random.value), Random.Range(0.4f, 0.9f));
                yield return null;
            }
            star.Boost = 1f;
        }
    }

    public class NapEvent : RaceEvent
    {
        public override string Title => "쿨쿨...";

        public override IEnumerator Play(RaceStage stage)
        {
            var star = stage.Free[0];
            stage.Announce(Title, $"{star.Name}, 앞서다가 그만 잠들었습니다", star);
            Sfx.Play(Sound.Faint, 0.6f);
            star.Boost = 0f;
            float snore = 0f;
            for (float t = 0f; t < 4f && !star.Cheering; t += Time.deltaTime)
            {
                star.Flat = Mathf.Lerp(star.Flat, 0.72f + Mathf.Sin(t * 4f) * 0.05f, 6f * Time.deltaTime);
                if ((snore -= Time.deltaTime) <= 0f)
                {
                    snore = 0.8f;
                    Fx.WorldText(star.Top, "Z", Palette.Cream, 0.16f);
                }
                yield return null;
            }
            star.Flat = star.Boost = 1f;
            Fx.WorldText(star.Top, "!", Palette.Gold, 0.2f);
        }
    }

    public class SlipEvent : RaceEvent
    {
        const float Seconds = 2.2f;

        public override string Title => "미끌!";

        public override IEnumerator Play(RaceStage stage)
        {
            var star = Any(stage.Free, 1);
            Fx.Puddle(stage.track.At(star.Progress + 2f, star.Lane), 1.6f, Palette.Slime, Palette.Cream, 4f);
            stage.Announce(Title, $"{star.Name}, 앞 달팽이의 점액을 밟았습니다", star);
            yield return new WaitForSeconds(0.4f);
            Sfx.Play(Sound.Dodge, 0.8f);
            star.Boost = 0.35f;
            for (float t = 0f; t < Seconds; t += Time.deltaTime)
            {
                star.Turn = 1080f * Ease.OutCubic(t / Seconds);
                yield return null;
            }
            star.Turn = 0f;
            star.Boost = 1f;
        }
    }

    public class RollEvent : RaceEvent
    {
        const float Seconds = 3f;

        public override string Title => "데굴데굴!";

        public override IEnumerator Play(RaceStage stage)
        {
            var star = Any(stage.Free, 2);
            stage.Announce(Title, $"{star.Name}, 껍데기에 쏙 들어가 굴러갑니다", star);
            Sfx.Play(Sound.Earth, 0.6f);
            star.Boost = 2.2f;
            for (float t = 0f; t < Seconds && !star.Finished; t += Time.deltaTime)
            {
                star.Roll = 360f * 4f * t / Seconds;
                if (Random.value < 0.2f) Fx.Dust(star.transform.position, 2);
                yield return null;
            }
            star.Roll = 0f;
            star.Boost = 1f;
        }
    }

    public class WrongWayEvent : RaceEvent
    {
        public override string Title => "어디 가?";

        public override IEnumerator Play(RaceStage stage)
        {
            var star = Any(stage.Free);
            stage.Announce(Title, $"{star.Name}, 반대로 달리고 있습니다", star);
            Sfx.Play(Sound.Deny, 0.7f);
            star.Boost = -0.9f;
            for (float t = 0f; t < 2.4f && !star.Cheering; t += Time.deltaTime)
            {
                star.Turn = Mathf.MoveTowards(star.Turn, 180f, 600f * Time.deltaTime);
                yield return null;
            }
            Fx.WorldText(star.Top, "!", Palette.Danger, 0.2f);
            star.Boost = 1.5f;
            while (star.Turn > 0f)
            {
                star.Turn = Mathf.MoveTowards(star.Turn, 0f, 600f * Time.deltaTime);
                yield return null;
            }
            yield return new WaitForSeconds(0.8f);
            star.Boost = 1f;
        }
    }
}
