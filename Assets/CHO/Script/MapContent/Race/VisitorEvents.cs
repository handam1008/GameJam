using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    public class FrogEvent : RaceEvent
    {
        const float Ahead = 8f, FrogLane = 1.36f, MouthHeight = 1.5f;

        public override string Title => "개구리 습격!";

        public override IEnumerator Play(RaceStage stage)
        {
            var star = Any(stage.Free);
            float spot = star.Progress + Ahead;
            var frog = stage.Bring(stage.frog, stage.track.At(spot, FrogLane));
            frog.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(stage.track.At(spot, star.Lane) - frog.position, Vector3.up));
            stage.Announce(Title, $"{star.Name}, 조심하세요!", star);
            Sfx.Play(Sound.Warning, 0.6f);
            yield return Ease.Tween(0.35f, t => frog.localScale = Vector3.one * Ease.OutBack(t));
            while (star.Progress < spot - 1f) yield return null;

            var mouth = frog.position + Vector3.up * MouthHeight + frog.forward * 0.8f;
            var prey = star.transform.position;
            star.Boost = 0f;
            var tongue = stage.Bring(stage.tongue, mouth);
            tongue.rotation = Quaternion.LookRotation(star.Center - mouth);
            float reach = Vector3.Distance(mouth, star.Center);
            yield return Ease.Tween(0.14f, t => tongue.localScale = new Vector3(1f, 1f, reach * t));
            Sfx.Play(Sound.Capture, 0.8f);
            yield return Ease.Tween(0.22f, t =>
            {
                tongue.localScale = new Vector3(1f, 1f, reach * (1f - t));
                star.Held = Vector3.Lerp(prey, mouth - Vector3.up * 0.5f, t);
                star.Scale = 1f - t * 0.8f;
            });
            Object.Destroy(tongue.gameObject);
            star.Retire();
            Sfx.Play(Sound.Eat, 0.9f);
            stage.Announce("꿀꺽!", $"{star.Name}, 개구리에게 먹혀 탈락했습니다", null);
            for (float t = 0f; t < 1.8f; t += Time.deltaTime)
            {
                float chew = Mathf.Sin(t * 14f) * 0.1f;
                frog.localScale = new Vector3(1.12f + chew, 1f - chew, 1.12f + chew);
                yield return null;
            }
            yield return Ease.Tween(0.3f, t => frog.localScale = Vector3.one * (1f - t));
            Object.Destroy(frog.gameObject);
        }
    }

    public class BirdEvent : RaceEvent
    {
        const float GripHeight = 1.9f;

        public override string Title => "새다!";

        public override IEnumerator Play(RaceStage stage)
        {
            var star = Any(stage.Free);
            stage.Announce(Title, $"{star.Name}, 새에게 붙잡혔습니다", star);
            Sfx.Play(Sound.Wind, 0.7f);
            var bird = stage.Bring(stage.bird, star.Center + new Vector3(8f, 12f, 8f));
            var sky = bird.position;
            yield return Fly(0.9f, bird, t => Vector3.Lerp(sky, star.transform.position + Vector3.up * GripHeight, t));

            Sfx.Play(Sound.Capture, 0.7f);
            star.Boost = 0f;
            var from = star.transform.position;
            var away = star.transform.right * 14f + star.transform.forward * 10f;
            yield return Fly(2.6f, bird, t =>
            {
                var at = from + away * (t * t) + Vector3.up * (16f * t * t + 2f * t);
                star.Held = at;
                return at + Vector3.up * GripHeight;
            });
            star.Retire();
            Sfx.Play(Sound.Deny, 0.7f);
            stage.Announce("잘 가!", $"{star.Name}, 새에게 잡혀가 탈락했습니다", null);
            Object.Destroy(bird.gameObject);
        }

        static IEnumerator Fly(float seconds, Transform bird, System.Func<float, Vector3> path)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                var next = path(t);
                var way = Vector3.ProjectOnPlane(next - bird.position, Vector3.up);
                if (way.sqrMagnitude > 0.0001f) bird.rotation = Quaternion.Slerp(bird.rotation, Quaternion.LookRotation(way), 8f * Time.deltaTime);
                bird.position = next;
                bird.localScale = new Vector3(1f, 1f + Mathf.Sin(Time.time * 22f) * 0.18f, 1f);
                yield return null;
            }
        }
    }
}
