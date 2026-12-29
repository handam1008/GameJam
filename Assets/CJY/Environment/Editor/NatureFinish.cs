using System;
using System.Collections.Generic;
using System.Linq;
using TinyWorld;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CJY.Nature.Editor
{
    // Only touches the copies referenced by TinyWorld. UV3 stores height/exposure,
    // UV4 stores welded normals. The low-poly faces and collision meshes stay intact.
    public static class NatureFinish
    {
        const string Root = "Assets/CJY/Environment/";
        static void Owned(Object o)
        {
            if (o == null || !AssetDatabase.GetAssetPath(o).StartsWith(Root, StringComparison.Ordinal))
                throw new InvalidOperationException("Expected an Environment asset: " + o);
        }

        public static void Bake(WorldFlora flora)
        {
            var painted = new HashSet<Material>();
            var baked = new HashSet<Mesh>();
            foreach (var kind in flora.kinds)
            {
                if (!kind.name.Contains("/")) continue; // Lantern and Fence already use UV4/5.
                if (baked.Add(kind.mesh)) BakeDetail(kind.mesh);
                foreach (var mat in kind.materials)
                    if (painted.Add(mat)) Paint(mat, kind.name);
            }
            var grass = AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/GrassBlade_Grass.mat");
            if (grass) Paint(grass, "Grass/Leaves");
            var pebble = AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/ShaderGraphPebble.mat");
            if (pebble)
            {
                pebble.SetColor("_BaseColor", Hex("B6ACC4"));
                pebble.SetColor("_ShadowColor", Hex("856D9F"));
                pebble.SetFloat("_Threshold", 0.12f);
                pebble.SetFloat("_RimStrength", 0.18f);
                EditorUtility.SetDirty(pebble);
            }
            Check(flora);
            Debug.Log($"Bake: {baked.Count} nature meshes, {painted.Count} instanced materials");
        }

        public static void Check(WorldFlora flora)
        {
            foreach (var k in flora.kinds)
            {
                if (!k.name.Contains("/")) continue;
                Owned(k.mesh);
                if (k.mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord3)!=3 ||
                    k.mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord2)!=2 ||
                    k.materials.Length!=k.mesh.subMeshCount || (k.farMesh && k.mesh!=k.farMesh))
                    throw new Exception("Missing baked normals or submesh mismatch on " + k.name);
                foreach (var m in k.materials)
                {
                    Owned(m);
                    if (!m.enableInstancing || m.shader.name!="CJY/Nature/Faceted Toon" ||
                        m.GetFloat("_BakedDetail")<0.5f || m.FindPass("NatureInk")<0)
                        throw new Exception("Invalid nature material on " + k.name);
                }
            }
        }

        static void BakeDetail(Mesh mesh)
        {
            Owned(mesh);
            var p = mesh.vertices;
            var n = mesh.normals;
            var tris = mesh.triangles;
            var welded = new Dictionary<Vector3Int,Vector3>();
            var key = new Vector3Int[p.Length];
            float unit = Mathf.Max(0.0001f, mesh.bounds.size.magnitude);
            for (int i=0; i<p.Length; ++i)
                key[i] = Vector3Int.RoundToInt(p[i]*(100000f/unit));
            // Weight corners by angle so the diagonal of a triangulated quad
            // doesn't bend the outline or produce a bright seam.
            for (int t=0; t<tris.Length; t+=3)
            {
                int a=tris[t], b=tris[t+1], c=tris[t+2];
                var face=Vector3.Cross(p[b]-p[a],p[c]-p[a]).normalized;
                for (int j=0; j<3; ++j)
                {
                    int i=tris[t+j];
                    float angle=Vector3.Angle(p[tris[t+(j+1)%3]]-p[i],p[tris[t+(j+2)%3]]-p[i]);
                    welded.TryGetValue(key[i],out var sum);
                    welded[key[i]]=sum+face*angle;
                }
            }
            var smooth=new Vector3[p.Length];
            for (int i=0; i<p.Length; ++i)
            {
                welded.TryGetValue(key[i],out var sum);
                smooth[i]=sum.sqrMagnitude>0.0001f ? sum.normalized : n[i];
                if (Vector3.Dot(smooth[i],n[i])<0) smooth[i]=-smooth[i];
            }
            // Normalize each material's height separately. A canopy starts well above
            // the base of its trunk. Snow, berries and moss use their own ranges.
            var detail=new Vector2[p.Length];
            var exposure=SkyVisibility(p, tris, smooth, mesh.bounds.center, unit);
            for (int sub=0;sub<mesh.subMeshCount;++sub)
            {
                var ids=mesh.GetTriangles(sub);
                if(ids.Length==0) continue;
                float lo=ids.Min(i=>p[i].y), hi=ids.Max(i=>p[i].y);
                foreach(int i in ids) detail[i]=new Vector2(Mathf.InverseLerp(lo,hi,p[i].y),exposure[i]);
            }
            if(AssetDatabase.GetAssetPath(mesh)==Root+"Meshes/Mushroom_Common.asset")
            {
                // Several caps share this mesh at different elevations. Use the
                // original atlas islands and face orientation to keep stems cream.
                var uv=mesh.uv;
                for(int i=0;i<p.Length;++i)
                    detail[i].x=uv[i].x>0.8f ? 0 : Mathf.SmoothStep(0,1,Mathf.InverseLerp(-0.28f,0.56f,n[i].y));
            }
            mesh.SetUVs(2, detail);
            mesh.SetUVs(3, smooth);
            if (!mesh.vertices.SequenceEqual(p) || !mesh.triangles.SequenceEqual(tris))
                throw new InvalidOperationException("Geometry changed during detail bake: "+mesh.name);
            EditorUtility.SetDirty(mesh);
        }

        // Rasterize the model from above in editor memory. No lightmaps, new
        // scene objects, texture imports, or runtime occlusion pass are needed.
        static float[] SkyVisibility(Vector3[] p,int[] tris,Vector3[] normals,Vector3 center,float size)
        {
            const int res=144, samples=16;
            var depth=new float[res*res];
            var q=new Vector3[p.Length];
            var visible=new float[p.Length];
            var weights=new float[p.Length];
            for(int k=0;k<samples;++k)
            {
                float y=(k+0.5f)/samples, r=Mathf.Sqrt(1-y*y), angle=k*2.399963f;
                var sun=new Vector3(r*Mathf.Sin(angle), y, r*Mathf.Cos(angle));
                var project=Quaternion.Inverse(Quaternion.LookRotation(sun,Vector3.up));
                for(int i=0;i<p.Length;++i)
                    q[i]=project*(p[i]-center)*((res-3)/size)+new Vector3(res/2,res/2,0);
                Array.Fill(depth,float.NegativeInfinity);
                for(int t=0;t<tris.Length;t+=3)
                {
                    Vector3 a=q[tris[t]], b=q[tris[t+1]], c=q[tris[t+2]];
                    Vector3 u=b-a,v=c-a;
                    float det=u.x*v.y-u.y*v.x;
                    if(Mathf.Abs(det)<1e-5f) continue;
                    int x0=Mathf.CeilToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x)));
                    int y0=Mathf.CeilToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y)));
                    int x1=Mathf.FloorToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x)));
                    int y1=Mathf.FloorToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y)));
                    for(int py=y0;py<=y1;++py)
                    for(int px=x0;px<=x1;++px)
                    {
                        float s=((px-a.x)*v.y-(py-a.y)*v.x)/det;
                        float h=((py-a.y)*u.x-(px-a.x)*u.y)/det;
                        if(s<0 || h<0 || s+h>1) continue;
                        int at=px+py*res;
                        depth[at]=Mathf.Max(depth[at],a.z+s*u.z+h*v.z);
                    }
                }
                for(int i=0;i<p.Length;++i)
                {
                    float w=0.16f+Mathf.Max(0,Vector3.Dot(sun,normals[i]));
                    weights[i]+=w;
                    int at=Mathf.RoundToInt(q[i].x)+res*Mathf.RoundToInt(q[i].y);
                    if(depth[at]<q[i].z+1.65f) visible[i]+=w;
                }
            }
            for(int i=0;i<p.Length;++i) visible[i]/=weights[i];
            return visible;
        }

        static Color Hex(string value) => ColorUtility.TryParseHtmlString("#"+value,out var c) ? c : throw new ArgumentException(value);
        // Cool undersides and sunny tips follow the existing biome keys.
        static readonly Dictionary<string,string> Hues = new Dictionary<string,string>
        {
            {"Green","34846D 9BD66D"}, {"Lime","409976 C7E87A"}, {"Mint","339A91 A5E8B3"},
            {"Pine","276660 79C591"}, {"Teal","286F7D 7DDCC0"}, {"Sky","648DC0 C7F0FA"},
            {"Pink","CE729E FFD8D7"}, {"Frost","608DA7 EAF9F7"}, {"Purple","8058A8 E8B9FA"},
            {"Orange","C25148 FFC365"}, {"Gold","C77639 FFE47E"}, {"Red","AC395F FF9365"},
            {"Ember","A33955 FFAD65"}, {"Swamp","385D6B 9AB76F"}, {"Leaves","2F816B A3D876"}
        };
        static void Paint(Material m, string kind)
        {
            Owned(m);
            string palette=kind.Split('/')[1], slot=m.name.Split('_').Last();
            bool wood=slot=="Wood", stone=slot=="Rock", bush=kind.StartsWith("Bush");
            bool small=kind.StartsWith("Fern")||kind.StartsWith("Plant")||kind.StartsWith("Flower");
            bool bulb=slot=="Berry"||slot=="Yellow"||slot=="Cyan";
            bool grass=kind.StartsWith("Grass"), cap=kind.StartsWith("Mushroom");
            string colors;
            if(wood) colors=palette=="Ash"?"51405D 835F74":palette=="Pale"?"926F78 D8AC91":"754253 C98156";
            else if(stone) colors=palette=="Dark"?"403857 8D7F9C":palette=="Desert"?"B55F59 FFD491":
                                    palette=="Path"?"72647C D1B89D":"685E82 B3A9BC";
            else if(palette=="Moss") colors="39877A B7DD77";
            else if(slot=="Berry") colors="DF4366 FF9F81";
            else if(slot=="Cyan") colors=kind.StartsWith("Flower_4")?"AD66BA FFC6DE":"41AFC6 CAFFF0";
            else if(slot=="Yellow") colors="F79636 FFF4A5";
            else if(cap) colors="FFF1CC F67F9C";
            else if(grass) colors="FFFFFF FFFFFF";
            else colors=Hues[palette];
            var pair=colors.Split(' ');
            var top=Hex(pair[1]);
            top.a=grass?0:wood?0.76f:slot=="DarkGreen"?0.73f:0.94f;
            m.SetColor("_BaseColor",Hex(pair[0]));
            m.SetColor("_TopColor",top);
            m.SetColor("_ShadowColor",Hex(wood?"946C97":stone?"8F7EB7":"8495C1"));
            m.SetColor("_RimColor",Hex("FFF1CA"));
            m.SetColor("_OutlineColor",Hex(wood?"492F4B":stone?"504163":bulb?"703E68":"36335B"));
            float width=grass?0:small?(bulb?1.15f:0):bush?1.58f:wood?1.52f:stone?1.36f:1.75f;
            m.SetFloat("_OutlineWidth",width);
            m.SetFloat("_InkDistance",small||cap||bulb?13:bush||stone?29:44);
            m.SetShaderPassEnabled("SRPDefaultUnlit",width>0);
            m.SetFloat("_BakedDetail",grass?0:1);
            m.SetFloat("_UseTopColor",top.a>0?1:0);
            m.SetFloat("_UseVertexColor",grass?1:0);
            m.SetFloat("_TextureStrength",cap?0.19f:0);
            m.SetFloat("_FacetStrength",grass?0:stone?0.77f:wood?0.42f:small?0.4f:0.26f);
            m.SetFloat("_Occlusion",grass?0:wood?0.36f:stone?0.26f:0.48f);
            m.SetFloat("_Variation",grass||bulb||cap?0:wood?0.04f:0.10f);
            m.SetFloat("_Bands",3);
            m.SetFloat("_BandSoftness",0.026f);
            m.SetFloat("_LightBias",wood?-0.015f:stone?0:0.012f);
            m.SetFloat("_ShadowStrength",grass?0.42f:wood?0.65f:0.54f);
            m.SetFloat("_AmbientStrength",grass?0.52f:0.73f);
            m.SetFloat("_RimStrength",grass?0:wood?0.13f:stone?0.18f:bulb?0.38f:0.29f);
            m.SetFloat("_Glint",grass||wood?0:bulb||cap?0.38f:stone?0.035f:0.115f);
            m.SetFloat("_RimPower",4);
            if (grass) { m.SetFloat("_Cull",0); m.SetFloat("_Sway",1); }
            m.enableInstancing=true;
            EditorUtility.SetDirty(m);
        }
    }
}
