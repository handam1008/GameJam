using UnityEngine;
using UnityEditor;
using TinyWorld;
public class SnailDraft {
public static void Build(){
foreach(var p in new[]{"Meshes/SnailBody.asset","Models/Friends/SlugSnail.prefab","Models/WindSnail/WindSnail.prefab"}){
var o=AssetDatabase.LoadMainAssetAtPath("Assets/RYU/"+p);
if(o is Mesh m)Debug.Log("INFO "+m.bounds.ToString("F3")+" "+m.vertexCount);
if(o is GameObject g)foreach(var f in g.GetComponentsInChildren<MeshFilter>())Debug.Log("INFO "+f.name+" "+f.sharedMesh.bounds.ToString("F3")+" "+f.sharedMesh.isReadable+" "+f.GetComponent<Renderer>().sharedMaterial.shader.name);
}
}}
