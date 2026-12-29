using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// 보스 패턴에 쓰는 파티클. Fx가 이미 만들어 둔 파티클 시스템에 쏘기만 해서 새로 만들거나 지우는 것이 없다.
    public enum FxKind { Puff, Cloud, Impact, Flame, Swoosh, Splash, Streak, Chip, Leaf, Drop, Rock, Crystal, Blob }

    public partial class Fx
    {
        const float WarnAlpha = 0.9f, WarnStay = 1.35f, FloorReach = 4f, AreaCell = 0.8f;

        static Vector3 Floor(Vector3 at)
        {
            float top = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(at + Vector3.up * FloorReach, Vector3.down, FloorReach * 2f, WorldLayout.Solid, QueryTriggerInteraction.Ignore))
                if (hit.normal.y > 0.5f && hit.collider.GetComponent<Combatant>() == null) top = Mathf.Max(top, hit.point.y);
            if (!float.IsNegativeInfinity(top)) at.y = top;
            return at;
        }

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
            center = Floor(center);
            Circle(center, color.Alpha(WarnAlpha), radius, seconds * WarnStay);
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

        static void Area(System.Func<float, float, Vector3> at, System.Func<float, Vector2> size, float length, float width, float seconds, Color color)
        {
            int rows = Mathf.CeilToInt(length / AreaCell), columns = Mathf.CeilToInt(width / AreaCell);
            var points = new List<Vector3>();
            var uvs = new List<Vector4>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= columns; c++)
                {
                    float u = r / (float)rows, v = c / (float)columns;
                    var edge = size(u);
                    var point = Floor(at(u, v)) + Vector3.up * 0.15f;
                    if (r > 0 && point.y > points[points.Count - columns - 1].y + AreaCell) point.y = points[points.Count - columns - 1].y;
                    points.Add(point);
                    uvs.Add(new Vector4(u, v, edge.x, edge.y));
                    colors.Add(color.linear);
                    if (r == rows || c == columns) continue;
                    int i = r * (columns + 1) + c, next = i + columns + 1;
                    triangles.AddRange(new[] { i, next, i + 1, i + 1, next, next + 1 });
                }
            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            var go = new GameObject("Area", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(instance.transform, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = instance.area;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            instance.StartCoroutine(AreaRoutine(go, mesh, colors, seconds));
        }

        static IEnumerator AreaRoutine(GameObject go, Mesh mesh, List<Color> colors, float seconds)
        {
            float full = colors[0].a, life = seconds * WarnStay;
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                float alpha = full * Mathf.Min(1f, t / 0.1f, (life - t) / (life - seconds));
                for (int i = 0; i < colors.Count; i++) colors[i] = colors[i].Alpha(alpha);
                mesh.SetColors(colors);
                yield return null;
            }
            Destroy(go);
            Destroy(mesh);
        }

        public static void WarnLine(Vector3 from, Vector3 direction, float length, float width, float seconds, Color color)
        {
            if (instance == null) return;
            direction.y = 0f;
            direction.Normalize();
            var side = Vector3.Cross(Vector3.up, direction) * width * 1.1f;
            Area((u, v) => from + direction * length * u + side * (v - 0.5f), u => new Vector2(length, width * 1.1f), length, width, seconds, color.Alpha(WarnAlpha));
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

        public static void WarnCone(Vector3 center, Vector3 forward, float reach, float degrees, float seconds, Color color)
        {
            if (instance == null) return;
            forward.y = 0f;
            forward.Normalize();
            float arc = reach * degrees * Mathf.Deg2Rad;
            Area((u, v) => center + Quaternion.Euler(0f, degrees * (v - 0.5f), 0f) * forward * reach * u, u => new Vector2(reach, arc * u), reach, arc, seconds, color.Alpha(WarnAlpha));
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
