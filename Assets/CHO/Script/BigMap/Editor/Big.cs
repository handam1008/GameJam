using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TinyWorld
{
    /// <summary>큰 맵이 쓰는 그림, 재질, 모양을 Assets/CHO 아래에 저장한다. 다시 만들면 같은 파일을 고쳐 쓴다.</summary>
    static class Big
    {
        public const string Assets = "Assets/CHO/Asset/BigMap";
        public const string Mats = "Assets/CHO/Met/BigMap";
        static readonly HashSet<string> written = new HashSet<string>();

        public static void Begin()
        {
            written.Clear();
            foreach (var folder in new[] { Assets, Mats, Assets + "/Meshes", Assets + "/Prefabs", Assets + "/Textures" }) Directory.CreateDirectory(folder);
        }

        static T Save<T>(string path, Func<T> create) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null && written.Contains(path)) return existing;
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

        // 점이나 방향이 숫자가 아니면 부딪히지 않고 검게 보이므로 바로 알린다
        static Mesh Sound(string name, Mesh mesh)
        {
            bool Broken(Vector3 v) => !float.IsFinite(v.x + v.y + v.z);
            int points = mesh.vertices.Count(Broken), normals = mesh.normals.Count(Broken);
            if (points + normals > 0) Debug.LogError($"깨진 메시 {name}: 점 {points}개, 방향 {normals}개");
            return mesh;
        }

        public static Mesh Mesh(string name, Func<Mesh> shape)
        {
            Mesh create() => Sound(name, shape());
            string path = $"{Assets}/Meshes/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null || written.Contains(path)) return Save(path, create);
            // 이미 있는 메시는 내용만 바꿔 넣어야 화면에 바로 보인다
            written.Add(path);
            var fresh = create();
            using (var from = UnityEngine.Mesh.AcquireReadOnlyMeshData(fresh))
            {
                var all = UnityEngine.Mesh.AllocateWritableMeshData(1);
                var source = from[0];
                var to = all[0];
                to.SetVertexBufferParams(fresh.vertexCount, fresh.GetVertexAttributes());
                for (int i = 0; i < source.vertexBufferCount; i++) to.GetVertexData<byte>(i).CopyFrom(source.GetVertexData<byte>(i));
                int count = 0;
                for (int i = 0; i < fresh.subMeshCount; i++) count = Mathf.Max(count, fresh.GetSubMesh(i).indexStart + fresh.GetSubMesh(i).indexCount);
                to.SetIndexBufferParams(count, fresh.indexFormat);
                if (fresh.indexFormat == IndexFormat.UInt16) to.GetIndexData<ushort>().CopyFrom(source.GetIndexData<ushort>());
                else to.GetIndexData<uint>().CopyFrom(source.GetIndexData<uint>());
                to.subMeshCount = fresh.subMeshCount;
                for (int i = 0; i < fresh.subMeshCount; i++) to.SetSubMesh(i, fresh.GetSubMesh(i), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
                UnityEngine.Mesh.ApplyAndDisposeWritableMeshData(all, existing);
            }
            existing.bounds = fresh.bounds;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(fresh);
            return existing;
        }

        public static Material Material(string name, string shader, Action<Material> setup) => Save($"{Mats}/{name}.mat", () =>
        {
            var material = new Material(Shader.Find("TinyWorld/" + shader));
            setup(material);
            // 풀처럼 한꺼번에 그리는 데 쓰던 재질이면 그 설정을 잇는다
            var before = AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/{name}.mat");
            if (before != null && before.enableInstancing) material.enableInstancing = true;
            return material;
        });

        public static GameObject Prefab(string name, Action<Transform> build) => PrefabAt($"{Assets}/Prefabs/{name}.prefab", build);

        public static GameObject PrefabAt(string path, Action<Transform> build)
        {
            if (!written.Add(path)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                // 이미 있으면 속만 갈아 끼운다. 뿌리가 그대로라 씬에 놓인 자리와 방향이 남는다
                var old = PrefabUtility.LoadPrefabContents(path);
                foreach (var child in old.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
                // 문이 방을 가리키고 있어서 방의 정보는 지우지 않고 다시 쓴다
                foreach (var part in old.GetComponents<Component>().Where(c => !(c is Transform || c is HouseRoom)).Reverse().ToArray()) Object.DestroyImmediate(part);
                build(old.transform);
                var kept = PrefabUtility.SaveAsPrefabAsset(old, path);
                PrefabUtility.UnloadPrefabContents(old);
                return kept;
            }
            var go = new GameObject(Path.GetFileNameWithoutExtension(path));
            build(go.transform);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        public static Color Hex(string code)
        {
            ColorUtility.TryParseHtmlString("#" + code, out var color);
            return color;
        }

        public static Texture Picture(string name) => AssetDatabase.LoadAssetAtPath<Texture>($"Assets/RYU/Nature/Textures/{name}.png");

        /// <summary>기본 재질. layer를 주면 사진 질감(4 바위, 6 나무, 7 돌, 3 포장, 0 풀, 9 거친 벽)을 입힌다.</summary>
        public static Material Toon(string name, string color, string top = null, float topAmount = 0.75f, float glow = 0f, float layer = -1f, float scale = 0.35f, float grain = 1f, float from = -0.1f, float to = 0.42f) => Material(name, "Toon", m =>
        {
            Color paint = Hex(color);
            m.SetColor("_BaseColor", paint);
            if (top != null)
            {
                m.SetColor("_TopColor", Hex(top).Alpha(topAmount));
                m.SetVector("_TopRange", new Vector2(from, to));
            }
            m.SetColor("_EmissionColor", paint.Bright(glow).Alpha(1f));
            if (layer < 0f) return;
            TinyWorldAssets.Grain(m, layer, scale, grain);
        });

        /// <summary>스스로 빛나는 색. 바탕을 어둡게 두어 하얗게 뜨지 않는다.</summary>
        public static Material Shine(string name, string color, float body, float glow, bool painted = false) => Material(name, "Toon", m =>
        {
            Color paint = Hex(color);
            m.SetColor("_BaseColor", painted ? Color.white : (paint * body).Alpha(1f));
            // [HDR] 색이라 선형 값을 그대로 넣는다
            m.SetColor("_EmissionColor", (paint.linear * glow).Alpha(1f));
        });

        public static Material Glow(string name, int shape, float intensity, Color color, float opacity = 1f, bool additive = false) => Material(name, "Glow", m =>
        {
            m.SetColor("_Color", color.Bright(intensity).Alpha(opacity));
            m.SetFloat("_Shape", shape);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        });

        public static Material Leaf(string name, string picture, string root, string tip, float sway, float glow) => Material(name, "Leaf", m =>
        {
            m.SetTexture("_BaseMap", Picture(picture));
            m.SetColor("_RootColor", Hex(root));
            m.SetColor("_TipColor", Hex(tip));
            m.SetFloat("_Sway", sway);
            m.SetFloat("_Glow", glow);
            m.enableInstancing = true;
        });

        /// <summary>이어 붙여 쓰는 무늬 (용암)</summary>
        public static Texture2D Tile(string name)
        {
            string path = $"{Assets}/Textures/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.sRGBTexture || importer.anisoLevel != 8 || importer.wrapMode != TextureWrapMode.Repeat)
            {
                importer.sRGBTexture = false;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 8;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Texture2D Map(string name, bool color)
        {
            string path = $"{Assets}/Textures/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.maxTextureSize != 4096 || importer.sRGBTexture != color || importer.anisoLevel != 4 || importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.sRGBTexture = color;
                importer.alphaIsTransparency = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 4096;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 4;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
