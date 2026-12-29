using System;
using System.IO;
using System.Linq;
using TinyWorld;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CJY.Nature.Editor
{
    public static class NatureCapture
    {
        const string Scene = "Assets/CJY/TinyWorld.unity";
        static string Arg(string name, string fallback)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args,name);
            return at >= 0 && at+1 < args.Length ? args[at+1] : fallback;
        }
        [MenuItem("CJY/Nature/Capture Before")]
        public static void Baseline()
        {
            try
            {
                if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != Scene)
                    EditorSceneManager.OpenScene(Scene);
                Capture("before");
                if(Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch(Exception e) { Debug.LogException(e); if(Application.isBatchMode) EditorApplication.Exit(1); }
        }
        [MenuItem("CJY/Nature/Capture After And Validate")]
        public static void After()
        {
            try
            {
                if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != Scene)
                    EditorSceneManager.OpenScene(Scene);
                Capture("after");
                var errors = AssetDatabase.FindAssets("t:Shader",new[]{"Assets/CJY/Environment"})
                    .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Shader>)
                    .SelectMany(s => ShaderUtil.GetShaderMessages(s).Where(m=>m.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).Select(m=>s.name+": "+m.message)).ToArray();
                string output = Output();
                File.WriteAllLines(Path.Combine(output,"shader-errors.txt"),errors);
                if(errors.Length>0) throw new Exception(string.Join("\n",errors));
                if(Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch(Exception e) { Debug.LogException(e); if(Application.isBatchMode) EditorApplication.Exit(1); }
        }
        static string Output() => Arg("-cjyOutput",Path.Combine(Application.dataPath,"CJY/Environment/Previews"));
        public static void Capture(string prefix)
        {
            ShaderUtil.allowAsyncCompilation=false;
            string output=Output();
            Directory.CreateDirectory(output);
            WorldLayout.Load();
            var original=UnityEngine.Object.FindAnyObjectByType<Camera>();
            var go=new GameObject("CJY temporary preview camera");
            var camera=go.AddComponent<Camera>();
            if(original!=null) camera.CopyFrom(original);
            camera.enabled=false; camera.fieldOfView=55; camera.farClipPlane=700; camera.nearClipPlane=0.2f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            camera.GetUniversalAdditionalCameraData().requiresDepthTexture=true;
            var rt=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32);
            camera.targetTexture=rt;
            Shot(camera,rt,output,prefix+"-base",new Vector2(0,-4),new Vector3(20,12,-26),1.5f);
            foreach(string key in new[]{"lake","earth","desert"})
            {
                var region=WorldLayout.Regions.FirstOrDefault(r=>r.key==key);
                Shot(camera,rt,output,prefix+"-"+key,region.position,new Vector3(24,16,-30),2);
            }
            camera.targetTexture=null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(go);
        }
        static void Shot(Camera camera,RenderTexture rt,string output,string name,Vector2 point,Vector3 offset,float lift)
        {
            Vector3 focus=WorldLayout.OnGround(point,lift);
            camera.transform.position=focus+offset;
            camera.transform.LookAt(focus);
            var request=new RenderPipeline.StandardRequest { destination=rt };
            // Render twice: the first camera request initializes URP lighting and
            // material variants in a fresh batch editor; capture the settled frame.
            for(int warmup=0;warmup<2;warmup++)
            {
                if(RenderPipeline.SupportsRenderRequest(camera,request)) RenderPipeline.SubmitRenderRequest(camera,request);
                else camera.Render();
            }
            var previous=RenderTexture.active;
            RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); tex.Apply();
            File.WriteAllBytes(Path.Combine(output,name+".png"),tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex); RenderTexture.active=previous;
            Debug.Log("CJY preview: "+name);
        }
    }
}
