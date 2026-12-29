using System.Collections;
using UnityEngine;

namespace TinyWorld
{
    /// 보스 패턴에 쓰는 파티클. Fx가 이미 만들어 둔 파티클 시스템에 쏘기만 해서 새로 만들거나 지우는 것이 없다.
    public enum FxKind { Puff, Cloud, Impact, Flame, Swoosh, Splash, Streak, Chip, Leaf, Drop, Rock, Crystal, Blob }

    public partial class Fx
    {
        ParticleSystem SystemOf(FxKind kind)
        {
            switch (kind)
            {
                case FxKind.Puff: return puffs;
                case FxKind.Cloud: return clouds;
                case FxKind.Impact: return impacts;
                case FxKind.Flame: return flames;
                case FxKind.Swoosh: return swooshes;
                case FxKind.Splash: return splashes;
                case FxKind.Streak: return streaks;
                case FxKind.Chip: return chips;
                case FxKind.Leaf: return leaves;
                case FxKind.Drop: return drops;
                case FxKind.Rock: return rocks;
                case FxKind.Crystal: return crystals;
                default: return blobs;
            }
        }

        /// 파티클 하나. 돌, 물방울, 수정, 덩어리는 돌아가는 입체 조각으로 나온다.
        public static void Particle(FxKind kind, Vector3 position, Vector3 velocity, Color color, float size, float life)
        {
            if (instance == null) return;
            var ps = instance.SystemOf(kind);
            if (kind >= FxKind.Drop) Piece(ps, position, velocity, color, size, life, Random.insideUnitSphere * 360f);
            else Emit(ps, position, velocity, color, size, life, Random.value * 360f);
        }

        /// 둥근 예고. 바닥 원이 깔리고, 가장자리 고리가 점점 좁혀 들며 불꽃이 튄다.
        public static void Warn(Vector3 center, float radius, float seconds, Color color)
        {
            if (instance == null) return;
            Circle(center, color.Alpha(0.75f), radius, seconds);
            instance.StartCoroutine(WarnRoutine(center, radius, seconds, color));
        }

        static IEnumerator WarnRoutine(Vector3 center, float radius, float seconds, Color color)
        {
            float next = 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                if (t >= next)
                {
                    next += Mathf.Lerp(0.3f, 0.12f, k);
                    Ring(center, Color.Lerp(color, Palette.Cream, k * 0.6f), radius * Mathf.Lerp(1.35f, 1f, k), 0.3f);
                }
                if (Random.value < 30f * Time.deltaTime)
                {
                    float angle = Random.value * Mathf.PI * 2f;
                    var edge = center + new Vector3(Mathf.Cos(angle), 0.1f, Mathf.Sin(angle)) * radius;
                    Emit(instance.streaks, edge, Vector3.up * Random.Range(3f, 6f), Color.Lerp(color, Palette.Gold, Random.value * 0.4f), Random.Range(0.1f, 0.2f), 0.35f);
                }
                yield return null;
            }
            Flash(center + Vector3.up * 0.3f, color, radius * 1.2f, 0.2f);
        }

        /// 일직선 예고. 길을 따라 원이 깔리고 그 위로 화살처럼 빛줄기가 달린다.
        public static void WarnLine(Vector3 from, Vector3 direction, float length, float width, float seconds, Color color)
        {
            if (instance == null) return;
            direction.y = 0f;
            direction.Normalize();
            for (float d = width * 0.5f; d <= length; d += width * 0.8f)
                Circle(from + direction * d, color.Alpha(0.6f), width * 0.55f, seconds);
            instance.StartCoroutine(LineRoutine(from, direction, length, seconds, color));
        }

        static IEnumerator LineRoutine(Vector3 from, Vector3 direction, float length, float seconds, Color color)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (Random.value < 40f * Time.deltaTime)
                    Emit(instance.streaks, from + direction * Random.Range(0f, length * 0.3f) + Vector3.up * 0.25f, direction * Random.Range(18f, 30f),
                        Color.Lerp(color, Palette.Cream, Random.value * 0.5f), Random.Range(0.14f, 0.24f), 0.4f);
                yield return null;
            }
        }

        /// 부채꼴 예고. 보스 앞쪽으로 원을 여러 겹 부채 모양으로 깐다.
        public static void WarnCone(Vector3 center, Vector3 forward, float reach, float degrees, float seconds, Color color)
        {
            if (instance == null) return;
            forward.y = 0f;
            forward.Normalize();
            for (float r = reach * 0.25f; r <= reach; r += reach * 0.25f)
            {
                int steps = Mathf.Max(2, Mathf.RoundToInt(degrees / 20f * r / reach * 2f));
                for (int i = 0; i <= steps; i++)
                {
                    var way = Quaternion.Euler(0f, Mathf.Lerp(-degrees * 0.5f, degrees * 0.5f, i / (float)steps), 0f) * forward;
                    Circle(center + way * r, color.Alpha(0.55f), reach * 0.16f, seconds);
                }
            }
            instance.StartCoroutine(WarnRoutine(center, reach * 0.3f, seconds, color));
        }

        /// 하늘에서 떨어질 자리. 짙은 그림자가 점점 커진다.
        public static void Shadow(Vector3 center, float radius, float seconds)
        {
            if (instance == null) return;
            instance.StartCoroutine(ShadowRoutine(center, radius, seconds));
        }

        static IEnumerator ShadowRoutine(Vector3 center, float radius, float seconds)
        {
            float next = 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (t >= next)
                {
                    next += 0.15f;
                    Circle(center, Palette.Ink.Alpha(0.5f), radius * Mathf.Lerp(0.3f, 1f, t / seconds), 0.2f);
                }
                yield return null;
            }
        }

        /// 보스가 화났을 때. 큰 폭발과 기둥처럼 솟는 불꽃, 사방으로 튀는 조각.
        public static void Rage(Vector3 center, float radius, Color color)
        {
            if (instance == null) return;
            Flash(center + Vector3.up * 1.5f, color, radius * 2f, 0.4f);
            for (int i = 0; i < 3; i++) Ring(center, Color.Lerp(color, Palette.Cream, i * 0.3f), radius * (1.5f + i), 0.5f + i * 0.15f);
            Burst(center + Vector3.up, color, 50, 13f);
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI * 2f / 24f;
                var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Emit(instance.streaks, center + side * radius * 0.5f, (side * 4f + Vector3.up * 14f), Color.Lerp(color, Palette.Gold, Random.value * 0.5f), 0.3f, 0.7f);
            }
            Feel.Shake(1f, center);
            Feel.Kick(8f);
        }

        /// 공격 뒤 쉬는 동안 머리 위를 도는 별. 지금 때리면 된다는 신호.
        public static void Dizzy(Vector3 head, float radius)
        {
            if (instance == null) return;
            float angle = Time.time * 6f;
            for (int i = 0; i < 3; i++)
            {
                float a = angle + i * Mathf.PI * 2f / 3f;
                var at = head + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                Piece(instance.crystals, at, Vector3.zero, Palette.Gold, 0.35f, 0.12f, new Vector3(0f, a * Mathf.Rad2Deg, 45f));
            }
        }
    }
}
