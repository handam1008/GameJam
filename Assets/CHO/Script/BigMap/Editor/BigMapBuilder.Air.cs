using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TinyWorld.TinyWorldAssets;
using Object = UnityEngine.Object;

namespace TinyWorld
{
    // 지역마다 날리는 것들과 게임 안 지도 그림
    static partial class BigMapBuilder
    {
        static void Weather()
        {
            var airs = new List<RegionWeather.Air>();
            Material dot = Big.Glow("Dot", 5, 1.3f, Color.white), soft = Big.Glow("Smoke", 4, 1f, Color.white, 0.5f), hot = Big.Glow("Ember", 5, 3.2f, Color.white, 1f, true), firefly = Big.Glow("Firefly", 5, 2.4f, Color.white, 1f, true);
            ParticleSystem Air(string region, string name, Vector3 lift, Vector3 area, Color color, float rate, float size, Vector3 wind, Material material, float life, float shake = 0.5f)
            {
                Ambient(places, lift, area, color, rate, size, wind, material, life);
                var ps = places.GetChild(places.childCount - 1).GetComponent<ParticleSystem>();
                ps.name = name;
                var main = ps.main; main.prewarm = false; main.maxParticles = Mathf.CeilToInt(rate * life * 1.1f);
                var noise = ps.noise; noise.strength = shake;
                airs.Add(new RegionWeather.Air { region = region, particles = ps, rate = rate });
                return ps;
            }
            // 팔랑이며 도는 잎과 꽃잎
            void Leaves(string region, string name, float rate, float size, Vector3 wind, Mesh leaf, params string[] tones)
            {
                var ps = Air(region, name, V(0, 9f, 0), V(64, 8, 64), Color.white, rate, size, wind, Big.Toon("Paint", "FFFFFF", null, 0f, 0f, 9f, 0.45f, 0.55f), 11f, 0.9f);
                var main = ps.main; main.startRotation3D = true;
                var turn = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f); main.startRotationX = turn; main.startRotationY = turn; main.startRotationZ = turn;
                var spin = ps.rotationOverLifetime; spin.enabled = true; spin.separateAxes = true;
                spin.x = new ParticleSystem.MinMaxCurve(-2.4f, 2.4f); spin.y = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f); spin.z = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);
                var shades = new Gradient { mode = GradientMode.Fixed };
                shades.SetKeys(tones.Select((tone, i) => new GradientColorKey(Kit.Hex(tone), (i + 1f) / tones.Length)).ToArray(), new[] { new GradientAlphaKey(1f, 0f) });
                main.startColor = new ParticleSystem.MinMaxGradient(shades) { mode = ParticleSystemGradientMode.RandomColor };
                var fade = ps.colorOverLifetime; fade.enabled = false;
                var grow = ps.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.08f, 1f), new Keyframe(0.92f, 1f), new Keyframe(1f, 0f)));
                var renderer = ps.GetComponent<ParticleSystemRenderer>(); renderer.renderMode = ParticleSystemRenderMode.Mesh; renderer.mesh = leaf; renderer.enableGPUInstancing = false; renderer.alignment = ParticleSystemRenderSpace.World;
            }
            Mesh leafy = FallingLeaf(), petal = FallingPetal();

            Leaves("plain", "꽃잎", 5f, 0.17f, V(0.9f, -0.75f, 0.35f), petal, "FFC2D6", "FFE1EA", "FFF4F0");
            Leaves("earth", "낙엽", 13f, 0.36f, V(0.8f, -1.1f, 0.4f), leafy, "E08A2C", "C9502A", "F0B43C", "9C5A2A");
            Leaves("pen", "마른 잎", 4f, 0.3f, V(1.1f, -0.8f, 0.2f), leafy, "8E8494", "B9A6B8", "6F6672");
            Air("pen", "먼지", V(0, 1f, 0), V(60, 9, 60), Kit.Hex("D8CCDA").Alpha(0.5f), 12f, 0.16f, V(0.5f, 0.05f, 0.2f), dot, 8f);
            Air("mount", "눈", V(0, 9f, 0), V(64, 12, 64), Color.white, 130f, 0.17f, V(0.9f, -1.9f, 0.5f), dot, 9f, 0.7f);
            Air("mount", "눈보라", V(0, 2f, 0), V(64, 5, 64), Kit.Hex("E2ECFF").Alpha(0.2f), 5f, 5f, V(3.2f, -0.2f, 1.4f), soft, 6f);
            Air("fire", "불티", V(0, -2f, 0), V(60, 5, 60), Kit.Hex("FF8A34"), 24f, 0.13f, V(0.6f, 1.5f, 0.3f), hot, 6f, 1.1f);
            Air("fire", "재", V(0, 9f, 0), V(64, 10, 64), Kit.Hex("5E5560").Alpha(0.85f), 34f, 0.13f, V(0.8f, -0.9f, 0.4f), dot, 10f, 0.8f);
            Air("swamp", "반딧불", V(0, 0.5f, 0), V(56, 5, 56), Kit.Hex("C8FF6A"), 9f, 0.22f, V(0.1f, 0.12f, 0.05f), firefly, 8f, 1.2f);
            Air("swamp", "늪 안개", V(0, -0.5f, 0), V(60, 3, 60), Kit.Hex("93B070").Alpha(0.22f), 3.4f, 9f, V(0.5f, 0.02f, 0.2f), soft, 10f);
            Air("desert", "모래바람", V(0, 1.5f, 0), V(64, 6, 64), Kit.Hex("F4D79A").Alpha(0.6f), 40f, 0.13f, V(5.2f, 0.05f, 1.2f), dot, 5f, 0.6f);
            Air("desert", "모래 물결", V(0, 0f, 0), V(64, 3, 64), Kit.Hex("F0CE90").Alpha(0.14f), 3f, 6f, V(4.6f, 0.05f, 1f), soft, 6f);
            Air("wind", "민들레 홀씨", V(0, 2f, 0), V(60, 9, 60), Color.white, 13f, 0.2f, V(2.8f, 0.25f, 0.8f), dot, 8f, 1f);
            {
                var line = Air("wind", "바람결", V(0, 3f, 0), V(60, 9, 60), Color.white.Alpha(0.3f), 3f, 0.1f, V(9f, 0.4f, 2.6f), dot, 1.8f, 0.3f).GetComponent<ParticleSystemRenderer>();
                line.renderMode = ParticleSystemRenderMode.Stretch; line.lengthScale = 60f; line.velocityScale = 0f;
            }
            Air("coral", "물보라", V(0, 0.5f, 0), V(60, 6, 60), Kit.Hex("E8FFFF").Alpha(0.8f), 9f, 0.13f, V(0.9f, 0.3f, 0.3f), dot, 6f);
            Air("lake", "물안개", V(0, -0.5f, 0), V(60, 3, 60), Kit.Hex("DDF2F4").Alpha(0.16f), 2.6f, 9f, V(0.6f, 0.03f, 0.2f), soft, 10f);
            Air("lake", "물빛", V(0, 1f, 0), V(56, 7, 56), Kit.Hex("D8FBFF").Alpha(0.8f), 8f, 0.14f, V(0.2f, 0.15f, 0.1f), dot, 7f);
            Air("undersea", "부유물", V(0, 0, 0), V(44, 20, 44), Kit.Hex("D6FBFF").Alpha(0.55f), 34f, 0.09f, V(0.12f, 0.1f, 0.05f), dot, 9f);
            places.gameObject.AddComponent<RegionWeather>().airs = airs.ToArray();
        }

        static void MapPicture()
        {
            foreach (var view in Object.FindObjectsByType<MapView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bool whole = view.metres <= 0f;
                var like = AssetDatabase.LoadAssetAtPath<Material>($"Assets/RYU/Materials/{(whole ? "FullMap" : "MiniMap")}.mat");
                view.map.material = Big.Material(whole ? "BigFullMap" : "BigMiniMap", "Map", m =>
                {
                    m.CopyPropertiesFromMaterial(like);
                    m.SetTexture("_Ground", Big.Map("BigAtlas", true));
                    m.SetFloat("_Illustrated", 1f);
                    m.SetTexture("_Depth", Big.Map("BigDepth", false));
                });
                PrefabUtility.RecordPrefabInstancePropertyModifications(view.map);
                // 맵이 정사각형이라 전체 지도도 정사각형으로 맞춘다
                if (whole) { view.map.rectTransform.sizeDelta = new Vector2(960f * WorldLayout.Size.x / WorldLayout.Size.y, 960f); PrefabUtility.RecordPrefabInstancePropertyModifications(view.map.rectTransform); }
            }
        }

        static Mesh FallingLeaf() => Blade("Falling Leaf", 0.3f, 0.09f);
        static Mesh FallingPetal() => Blade("Falling Petal", 0.36f, 0.13f);

        // 날리는 잎 한 장. 정점 색을 넣으면 입자 색과 섞이며 검게 나와서 넣지 않는다
        static Mesh Blade(string name, float wide, float fold) => Big.Mesh(name, () =>
        {
            var line = new[] { V(0, 0, -0.5f), V(-wide, fold, -0.12f), V(-wide * 0.8f, fold, 0.2f), V(0, 0.03f, 0.5f), V(wide * 0.8f, fold, 0.2f), V(wide, fold, -0.12f) };
            var hub = V(0, 0, 0.02f);
            var points = new List<Vector3>(); var faces = new List<int>();
            foreach (bool back in new[] { false, true })
                for (int i = 0; i < line.Length; i++)
                {
                    int k = points.Count; points.AddRange(new[] { hub, line[i], line[(i + 1) % line.Length] });
                    faces.AddRange(back ? new[] { k, k + 2, k + 1 } : new[] { k, k + 1, k + 2 });
                }
            var mesh = new Mesh { vertices = points.ToArray(), triangles = faces.ToArray(), uv = new Vector2[points.Count] };
            mesh.RecalculateNormals();
            return mesh;
        });
    }
}
