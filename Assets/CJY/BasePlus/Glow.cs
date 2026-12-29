using System;
using System.Collections.Generic;
using System.Linq;
using TinyWorld;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace BasePlus
{
    /// 빛 한 자리. 멀어지면 꺼진다.
    public class GlowSpot
    {
        public Vector3 at;
        public float radius, height, strength = 1f;
        public Func<bool> wanted;
        public Renderer[] body = new Renderer[0];
        public readonly List<Renderer> shells = new List<Renderer>();
        public Transform view;
        public float shown;
        public bool fierce;
    }

    /// 다가가서 쓸 수 있는 것(전망대, 석상, 상자, 둥지, 비바리움)에 파란 빛을 세운다.
    public class Glow
    {
        public static readonly Color Blue = new Color(0.22f, 0.62f, 1f);
        const float FarAway = 170f, UsedStrength = 0.7f;
        const float FierceNear = 35f, FierceAway = 90f, FierceHeight = 22f, FierceWidth = 1.3f, CoreWidth = 0.35f;

        static readonly int ColorId = Shader.PropertyToID("_Color");

        readonly List<GlowSpot> spots = new List<GlowSpot>();
        readonly Transform root;
        readonly Material beam, core, ring, dot, rim;
        readonly Mesh beamMesh;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public IReadOnlyList<GlowSpot> Spots => spots;

        public Glow(GameDatabase database)
        {
            root = new GameObject("BlueGlow").transform;
            beam = new Material(database.glowTrail);
            core = new Material(database.glowTrail);
            core.SetFloat("_DstBlend", (float)BlendMode.One);
            ring = new Material(database.glowRing);
            dot = new Material(database.glowDot);
            rim = new Material(Resources.Load<Shader>("BlueRim"));
            beamMesh = BeamMesh();
            foreach (var landmark in Landmark.All) Add(landmark);
        }

        void Add(Landmark landmark)
        {
            bool tower = landmark.kind == LandmarkKind.Tower, statue = landmark.kind == LandmarkKind.Statue;
            var spot = Add(landmark.point.position, tower ? 1.6f : 1.4f, tower ? 16f : statue ? FierceHeight : 9f, () => !landmark.Done || statue);
            spot.fierce = statue;
            // 석상은 깨운 뒤에도 지도 이동 지점이라 옅게 남긴다.
            if (statue) spot.wanted = () => { spot.strength = landmark.Done ? UsedStrength : 1f; return true; };
            if (tower) return;
            var parts = statue || landmark.before == null && landmark.after == null ? new[] { landmark.gameObject } : new[] { landmark.before, landmark.after };
            spot.body = parts.Where(p => p != null).SelectMany(p => p.GetComponentsInChildren<MeshRenderer>(true)).Where(r => r.GetComponent<TextMesh>() == null).ToArray<Renderer>();
        }

        public GlowSpot Add(Vector3 at, float radius, float height, Func<bool> wanted)
        {
            var spot = new GlowSpot { at = at, radius = radius, height = height, wanted = wanted };
            spots.Add(spot);
            return spot;
        }

        public void Remove(GlowSpot spot)
        {
            spots.Remove(spot);
            if (spot.view != null) Object.Destroy(spot.view.gameObject);
        }

        public void Tick(Vector3 player)
        {
            foreach (var spot in spots)
            {
                bool on = (spot.at - player).sqrMagnitude < FarAway * FarAway && spot.wanted();
                float before = spot.shown;
                spot.shown = Mathf.MoveTowards(spot.shown, on ? spot.strength : 0f, 1.5f * Time.deltaTime);
                if (spot.shown <= 0f && before <= 0f) continue;
                if (spot.view == null)
                {
                    Wrap(spot);
                    spot.view = Build(spot);
                }
                spot.view.gameObject.SetActive(spot.shown > 0f);
                Pulse(spot);
                if (spot.fierce) Blaze(spot, Vector3.Distance(spot.at, player));
            }
        }

        void Pulse(GlowSpot spot)
        {
            float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.2f + spot.at.x);
            spot.view.position = spot.at;
            Paint(spot.view.GetChild(0), Blue.Bright(1.5f).Alpha(spot.shown * (0.42f + 0.16f * breath)));
            Paint(spot.view.GetChild(1), Blue.Bright(1.7f).Alpha(spot.shown * (0.75f + 0.25f * breath)));
            Paint(spot.view.GetChild(2), Blue.Bright(1.3f).Alpha(spot.shown * (0.3f + 0.15f * breath)));
            spot.view.GetChild(1).localScale = Vector3.one * (spot.radius * 2f * (1f + breath * 0.12f));
            foreach (var shell in spot.shells)
            {
                if (shell == null) continue;
                shell.enabled = spot.shown > 0f;
                if (shell.enabled) Paint(shell.transform, Blue.Bright(1.25f).Alpha(spot.shown * (0.55f + 0.3f * breath)));
            }
        }

        void Blaze(GlowSpot spot, float distance)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.5f + spot.at.x);
            float near = spot.shown * Mathf.InverseLerp(FierceAway, FierceNear, distance);
            float width = spot.radius * FierceWidth * (1f + 0.15f * beat);
            Transform pillar = spot.view.GetChild(0), heart = spot.view.Find("Core");
            pillar.localScale = new Vector3(width, spot.height, width);
            heart.localScale = new Vector3(width * CoreWidth, spot.height, width * CoreWidth);
            Paint(pillar, Blue.Bright(1.9f).Alpha(near * (0.65f + 0.2f * beat)));
            Paint(heart, Color.Lerp(Blue, Color.white, 0.5f).Bright(2f).Alpha(near * 0.7f));
            spot.view.GetChild(1).localScale = Vector3.one * (spot.radius * (3f + beat));
        }

        /// 물건 모양 그대로 빛을 한 겹 입히고, 빛기둥을 물건 한가운데로 옮긴다.
        void Wrap(GlowSpot spot)
        {
            var bounds = new Bounds();
            foreach (var part in spot.body)
            {
                if (part.gameObject.activeInHierarchy)
                {
                    if (bounds.size == Vector3.zero) bounds = part.bounds;
                    else bounds.Encapsulate(part.bounds);
                }
                var filter = part.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null || part.isPartOfStaticBatch) continue;
                var shell = new GameObject("BlueShell", typeof(MeshFilter), typeof(MeshRenderer));
                shell.transform.SetParent(part.transform, false);
                shell.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var renderer = shell.GetComponent<MeshRenderer>();
                Plain(renderer, rim);
                renderer.sharedMaterials = Enumerable.Repeat(rim, filter.sharedMesh.subMeshCount).ToArray();
                spot.shells.Add(renderer);
            }
            if (bounds.size == Vector3.zero) return;
            spot.at = new Vector3(bounds.center.x, WorldLayout.Height(bounds.center.x, bounds.center.z), bounds.center.z);
            spot.radius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.z) * 1.25f, spot.radius, 3.2f);
        }

        void Paint(Transform part, Color color)
        {
            block.Clear();
            block.SetColor(ColorId, color);
            part.GetComponent<Renderer>().SetPropertyBlock(block);
            block.Clear();
        }

        Transform Build(GlowSpot spot)
        {
            var view = new GameObject("Glow").transform;
            view.SetParent(root, false);
            Pillar("Beam", view, spot, beam);
            Quad("Ring", view, ring, spot.radius * 2f).transform.localPosition = Vector3.up * 0.14f;
            Quad("Pool", view, dot, spot.radius * 2.6f).transform.localPosition = Vector3.up * 0.1f;
            Motes(view, spot);
            if (spot.fierce) Pillar("Core", view, spot, core);
            return view;
        }

        void Pillar(string name, Transform view, GlowSpot spot, Material material)
        {
            var pillar = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            pillar.transform.SetParent(view, false);
            pillar.transform.localScale = new Vector3(spot.radius * 0.9f, spot.height, spot.radius * 0.9f);
            pillar.GetComponent<MeshFilter>().sharedMesh = beamMesh;
            Plain(pillar.GetComponent<MeshRenderer>(), material);
        }

        static void Plain(Renderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// 바닥에 눕힌 네모
        public static GameObject Quad(string name, Transform parent, Material material, float size)
        {
            var holder = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            holder.transform.SetParent(parent, false);
            holder.transform.localScale = Vector3.one * size;
            holder.GetComponent<MeshFilter>().sharedMesh = Flat;
            Plain(holder.GetComponent<MeshRenderer>(), material);
            return holder;
        }

        static Mesh flat;
        static Mesh Flat
        {
            get
            {
                if (flat != null) return flat;
                flat = new Mesh { name = "FlatQuad" };
                flat.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) };
                flat.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
                flat.colors = Enumerable.Repeat(Color.white, 4).ToArray();
                flat.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                return flat;
            }
        }

        /// 세 장을 엇갈려 세운 빛기둥. 위로 갈수록 옅어진다.
        static Mesh BeamMesh()
        {
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            for (int i = 0; i < 3; i++)
            {
                var side = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.right * 0.5f;
                int start = points.Count;
                foreach (var (height, alpha) in new[] { (0f, 1f), (0.35f, 0.6f), (1f, 0f) })
                {
                    points.Add(-side + Vector3.up * height);
                    points.Add(side + Vector3.up * height);
                    uv.Add(new Vector2(height, 0f));
                    uv.Add(new Vector2(height, 1f));
                    colors.Add(Color.white.Alpha(alpha));
                    colors.Add(Color.white.Alpha(alpha));
                }
                for (int k = 0; k < 2; k++)
                {
                    int a = start + k * 2;
                    triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }
            var mesh = new Mesh { name = "GlowBeam" };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        void Motes(Transform view, GlowSpot spot)
        {
            var go = new GameObject("Motes");
            go.transform.SetParent(view, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, spot.fierce ? 0.35f : 0.22f);
            main.startColor = Color.Lerp(Blue, Color.white, 0.35f);
            main.maxParticles = spot.fierce ? 60 : 24;
            var emission = ps.emission;
            emission.rateOverTime = spot.fierce ? 20f : 7f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = spot.radius * 0.8f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.y = new ParticleSystem.MinMaxCurve(spot.fierce ? 3f : 0.9f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));
            Plain(go.GetComponent<ParticleSystemRenderer>(), dot);
            ps.Play();
        }
    }
}
