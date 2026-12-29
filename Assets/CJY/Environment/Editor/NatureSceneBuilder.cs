using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TinyWorld;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CJY.Nature.Editor
{
    /// <summary>Only changes the CJY scene and assets owned by its Environment folder.</summary>
    public static class NatureSceneBuilder
    {
        public const string ScenePath = "Assets/CJY/TinyWorld.unity";
        public const string Root = "Assets/CJY/Environment";
        const string ToonName = "CJY/Nature/Faceted Toon";
        const string GroundName = "CJY/Nature/Faceted Ground";
        const string WaterName = "CJY/Nature/Original Water Cartoon";
        const string AccentName = "CJY Nature Accents";

        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture> Textures = new Dictionary<string, Texture>();
        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        static readonly List<ModelFit> ModelFits = new List<ModelFit>();
        static Report report;

        [Serializable]
        public class ModelFit
        {
            public string kind;
            public string source;
            public Vector3 rawSize;
            public Vector3 orientedSize;
            public Vector3 targetSize;
            public Vector3 resultSize;
            public float scale;
            public float transformDeterminant;
        }

        [Serializable]
        public class Report
        {
            public string scene;
            public string unityVersion;
            public string createdUtc;
            public int floraKinds;
            public int packKinds;
            public int materials;
            public int textures;
            public int lodMeshes;
            public int architectureRenderers;
            public int botanicalClusters;
            public int botanicalObjects;
            public int shaderGraphObjects;
            public bool groundMap;
            public bool waterDepthMap;
            public bool terrainUnchanged;
            public TerrainIntegrity.Signature terrainBefore;
            public TerrainIntegrity.Signature terrainAfter;
            public ModelFit[] modelFits;
            public string[] errors;
        }

        [MenuItem("CJY/Nature/Repair from original TinyWorld background")]
        public static void RepairFromOriginal()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before repairing the CJY scene.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save open scenes before repairing the CJY background.");
            const string original = Root + "/Backup/TinyWorld.before-nature.unity.txt";
            if (!File.Exists(original)) throw new FileNotFoundException("The original CJY scene backup is missing.", original);
            string target = Path.GetFullPath(ScenePath);
            string allowed = Path.GetFullPath(Application.dataPath + "/CJY/TinyWorld.unity");
            if (!string.Equals(target, allowed, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Repair target must be the existing CJY TinyWorld scene.");
            string broken = Root + "/Backup/TinyWorld.before-repair." + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".unity.txt";
            File.Copy(target, broken, false);
            File.Copy(original, target, true);
            AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Apply();
        }

        [MenuItem("CJY/Nature/Apply low-poly background to TinyWorld")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before editing the CJY scene.");
            if (!Application.isBatchMode)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    var opened = SceneManager.GetSceneAt(i);
                    if (opened.isDirty)
                        throw new InvalidOperationException("Save open scenes before applying the CJY background.");
                }

            EnsureFolders();
            BackupScene();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            RequireShader(ToonName);
            RequireShader(GroundName);
            RequireShader(WaterName);
            PrepareModels();
            Materials.Clear();
            Textures.Clear();
            Meshes.Clear();
            ModelFits.Clear();
            report = new Report { scene = ScenePath, unityVersion = Application.unityVersion, createdUtc = DateTime.UtcNow.ToString("o") };

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var field = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Field");
            if (field == null) throw new InvalidOperationException("Expected Field root is missing in the CJY scene.");
            report.terrainBefore=TerrainIntegrity.Capture(field);

            RemapFlora(field);
            RemapGround(field);
            RemapWater(field);
            RemapGrass(field);
            // Retain existing structures, outlines, landmarks and interactive props.
            BuildAccents(field);
            NatureFinish.Bake(field.GetComponentInChildren<WorldFlora>(true));
            report.terrainAfter=TerrainIntegrity.Capture(field);
            TerrainIntegrity.AssertUnchanged(report.terrainBefore,report.terrainAfter);
            report.terrainUnchanged=true;

            report.materials = Materials.Count;
            report.textures = Textures.Count;
            report.lodMeshes = Meshes.Count;
            report.modelFits = ModelFits.ToArray();
            report.errors = Validate(field).ToArray();
            if (report.errors.Length > 0)
            {
                WriteReport();
                throw new InvalidOperationException("CJY nature validation failed: " + string.Join("; ", report.errors));
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Unity could not save the CJY TinyWorld scene.");
            WriteReadme();
            WriteReport();
            Debug.Log("CJY nature background saved: " + JsonUtility.ToJson(report));
        }

        static void EnsureFolders()
        {
            foreach (var folder in new[] { Root, Root + "/Models", Root + "/Textures", Root + "/Materials", Root + "/Meshes", Root + "/Backup" })
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
                    AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
                }
        }

        static Shader RequireShader(string name)
        {
            var shader = Shader.Find(name);
            if (shader == null) throw new InvalidOperationException("Required shader is missing: " + name);
            return shader;
        }

        static void BackupScene()
        {
            var backup = Root + "/Backup/TinyWorld.before-nature.unity.txt";
            if (!File.Exists(backup)) File.Copy(ScenePath, backup);
        }

        static void PrepareModels()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Root + "/Models" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;
                bool changed = !Mathf.Approximately(importer.globalScale, 1f) || !importer.bakeAxisConversion || !importer.isReadable ||
                    importer.importAnimation || importer.importCameras || importer.importLights ||
                    importer.materialImportMode != ModelImporterMaterialImportMode.ImportStandard || importer.materialLocation != ModelImporterMaterialLocation.InPrefab ||
                    importer.importNormals != ModelImporterNormals.Import;
                if (!changed) continue;
                importer.globalScale = 1f;
                importer.bakeAxisConversion = true;
                importer.isReadable = true;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                importer.importNormals = ModelImporterNormals.Import;
                importer.SaveAndReimport();
            }
        }

        static void RemapFlora(GameObject field)
        {
            var flora = field.GetComponentInChildren<WorldFlora>(true);
            if (flora == null || flora.kinds == null) throw new InvalidOperationException("CJY Field/Flora has no kinds.");
            bool enabled = flora.enabled;
            flora.enabled = false;
            foreach (var kind in flora.kinds)
            {
                if (kind == null || kind.mesh == null) throw new InvalidOperationException("Flora contains a missing mesh.");
                report.floraKinds++;
                var oldMesh = kind.mesh;
                var model = kind.name.Split('/')[0];
                var alias = kind.name.Contains("/") ? PackAlias(model, kind.name.Split('/')[1]) : null;
                if (alias != null)
                {
                    var path = Root + "/Models/" + alias + ".fbx";
                    var imported = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToArray();
                    if (imported.Length == 0) throw new FileNotFoundException("The supplied nature pack model is missing.", path);
                    var rawMesh = imported.First();
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var importedRenderer = prefab.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.GetComponent<MeshFilter>()?.sharedMesh == rawMesh);
                    if (importedRenderer == null) throw new InvalidOperationException("No renderer owns imported mesh " + path);
                    var rawMaterials = importedRenderer.sharedMaterials;
                    var originals = kind.materials;
                    kind.mesh = FitPackMesh(rawMesh, oldMesh, model, alias, importedRenderer.transform.localToWorldMatrix);
                    kind.materials = Enumerable.Range(0, rawMesh.subMeshCount)
                        .Select(i => PackMaterial(originals, i < rawMaterials.Length ? rawMaterials[i] : null, kind.name, i)).ToArray();
                    kind.farMesh = kind.mesh;
                    report.packKinds++;
                }
                else
                {
                    var oldFar = kind.farMesh;
                    kind.mesh = CopyMesh(oldMesh, model);
                    kind.farMesh = oldFar == null ? null : oldFar == oldMesh ? kind.mesh : CopyMesh(oldFar, "Far_" + model);
                    kind.materials = kind.materials.Select(m => ToonMaterial(m, false)).ToArray();
                }
            }
            EditorUtility.SetDirty(flora);
            flora.enabled = enabled;
        }

        static string PackAlias(string model, string palette)
        {
            var tail = model.Split('_').Last();
            if (model.StartsWith("Pine_", StringComparison.Ordinal)) return "PineTree_" + tail;
            if (model.StartsWith("DeadTree_", StringComparison.Ordinal)) return "CommonTree_Dead_" + tail;
            if (model.StartsWith("TwistedTree_", StringComparison.Ordinal)) return "Willow_" + tail;
            if (model == "Bush_Common_Flowers") return "BushBerries_1";
            if (model == "Bush_Common") return "Bush_1";
            if (model == "Fern_1") return "Plant_3";
            if (model == "Plant_1_Big") return "Plant_4";
            if (model.StartsWith("Flower_", StringComparison.Ordinal)) return "Flowers";
            if (model.StartsWith("Rock_Medium_", StringComparison.Ordinal)) return palette == "Moss" ? "Rock_Moss_" + tail : "Rock_" + tail;
            if (model.StartsWith("Pebble_", StringComparison.Ordinal)) return "Rock_" + tail;
            // The supplied pack has no mushroom. Keep the map's mushroom shape rather
            // than changing its meaning to a stump, while copying the mesh into CJY.
            if (model == "Mushroom_Common") return null;
            return model;
        }

        static Mesh FitPackMesh(Mesh source, Mesh original, string model, string alias, Matrix4x4 importedToWorld)
        {
            var label = "Pack_" + alias + "_Fit_" + model + "_UprightV2";
            var path = Root + "/Meshes/" + Safe(label) + ".asset";
            var key = "fit:" + alias + ":" + model;
            if (Meshes.TryGetValue(key, out var ready)) return ready;
            // A Mesh subasset does not contain its FBX hierarchy's axis/unit transform.
            // Bake the complete imported renderer matrix before measuring or instancing.
            var vertices = source.vertices;
            var bounds = new Bounds(importedToWorld.MultiplyPoint3x4(vertices[0]), Vector3.zero);
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = importedToWorld.MultiplyPoint3x4(vertices[i]);
                bounds.Encapsulate(vertices[i]);
            }
            bool horizontal = model.StartsWith("Rock_", StringComparison.Ordinal) || model.StartsWith("Pebble_", StringComparison.Ordinal);
            Vector3 targetSize = original.bounds.size;
            float scale = horizontal ? Mathf.Max(targetSize.x, targetSize.z) / Mathf.Max(0.001f, Mathf.Max(bounds.size.x, bounds.size.z)) :
                targetSize.y / Mathf.Max(0.001f, bounds.size.y);
            if (float.IsNaN(scale) || float.IsInfinity(scale) || scale <= 0f)
                throw new InvalidOperationException("Invalid transformed model bounds: " + alias);
            Vector3 pivot = importedToWorld.MultiplyPoint3x4(Vector3.zero);
            Vector3 offset = new Vector3(pivot.x, bounds.min.y, pivot.z);
            float heightCorrection=horizontal ? targetSize.y/Mathf.Max(0.001f,bounds.size.y*scale) : 1f;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i]=(vertices[i]-offset)*scale;
                vertices[i].y*=heightCorrection;
            }

            var rebuilt = Object.Instantiate(source);
            rebuilt.name = label;
            rebuilt.hideFlags = HideFlags.None;
            rebuilt.vertices = vertices;
            Matrix4x4 normalMatrix = importedToWorld.inverse.transpose;
            var normals = source.normals;
            if (normals.Length == vertices.Length)
            {
                for (int i = 0; i < normals.Length; i++)
                {
                    Vector3 n=normalMatrix.MultiplyVector(normals[i]);
                    n.y/=Mathf.Max(0.001f,heightCorrection);
                    normals[i]=n.normalized;
                }
                rebuilt.normals = normals;
            }
            var tangents = source.tangents;
            float handedness = importedToWorld.determinant < 0f ? -1f : 1f;
            if (tangents.Length == vertices.Length)
            {
                for (int i = 0; i < tangents.Length; i++)
                {
                    Vector3 direction = importedToWorld.MultiplyVector(new Vector3(tangents[i].x, tangents[i].y, tangents[i].z));
                    direction.y*=heightCorrection;
                    direction.Normalize();
                    tangents[i] = new Vector4(direction.x, direction.y, direction.z, tangents[i].w * handedness);
                }
                rebuilt.tangents = tangents;
            }
            if (handedness < 0f)
                for (int submesh = 0; submesh < rebuilt.subMeshCount; submesh++)
                {
                    if (rebuilt.GetTopology(submesh) != MeshTopology.Triangles) continue;
                    var triangles = rebuilt.GetTriangles(submesh);
                    for (int i = 0; i + 2 < triangles.Length; i += 3)
                    {
                        int swap = triangles[i + 1]; triangles[i + 1] = triangles[i + 2]; triangles[i + 2] = swap;
                    }
                    rebuilt.SetTriangles(triangles, submesh, false);
                }
            rebuilt.RecalculateBounds();
            if (normals.Length != vertices.Length) rebuilt.RecalculateNormals();

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { mesh = rebuilt; AssetDatabase.CreateAsset(mesh, path); }
            else { EditorUtility.CopySerialized(rebuilt, mesh); Object.DestroyImmediate(rebuilt); EditorUtility.SetDirty(mesh); }
            ModelFits.Add(new ModelFit { kind = model, source = alias, rawSize = source.bounds.size,
                orientedSize = bounds.size, targetSize = targetSize, resultSize = mesh.bounds.size,
                scale = scale, transformDeterminant = importedToWorld.determinant });
            Meshes[key] = mesh;
            return mesh;
        }

        static Material PackMaterial(Material[] sources, Material imported, string kind, int slot)
        {
            string rawName = imported == null ? "slot" + slot : imported.name;
            string lower = rawName.ToLowerInvariant();
            bool wood = lower.Contains("wood") || lower.Contains("bark") || lower.Contains("brown");
            bool rock = lower.Contains("rock") || lower.Contains("stone") || lower.Contains("snow");
            bool leaves = lower.Contains("green") || lower.Contains("leaf") || lower.Contains("leaves");
            bool petals = !wood && !rock && !leaves;
            // 이끼 낀 돌과 버섯 갓은 이름에 Green이 있어도 잎이 아니다. 카메라 앞에서 비쳐 보이는 것은 잎뿐이다
            bool foliage = leaves && !kind.StartsWith("Rock_", StringComparison.Ordinal) && !kind.StartsWith("Mushroom", StringComparison.Ordinal);
            bool closedGeometry=kind.StartsWith("CommonTree",StringComparison.Ordinal) || kind.StartsWith("Pine_",StringComparison.Ordinal)
                || kind.StartsWith("DeadTree",StringComparison.Ordinal) || kind.StartsWith("TwistedTree",StringComparison.Ordinal)
                || kind.StartsWith("Bush_",StringComparison.Ordinal) || kind.StartsWith("Rock_",StringComparison.Ordinal)
                || kind.StartsWith("Pebble_",StringComparison.Ordinal);
            Material source = sources.FirstOrDefault(m => m != null && (
                wood && (m.name.Contains("Bark") || m.name.Contains("Wood")) ||
                rock && (m.name.Contains("Rock") || m.name.Contains("Stone") || m.name.Contains("Path")) ||
                leaves && (m.name.Contains("Common_") || m.name.Contains("Pine_") || m.name.Contains("Twisted_") || m.name.Contains("Bush_") || m.name.Contains("Leaves")) ||
                petals && m.name.Contains("Flowers")));
            string key = "pack:" + kind + ":" + rawName;
            if (Materials.TryGetValue(key, out var ready)) return ready;
            string path = Root + "/Materials/Pack_" + Safe(kind) + "_" + Safe(rawName) + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null && sources.Any(m => m == material))
            {
                SetFloat(material, "_NearCut", foliage ? 1f : 0f);
                SetFloat(material, "_FacetStrength", 1f);
                EditorUtility.SetDirty(material);
                Materials[key] = material;
                return material;
            }
            if (material == null) { material = new Material(RequireShader(ToonName)); AssetDatabase.CreateAsset(material, path); }
            material.shader = RequireShader(ToonName);
            material.shaderKeywords = Array.Empty<string>();
            material.enableInstancing = true;
            Color color = wood ? Hex("9D795E") : rock ? Hex("9CA999") : leaves ? Hex("78B66E") : Hex("E7BA75");
            if (source != null && source.HasProperty("_BaseColor"))
            {
                color = source.GetColor("_BaseColor");
                if (!leaves && source.HasProperty("_BaseMap") && source.GetTexture("_BaseMap") != null) color *= AverageColor(source.GetTexture("_BaseMap"));
                else if (leaves && color.r > 0.95f && color.g > 0.95f && color.b > 0.95f) color = Hex("75B974");
            }
            if (petals)
            {
                if (lower.Contains("cyan")) color = Hex("7ACFC0");
                else if (lower.Contains("pink")) color = Hex("EEA4B7");
                else if (lower.Contains("yellow")) color = Hex("F3CE71");
                else if (lower.Contains("berry")) color = Hex("E78C8C");
            }
            color.a = 1f;
            SetColor(material, "_BaseColor", color);
            SetColor(material, "_ShadowColor", new Color(0.53f, 0.61f, 0.65f));
            material.SetTexture("_BaseMap", null);
            SetFloat(material, "_TextureStrength", 0f);
            SetFloat(material, "_AlphaClip", 0f);
            SetFloat(material, "_FacetStrength", 1f);
            SetFloat(material, "_Cull", closedGeometry ? 2f : 0f);
            SetFloat(material, "_UseVertexColor", 0f);
            SetFloat(material, "_Bands", 3f);
            SetFloat(material, "_BandSoftness", 0.018f);
            SetFloat(material, "_AmbientStrength", 0.28f);
            SetFloat(material, "_ShadowStrength", leaves ? 0.25f : 0.4f);
            SetFloat(material, "_RimStrength", 0.045f);
            SetFloat(material, "_UseTopColor", 0f);
            if (source != null && source.HasProperty("_TopColor") && leaves)
            {
                var top = source.GetColor("_TopColor");
                SetColor(material, "_TopColor", top);
                SetFloat(material, "_UseTopColor", top.a > 0f ? 1f : 0f);
                if (source.HasProperty("_TopRange") && material.HasProperty("_TopRange")) material.SetVector("_TopRange", source.GetVector("_TopRange"));
            }
            SetFloat(material, "_Sway", 0f);
            SetFloat(material, "_NearCut", foliage ? 1f : 0f);
            material.renderQueue = (int)RenderQueue.Geometry;
            EditorUtility.SetDirty(material);
            Materials[key] = material;
            return material;
        }

        static Mesh CopyMesh(Mesh source, string label)
        {
            var key = AssetDatabase.GetAssetPath(source) + ":" + source.name;
            if (Meshes.TryGetValue(key, out var existing)) return existing;
            var path = Root + "/Meshes/" + Safe(label) + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = Object.Instantiate(source);
                mesh.name = label;
                mesh.hideFlags = HideFlags.None;
                AssetDatabase.CreateAsset(mesh, path);
            }
            Meshes[key] = mesh;
            return mesh;
        }

        static Material ToonMaterial(Material source, bool grass)
        {
            if (source == null) throw new InvalidOperationException("The source environment material is missing.");
            var sourcePath = AssetDatabase.GetAssetPath(source);
            var key = sourcePath + ":" + source.name + (grass ? ":grass" : "");
            if (Materials.TryGetValue(key, out var existing)) return existing;
            bool solidCrown = IsSolidCrown(source.name);
            if (sourcePath.StartsWith(Root + "/Materials/", StringComparison.Ordinal) && source.shader.name == ToonName)
            {
                if (solidCrown)
                {
                    SetFloat(source, "_AlphaClip", 0f);
                    SetFloat(source, "_TextureStrength", 0f);
                    SetFloat(source, "_FacetStrength", 1f);
                    source.SetTexture("_BaseMap", null);
                    source.renderQueue = (int)RenderQueue.Geometry;
                    EditorUtility.SetDirty(source);
                }
                Materials[key] = source;
                return source;
            }
            var path = Root + "/Materials/" + Safe(source.name) + (grass ? "_Grass" : "") + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(RequireShader(ToonName));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = RequireShader(ToonName);
            material.CopyPropertiesFromMaterial(source);
            material.shaderKeywords = Array.Empty<string>();
            material.name = Path.GetFileNameWithoutExtension(path);
            material.enableInstancing = true;
            material.SetShaderPassEnabled("SRPDefaultUnlit", true);
            bool clip = !solidCrown && source.IsKeywordEnabled("_CUTOUT");
            var texture = source.HasProperty("_BaseMap") ? source.GetTexture("_BaseMap") : null;
            if (texture != null && !solidCrown) material.SetTexture("_BaseMap", CopyTexture(texture));
            if (solidCrown) material.SetTexture("_BaseMap", null);
            var color = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : Color.white;
            float textureStrength = solidCrown ? 0f : clip || grass ? 1f : 0.3f;
            if (!solidCrown && !clip && !grass && texture != null)
            {
                var average = AverageColor(texture);
                color.r *= average.r / Mathf.Lerp(1f, average.r, textureStrength);
                color.g *= average.g / Mathf.Lerp(1f, average.g, textureStrength);
                color.b *= average.b / Mathf.Lerp(1f, average.b, textureStrength);
            }
            SetColor(material, "_BaseColor", color);
            SetColor(material, "_ShadowColor", source.HasProperty("_ShadowTint") ? source.GetColor("_ShadowTint") : new Color(0.53f, 0.59f, 0.67f));
            SetFloat(material, "_TextureStrength", textureStrength);
            SetFloat(material, "_FacetStrength", grass || clip ? 0f : 1f);
            SetFloat(material, "_AlphaClip", clip ? 1f : 0f);
            SetFloat(material, "_Cutoff", 0.5f);
            SetFloat(material, "_Cull", (float)CullMode.Off);
            SetFloat(material, "_UseVertexColor", grass ? 1f : 0f);
            SetFloat(material, "_Bands", 3f);
            SetFloat(material, "_BandSoftness", 0.018f);
            SetFloat(material, "_LightBias", 0.05f);
            SetFloat(material, "_ShadowStrength", 0.65f);
            SetFloat(material, "_AmbientStrength", 0.28f);
            SetFloat(material, "_RimStrength", clip || grass ? 0.035f : 0.065f);
            SetFloat(material, "_RimPower", 4f);
            if (source.HasProperty("_TopColor"))
            {
                var top = source.GetColor("_TopColor");
                SetColor(material, "_TopColor", top);
                SetFloat(material, "_UseTopColor", top.a > 0f ? 1f : 0f);
            }
            if (source.HasProperty("_TopRange") && material.HasProperty("_TopRange")) material.SetVector("_TopRange", source.GetVector("_TopRange"));
            if (source.HasProperty("_Sway")) SetFloat(material, "_Sway", source.GetFloat("_Sway"));
            SetFloat(material, "_NearCut", source.IsKeywordEnabled("_NEARCUT") ? 1f : 0f);
            if (source.HasProperty("_EmissionColor")) SetColor(material, "_EmissionColor", source.GetColor("_EmissionColor"));
            material.renderQueue = clip ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry;
            EditorUtility.SetDirty(material);
            Materials[key] = material;
            return material;
        }

        static bool IsSolidCrown(string name) => name.StartsWith("Nature_Common_", StringComparison.Ordinal) ||
            name.StartsWith("Nature_Pine_", StringComparison.Ordinal) || name.StartsWith("Nature_Twisted_", StringComparison.Ordinal) ||
            name.StartsWith("Nature_Bush_", StringComparison.Ordinal);

        static Color AverageColor(Texture texture)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return Color.white;
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(16, 16, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Texture2D readable = null;
            try
            {
                Graphics.Blit(texture, target);
                RenderTexture.active = target;
                readable = new Texture2D(16, 16, TextureFormat.RGBA32, false, true);
                readable.ReadPixels(new Rect(0, 0, 16, 16), 0, 0);
                readable.Apply();
                var average = Color.black;
                var count = 0;
                foreach (var pixel in readable.GetPixels())
                    if (pixel.a > 0.5f) { average += pixel; count++; }
                if (count == 0) return Color.white;
                average /= count;
                var gamma = average.gamma;
                gamma.r = Mathf.Max(gamma.r, 0.08f);
                gamma.g = Mathf.Max(gamma.g, 0.08f);
                gamma.b = Mathf.Max(gamma.b, 0.08f);
                gamma.a = 1f;
                return gamma;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                if (readable != null) Object.DestroyImmediate(readable);
            }
        }

        static Texture CopyTexture(Texture source)
        {
            if (source == null) return null;
            var sourcePath = AssetDatabase.GetAssetPath(source);
            if (string.IsNullOrEmpty(sourcePath)) return source;
            if (sourcePath.StartsWith(Root + "/", StringComparison.Ordinal)) return source;
            if (Textures.TryGetValue(sourcePath, out var already)) return already;
            var targetPath = Root + "/Textures/" + Path.GetFileName(sourcePath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture>(targetPath);
            if (texture == null)
            {
                if (!AssetDatabase.CopyAsset(sourcePath, targetPath)) throw new IOException("Could not copy environment texture " + sourcePath);
                AssetDatabase.ImportAsset(targetPath, ImportAssetOptions.ForceSynchronousImport);
                texture = AssetDatabase.LoadAssetAtPath<Texture>(targetPath);
            }
            var from = AssetImporter.GetAtPath(sourcePath) as TextureImporter;
            var to = AssetImporter.GetAtPath(targetPath) as TextureImporter;
            if (from != null && to != null)
            {
                var settings = new TextureImporterSettings();
                from.ReadTextureSettings(settings);
                to.SetTextureSettings(settings);
                to.textureCompression = TextureImporterCompression.Uncompressed;
                to.maxTextureSize = from.maxTextureSize;
                to.SaveAndReimport();
                texture = AssetDatabase.LoadAssetAtPath<Texture>(targetPath);
            }
            if (texture == null) throw new IOException("Copied texture failed to import: " + targetPath);
            Textures[sourcePath] = texture;
            return texture;
        }

        static void RemapGround(GameObject field)
        {
            var terrain = field.GetComponentInChildren<WorldTerrain>(true);
            if (terrain == null || terrain.material == null) throw new InvalidOperationException("Terrain material missing.");
            var source = terrain.material;
            var ground = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/FacetedGround.mat");
            if (ground == null)
            {
                ground = new Material(RequireShader(GroundName));
                AssetDatabase.CreateAsset(ground, Root + "/Materials/FacetedGround.mat");
            }
            ground.shader = RequireShader(GroundName);
            var map = source.HasProperty("_GroundMap") ? source.GetTexture("_GroundMap") : null;
            if (map == null) throw new InvalidOperationException("Original ground color map missing.");
            ground.SetTexture("_GroundMap", CopyTexture(map));
            ground.SetVector("_MapRect", MapRect());
            SetColor(ground, "_ShadowColor", new Color(0.68f, 0.74f, 0.78f));
            SetColor(ground, "_RockColor", new Color(0.59f, 0.64f, 0.58f));
            if (source.HasProperty("_LavaColor")) SetColor(ground, "_LavaColor", source.GetColor("_LavaColor"));
            SetFloat(ground, "_Bands", 3f);
            SetFloat(ground, "_AmbientStrength", 0.18f);
            SetFloat(ground, "_ShadowStrength", 0.55f);
            SetFloat(ground, "_FacetStrength", 0.4f);
            SetFloat(ground, "_WaterLevel", WorldLayout.WaterLevel);
            bool enabled = terrain.enabled;
            terrain.enabled = false;
            terrain.material = ground;
            terrain.enabled = enabled;
            EditorUtility.SetDirty(ground);
            EditorUtility.SetDirty(terrain);
            report.groundMap = true;
        }

        static void RemapWater(GameObject field)
        {
            var sea = field.transform.Find("Sea");
            if (sea == null) throw new InvalidOperationException("Field/Sea missing.");
            var renderer = sea.GetComponent<MeshRenderer>();
            var source = renderer.sharedMaterial;
            var water = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/OriginalMapCartoonWater.mat");
            if (water == null)
            {
                water = new Material(source);
                AssetDatabase.CreateAsset(water, Root + "/Materials/OriginalMapCartoonWater.mat");
            }
            water.shader = RequireShader(WaterName);
            water.CopyPropertiesFromMaterial(source);
            water.name="OriginalMapCartoonWater";
            var depth = source.HasProperty("_DepthMap") ? source.GetTexture("_DepthMap") : null;
            if (depth == null) throw new InvalidOperationException("Original world depth map missing.");
            water.SetTexture("_DepthMap", CopyTexture(depth));
            water.SetVector("_MapRect", MapRect());
            // Restore the original depth, shore foam, opacity and flow exactly.
            // Only adjust the existing cartoon palette, keeping its authored hue.
            if(source.HasProperty("_ShallowColor")) SetColor(water,"_ShallowColor",Color.Lerp(source.GetColor("_ShallowColor"),Hex("8CD9DC"),0.12f));
            if(source.HasProperty("_DeepColor")) SetColor(water,"_DeepColor",Color.Lerp(source.GetColor("_DeepColor"),Hex("398BD5"),0.12f));
            water.renderQueue = 2950;
            renderer.sharedMaterial = water;
            EditorUtility.SetDirty(water);
            EditorUtility.SetDirty(renderer);
            report.waterDepthMap = true;
        }

        static void RemapGrass(GameObject field)
        {
            var grass = field.GetComponentInChildren<GrassField>(true);
            if (grass == null || grass.material == null) return;
            grass.material = ToonMaterial(grass.material, true);
            EditorUtility.SetDirty(grass);
        }

        static void RemapArchitecture(GameObject field)
        {
            foreach (var renderer in field.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!IsArchitecture(renderer.transform, field.transform) || renderer.GetComponent<TextMesh>() != null) continue;
                bool changed = false;
                var palette = renderer.sharedMaterials;
                for (int i = 0; i < palette.Length; i++)
                {
                    var source = palette[i];
                    if (source == null || source.shader == null || source.shader.name != "TinyWorld/Toon") continue;
                    palette[i] = ToonMaterial(source, false);
                    changed = true;
                }
                if (!changed) continue;
                renderer.sharedMaterials = palette;
                EditorUtility.SetDirty(renderer);
                if (PrefabUtility.IsPartOfPrefabInstance(renderer)) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                report.architectureRenderers++;
            }
        }

        static bool IsArchitecture(Transform item, Transform field)
        {
            bool included = false;
            for (var t = item; t != null && t != field; t = t.parent)
            {
                string name = t.name;
                foreach (var excluded in new[] { "Guardian", "Creature", "Snail", "Player", "Projectile", "Pickup", "Drop", "Egg", "Marker", "Label", "Text", "Sign", "Portal" })
                    if (name.IndexOf(excluded, StringComparison.OrdinalIgnoreCase) >= 0) return false;
                if (t.parent == field && (name == "Base" || name == "Bridges" || name == "Places" || name == "Ambient")) included = true;
            }
            return included;
        }

        static void BuildAccents(GameObject field)
        {
            var old = field.transform.Find(AccentName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var flora = field.GetComponentInChildren<WorldFlora>(true);
            var root = new GameObject(AccentName).transform;
            root.SetParent(field.transform, false);
            var random = new System.Random(14122026);
            float Next(float min, float max) => min + (max - min) * (float)random.NextDouble();
            var flowers = flora.kinds.FirstOrDefault(k => k.name.StartsWith("Flower_3_Group/", StringComparison.Ordinal));
            var fern = flora.kinds.FirstOrDefault(k => k.name.StartsWith("Fern_1/", StringComparison.Ordinal));
            var stone = flora.kinds.FirstOrDefault(k => k.name.StartsWith("Rock_Medium_1/Moss", StringComparison.Ordinal));
            var mushroom = flora.kinds.FirstOrDefault(k => k.name.StartsWith("Mushroom_Common/", StringComparison.Ordinal));
            var pebble = flora.kinds.FirstOrDefault(k => k.name.StartsWith("Pebble_", StringComparison.Ordinal));
            if (flowers == null || fern == null || stone == null || mushroom == null) return;
            for (int attempt = 0; attempt < 100 && report.botanicalClusters < 12; attempt++)
            {
                float angle = Next(0f, Mathf.PI * 2f), radius = Next(16f, 34f);
                var center = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
                if (!ClearAccent(center, 2f)) continue;
                var cluster = new GameObject("Botanical Cluster " + (report.botanicalClusters + 1).ToString("00")).transform;
                cluster.SetParent(root, false);
                cluster.position = WorldLayout.OnGround(center);
                AddAccent(fern, center, Next(0.26f, 0.4f), Next(0f, 360f), cluster);
                for (int j = 0; j < 3; j++)
                {
                    var point = center + new Vector2(Next(-1.2f, 1.2f), Next(-1.2f, 1.2f));
                    if (ClearAccent(point, 0.3f)) AddAccent(flowers, point, Next(0.6f, 0.95f), Next(0f, 360f), cluster);
                }
                var side = center + new Vector2(Next(0.7f, 1.25f), Next(-0.8f, 0.8f));
                if (ClearAccent(side, 0.4f)) AddAccent(report.botanicalClusters % 2 == 0 ? mushroom : stone, side, Next(0.32f, 0.5f), Next(0f, 360f), cluster);
                if (pebble != null)
                {
                    var point = center + new Vector2(Next(-1.4f, -0.8f), Next(-0.8f, 0.8f));
                    if (ClearAccent(point, 0.2f))
                    {
                        var graphPebble = AddAccent(pebble, point, Next(0.7f, 1f), Next(0f, 360f), cluster);
                        graphPebble.sharedMaterial = GraphPebble();
                        report.shaderGraphObjects++;
                    }
                }
                report.botanicalClusters++;
            }
        }

        static bool ClearAccent(Vector2 point, float radius)
        {
            if (point.magnitude < 12f || !WorldLayout.CanStand(point.x, point.y)) return false;
            for (int i = 0; i < 8; i++)
            {
                var offset = new Vector2(Mathf.Cos(i * Mathf.PI / 4f), Mathf.Sin(i * Mathf.PI / 4f)) * radius;
                if (WorldLayout.SurfaceAt(point.x + offset.x, point.y + offset.y) != Surface.Ground) return false;
            }
            return WorldLayout.SurfaceAt(point.x, point.y) == Surface.Ground;
        }

        static MeshRenderer AddAccent(WorldFlora.Kind kind, Vector2 point, float size, float turn, Transform parent)
        {
            var go = new GameObject(kind.name.Split('/')[0], typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(WorldLayout.OnGround(point), Quaternion.Euler(0f, turn, 0f));
            go.transform.localScale = Vector3.one * size;
            go.GetComponent<MeshFilter>().sharedMesh = kind.mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = kind.materials;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            report.botanicalObjects++;
            return renderer;
        }

        static Material GraphPebble()
        {
            const string key = "ShaderGraphPebble";
            if (Materials.TryGetValue(key, out var ready)) return ready;
            var graph = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/NatureToonGraph.shadergraph");
            if (graph == null) throw new InvalidOperationException("The requested URP Unlit Shader Graph has not imported.");
            var path = Root + "/Materials/ShaderGraphPebble.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(graph); AssetDatabase.CreateAsset(material, path); }
            material.shader = graph;
            SetColor(material, "_BaseColor", Hex("91A28C"));
            SetColor(material, "_ShadowColor", Hex("657D82"));
            SetFloat(material, "_Steps", 3f);
            SetFloat(material, "_VertexColorStrength", 0f);
            SetFloat(material, "_Threshold", 0.03f);
            SetFloat(material, "_RimStrength", 0.04f);
            EditorUtility.SetDirty(material);
            Materials[key] = material;
            return material;
        }

        static Vector4 MapRect() => new Vector4(WorldLayout.Origin.x, WorldLayout.Origin.y, WorldLayout.Size.x, WorldLayout.Size.y);

        static void ConfigureCameraDepth(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var camera in root.GetComponentsInChildren<Camera>(true))
                {
                    if (!camera.CompareTag("MainCamera")) continue;
                    foreach (var component in camera.GetComponents<Component>())
                    {
                        if (component == null || component.GetType().Name != "UniversalAdditionalCameraData") continue;
                        var serialized = new SerializedObject(component);
                        var option = serialized.FindProperty("m_RequiresDepthTextureOption");
                        if (option != null) { option.intValue = 1; serialized.ApplyModifiedPropertiesWithoutUndo(); }
                    }
                }
        }

        static IEnumerable<string> Validate(GameObject field)
        {
            var flora = field.GetComponentInChildren<WorldFlora>(true);
            foreach (var kind in flora.kinds)
            {
                if (kind.mesh == null || !AssetDatabase.GetAssetPath(kind.mesh).StartsWith(Root + "/", StringComparison.Ordinal)) yield return "Non CJY flora mesh: " + kind.name;
                if (kind.mesh != null && kind.materials.Length != kind.mesh.subMeshCount) yield return "Submesh/material count mismatch: " + kind.name;
                if (kind.farMesh != null && !AssetDatabase.GetAssetPath(kind.farMesh).StartsWith(Root + "/", StringComparison.Ordinal)) yield return "Non CJY far mesh: " + kind.name;
                foreach (var material in kind.materials)
                    if (material == null || material.shader.name != ToonName || !material.enableInstancing) yield return "Invalid toon/instancing material: " + kind.name;
            }
            foreach (var material in Materials.Values)
                foreach (var property in material.GetTexturePropertyNames())
                {
                    if (property == "_DetailMap") continue;
                    var texture = material.GetTexture(property);
                    if (texture == null) continue;
                    var path = AssetDatabase.GetAssetPath(texture);
                    if (!string.IsNullOrEmpty(path) && !path.StartsWith(Root + "/", StringComparison.Ordinal)) yield return "Non CJY texture: " + path;
                }
        }

        static void WriteReadme()
        {
            File.WriteAllText(Root + "/README.md", "# CJY TinyWorld 자연 배경\n\n" +
                "대상 씬: `Assets/CJY/TinyWorld.unity`. 모델, 텍스처, 머터리얼, 셰이더와 편집 도구는 이 Environment 폴더에 있습니다.\n\n" +
                "Quaternius Ultimate Nature Pack의 원본 FBX를 재사용합니다. FBX 방향 보정을 메시에 반영한 뒤 원래 배치 크기에 맞춥니다. 지형 높이·메시 정점·삼각형·변환·해안 충돌 메시와 WorldMap 원본 데이터는 변경하지 않으며, 적용 전후 해시가 일치해야 저장합니다. 건물·랜드마크·카메라 설정은 원본을 유지합니다.\n\n" +
                "물은 원래 TinyWorld/Sea의 수면·깊이맵·해안 포말·투명도·움직임을 CJY 전용 셰이더 OriginalCartoonSea로 복원했고, 얕은 물과 깊은 물의 색감만 소폭 조정했습니다. 반복 타원 무늬나 추가 수면 변형은 적용하지 않습니다.\n\n" +
                "재적용: Unity 메뉴 `CJY > Nature > Apply low-poly background to TinyWorld`. 기존 씬을 저장하고 실행하세요.\n\n" +
                "되돌리기: Unity에서 다른 씬을 연 뒤 `Backup/TinyWorld.before-nature.unity.txt` 내용을 `Assets/CJY/TinyWorld.unity`에 복사하면 최초 적용 전 씬으로 돌아갑니다. 원래 .meta 파일은 유지하세요. 복원 후 Environment 폴더를 제거해도 기존 게임 에셋은 영향을 받지 않습니다.\n\n" +
                "참고: https://ameye.dev/notes/stylized-water-shader/ — 깊이에 따른 색, 카툰 포말과 간단한 수면 움직임의 개념을 참고했습니다.\n");
            AssetDatabase.ImportAsset(Root + "/README.md");
        }

        static void WriteReport()
        {
            string output = System.Environment.GetEnvironmentVariable("CJY_NATURE_OUTPUT");
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++) if (args[i] == "-cjyOutput") output = args[i + 1];
            if (string.IsNullOrEmpty(output)) output = Root + "/Previews";
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "nature-build-report.json"), JsonUtility.ToJson(report, true));
        }

        static string Safe(string value) => string.Concat(value.Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_'));
        static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var result); return result; }
        static void SetFloat(Material material, string name, float value) { if (material.HasProperty(name)) material.SetFloat(name, value); }
        static void SetColor(Material material, string name, Color value) { if (material.HasProperty(name)) material.SetColor(name, value); }
    }
}
