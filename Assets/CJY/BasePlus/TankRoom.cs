using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 비바리움 안의 장식물과 달팽이가 유리 밖으로 삐져나오지 않게 한다.
    /// 원래 게임은 한가운데 점만 안에 두므로, 모델 둘레를 재서 그만큼 더 안쪽으로 들인다.
    [DefaultExecutionOrder(-48)]
    public class TankRoom : MonoBehaviour
    {
        const float Gap = 0.16f;
        const int Sides = 24;

        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly FieldInfo Ghost = typeof(TankEditor).GetField("ghost", Hidden);
        static readonly Dictionary<GameObject, Vector2[]> outlines = new Dictionary<GameObject, Vector2[]>();

        IDictionary residents;
        FieldInfo goal;

        static GameManager Game => GameManager.Instance;

        /// 위에서 내려다본 모델의 바깥 둘레. 여러 방향으로 가장 멀리 나온 점만 남긴다.
        static Vector2[] Outline(GameObject model)
        {
            if (outlines.TryGetValue(model, out var known)) return known;
            var points = new List<Vector2>();
            var home = model.transform.worldToLocalMatrix;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (mesh == null) continue;
                var matrix = home * filter.transform.localToWorldMatrix;
                if (mesh.isReadable)
                    foreach (var v in mesh.vertices) Add(matrix.MultiplyPoint3x4(v));
                else
                    for (int i = 0; i < 8; i++)
                        Add(matrix.MultiplyPoint3x4(mesh.bounds.center + Vector3.Scale(mesh.bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
            }
            void Add(Vector3 p) => points.Add(new Vector2(p.x, p.z));

            var outline = new Vector2[points.Count == 0 ? 0 : Sides];
            for (int i = 0; i < outline.Length; i++)
            {
                float a = i * Mathf.PI * 2f / Sides, most = float.MinValue;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                foreach (var p in points)
                {
                    float reach = Vector2.Dot(p, way);
                    if (reach > most) (most, outline[i]) = (reach, p);
                }
            }
            return outlines[model] = outline;
        }

        /// 유리 안에 다 들어오는 가장 가까운 자리
        static Vector2 Fit(GameObject model, float x, float z, float yaw, float scale, float wall)
        {
            Vector2 min = Vector2.zero, max = Vector2.zero;
            float cos = Mathf.Cos(yaw * Mathf.Deg2Rad), sin = Mathf.Sin(yaw * Mathf.Deg2Rad);
            foreach (var p in Outline(model))
            {
                var turned = new Vector2(p.x * cos + p.y * sin, p.y * cos - p.x * sin) * scale;
                min = Vector2.Min(min, turned);
                max = Vector2.Max(max, turned);
            }
            return new Vector2(Within(x, min.x, max.x, wall), Within(z, min.y, max.y, wall));
        }

        static float Within(float at, float min, float max, float wall)
        {
            float low = -wall - min, high = wall - max;
            return low > high ? (low + high) * 0.5f : Mathf.Clamp(at, low, high);
        }

        void LateUpdate()
        {
            if (Game == null || Game.tank == null || Game.tank.Sim == null) return;
            var tank = Game.tank;
            float wall = tank.Half - Gap;
            foreach (var p in Game.Vivarium.Props)
            {
                var at = Fit(p.data.model, p.x, p.z, p.yaw, p.Size, wall);
                if (at.x == p.x && at.y == p.z) continue;
                (p.x, p.z) = (at.x, at.y);
                Put(tank.ViewOf(p), at);
            }
            foreach (var c in Game.Vivarium.Residents)
            {
                var view = tank.ViewOf(c);
                if (view == null || !view.gameObject.activeSelf) continue;
                var from = view.localPosition;
                var at = Fit(c.species.model, from.x, from.z, view.localEulerAngles.y, view.localScale.x, wall);
                if (Mathf.Abs(at.x - from.x) + Mathf.Abs(at.y - from.z) < 0.0005f) continue;
                Put(view, at);
                Rest(tank, c, view.localPosition);
            }
            if (tank.Opened && tank.Editor.Prop != null && Ghost.GetValue(tank.Editor) is Transform ghost && ghost != null && ghost.gameObject.activeSelf)
            {
                var from = ghost.localPosition;
                Put(ghost, Fit(tank.Editor.Prop.model, from.x, from.z, ghost.localEulerAngles.y, ghost.localScale.x, wall));
            }
        }

        static void Put(Transform view, Vector2 at) => view.localPosition = new Vector3(at.x, view.localPosition.y, at.y);

        /// 벽에 닿은 달팽이가 벽 속 자리를 향해 계속 걷지 않게 새 자리를 고르게 한다.
        void Rest(VivariumTank tank, CreatureInstance c, Vector3 at)
        {
            residents ??= typeof(VivariumTank).GetField("residents", Hidden).GetValue(tank) as IDictionary;
            var resident = residents[c];
            if (resident == null) return;
            goal ??= resident.GetType().GetField("goal", Hidden);
            var aim = (Vector3)goal.GetValue(resident);
            float wall = tank.Half * 0.55f;
            if (Mathf.Abs(aim.x) > wall || Mathf.Abs(aim.z) > wall) goal.SetValue(resident, at);
        }
    }
}
