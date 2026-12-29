using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TinyWorld
{
    static class TinyWorldAssets
    {
        public const string Root = "Assets/RYU";
        static bool overwrite;
        static readonly HashSet<string> written = new HashSet<string>();
        public static bool Overwrite { set { overwrite = value; written.Clear(); } }

        internal static bool Keep(string path, Object existing) => existing != null && !(overwrite && written.Add(path));

        static T Save<T>(string path, Func<T> create) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (Keep(path, existing)) return existing;
            written.Add(path);
            var asset = create();
            asset.name = Path.GetFileNameWithoutExtension(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }
            EditorUtility.CopySerialized(asset, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(asset);
            return existing;
        }

        public static Mesh Mesh(string name) => Mesh(name, MeshFactory.All[name]);

        public static Mesh Mesh(string name, Func<Mesh> create) => Save($"{Root}/Meshes/{name}.asset", create);

        public static Material Material(string name, string shader, Action<Material> setup) => Save($"{Root}/Materials/{name}.mat", () =>
        {
            var material = new Material(Shader.Find("TinyWorld/" + shader));
            setup(material);
            return material;
        });

        static readonly Dictionary<string, (float layer, float scale, float strength)> Grains = new Dictionary<string, (float, float, float)>
        {
            { "Wood", (6f, 0.6f, 1f) }, { "WoodDark", (6f, 0.6f, 1f) }, { "WoodLight", (6f, 0.6f, 1f) }, { "LogEnd", (6f, 0.6f, 1f) }, { "Bark", (6f, 0.6f, 1f) },
            { "Stone", (7f, 0.5f, 1f) }, { "DarkStone", (7f, 0.5f, 1f) }, { "MossStone", (7f, 0.5f, 1f) },
            { "TowerRoof", (9f, 0.45f, 0.55f) }, { "RoomWall", (9f, 0.45f, 0.55f) }, { "TentCloth", (9f, 0.45f, 0.55f) }, { "SaddleCloth", (9f, 0.45f, 0.55f) }, { "TableCloth", (9f, 0.45f, 0.55f) }
        };

        public static void Grain(Material m, float layer, float scale, float strength = 1f)
        {
            m.EnableKeyword("_TRIPLANAR");
            m.SetTexture("_DetailMap", AssetDatabase.LoadAssetAtPath<Texture>($"{Root}/Nature/Textures/GroundColor.png"));
            m.SetTexture("_DetailNormal", AssetDatabase.LoadAssetAtPath<Texture>($"{Root}/Nature/Textures/GroundNormal.png"));
            m.SetFloat("_DetailLayer", layer);
            m.SetFloat("_DetailScale", scale);
            m.SetFloat("_Grain", strength);
            m.SetFloat("_Smooth", 0.25f);
        }

        public static Material Toon(string name, Color color, Color? top = null, float topAmount = 0.75f, float emission = 0f, float sway = 0f, Vector2? topRange = null) => Material(name, "Toon", m =>
        {
            m.SetColor("_BaseColor", color);
            if (top != null)
            {
                m.SetColor("_TopColor", top.Value.Alpha(topAmount));
                m.SetVector("_TopRange", topRange ?? new Vector2(-0.1f, 0.42f));
            }
            m.SetColor("_EmissionColor", color.Bright(emission).Alpha(1f));
            m.SetFloat("_Sway", sway);
            if (Grains.TryGetValue(name, out var g)) Grain(m, g.layer, g.scale, g.strength);
        });

        public static Material Glow(string name, int shape, float intensity = 1.3f, Color? color = null, float opacity = 1f, bool additive = false) => Material(name, "Glow", m =>
        {
            m.SetColor("_Color", (color ?? Color.white).Bright(intensity).Alpha(opacity));
            m.SetFloat("_Shape", shape);
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        });

        public static Material Effect(string name, int shape) => Material(name, "Fx", m =>
        {
            m.SetFloat("_Shape", shape);
            m.SetColor("_Color", Color.white.Bright(1.15f));
            m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/FxSheet.png"));
        });

        public static GameObject Prefab(string path, Action<Transform> build)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (Keep(path, existing)) return existing;
            written.Add(path);
            var go = new GameObject(Path.GetFileNameWithoutExtension(path));
            build(go.transform);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        public static T Data<T>(string name, Action<T> setup) where T : ScriptableObject
        {
            string path = $"{Root}/Data/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            setup(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static Transform Group(string name, Transform parent = null, Vector3 position = default, Vector3 euler = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localRotation = Quaternion.Euler(euler);
            return t;
        }

        public static Transform Part(string mesh, Transform parent, Vector3 position, Vector3 scale, Material material, Vector3 euler = default) =>
            Part(Mesh(mesh), parent, position, scale, material, euler);

        public static Transform Part(Mesh mesh, Transform parent, Vector3 position, Vector3 scale, Material material, Vector3 euler = default)
        {
            var t = Group(mesh.name, parent, position, euler);
            t.localScale = scale;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return t;
        }

        public static Transform Part(string mesh, Transform parent, Vector3 position, float scale, Material material, Vector3 euler = default) =>
            Part(mesh, parent, position, Vector3.one * scale, material, euler);

        public static Transform Decal(Transform parent, Vector3 position, float size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = material.name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = Vector3.one * size;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        public static Wobble Wobble(Transform t, float speed, Vector3 rotate = default, Vector3 move = default, Vector3 scale = default, Vector3 spin = default, float phase = 0f)
        {
            var w = t.gameObject.AddComponent<Wobble>();
            w.speed = speed; w.rotate = rotate; w.move = move; w.scale = scale; w.spin = spin; w.phase = phase;
            return w;
        }

        public static Light Lamp(Transform parent, Vector3 position, Color color, float range, float intensity)
        {
            var light = Group("Lamp", parent, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            return light;
        }

        public static void Box(Transform parent, Vector3 position, Vector3 size, float yaw = 0f) =>
            Group("Collider", parent, position, V(0f, yaw, 0f)).gameObject.AddComponent<BoxCollider>().size = size;

        public static void Ambient(Transform parent, Vector3 position, Vector3 area, Color color, float rate, float size, Vector3 velocity, Material material, float life = 6f)
        {
            var ps = Group("Ambient", parent, position).gameObject.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.maxParticles = 400;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area;
            var over = ps.velocityOverLifetime;
            over.enabled = true;
            over.space = ParticleSystemSimulationSpace.World;
            over.x = velocity.x; over.y = velocity.y; over.z = velocity.z;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.5f;
            noise.frequency = 0.35f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
