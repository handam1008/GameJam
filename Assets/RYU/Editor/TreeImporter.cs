using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    [ScriptedImporter(1, "tree")]
    public class TreeImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            using (var reader = new BinaryReader(File.OpenRead(context.assetPath)))
            {
                int count = reader.ReadInt32();
                var sizes = new int[reader.ReadInt32()];
                for (int i = 0; i < sizes.Length; i++) sizes[i] = reader.ReadInt32();
                var points = ReadVectors(reader, count);
                var normals = ReadVectors(reader, count);
                var uvs = new Vector2[count];
                for (int i = 0; i < count; i++) uvs[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                var colors = new Color32[count];
                for (int i = 0; i < count; i++) colors[i] = new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

                var mesh = new Mesh { name = Path.GetFileNameWithoutExtension(context.assetPath), indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetColors(colors);
                mesh.subMeshCount = sizes.Length;
                for (int part = 0; part < sizes.Length; part++)
                {
                    var index = new int[sizes[part]];
                    for (int i = 0; i < index.Length; i++) index[i] = reader.ReadInt32();
                    for (int i = 0; i < index.Length; i += 3)
                        if (Vector3.Dot(Vector3.Cross(points[index[i + 1]] - points[index[i]], points[index[i + 2]] - points[index[i]]), normals[index[i]]) < 0f)
                            (index[i + 1], index[i + 2]) = (index[i + 2], index[i + 1]);
                    mesh.SetTriangles(index, part);
                }
                context.AddObjectToAsset("Tree", mesh);
                context.SetMainObject(mesh);
            }
        }

        static Vector3[] ReadVectors(BinaryReader reader, int count)
        {
            var list = new Vector3[count];
            for (int i = 0; i < count; i++) list[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            return list;
        }
    }
}
