using System.Collections.Generic;
using TinyWorld;
using UnityEngine;

namespace VivariumPlus
{
    /// <summary>배경 그림과 조명. 필드와 같은 팔레트에서만 색을 고른다.</summary>
    public class Mood
    {
        struct Scene { public string name; public int kind; public Color top, horizon, far, near; }
        struct Lamp { public string name; public Color sun, sky, equator, ground; public float intensity, dim, candle; }

        static readonly Scene[] Scenes =
        {
            new Scene { name = "배경 없음", kind = -1 },
            new Scene { name = "들판", kind = 0, top = Palette.SkyTop, horizon = Palette.Horizon, far = Color.Lerp(Palette.Grass, Palette.SkyMid, 0.45f), near = Palette.Grass },
            new Scene { name = "바닷가", kind = 1, top = Palette.SkyTop, horizon = Palette.Cream, far = Color.Lerp(Palette.Water, Palette.SkyMid, 0.35f), near = Palette.Path },
            new Scene { name = "사막", kind = 2, top = Palette.SkyMid, horizon = Palette.Horizon, far = Palette.Earth, near = Palette.Path },
            new Scene { name = "숲", kind = 3, top = Palette.SkyMid, horizon = Palette.Cream, far = Color.Lerp(Palette.GrassDark, Palette.SkyMid, 0.4f), near = Palette.GrassDark },
            new Scene { name = "밤하늘", kind = 4, top = Palette.Ink, horizon = Palette.Shadow, far = Color.Lerp(Palette.GrassDark, Palette.Ink, 0.45f), near = Color.Lerp(Palette.GrassDark, Palette.Ink, 0.7f) }
        };

        static readonly Lamp[] Lamps =
        {
            new Lamp { name = "한낮", sun = Palette.Sun, intensity = 1.2f, dim = 1f, candle = 0.1f,
                sky = new Color(0.2f, 0.27f, 0.36f), equator = new Color(0.19f, 0.18f, 0.24f), ground = new Color(0.2f, 0.14f, 0.12f) },
            new Lamp { name = "노을", sun = new Color(1f, 0.8f, 0.58f), intensity = 1.15f, dim = 0.92f, candle = 0.6f,
                sky = new Color(0.3f, 0.26f, 0.38f), equator = new Color(0.28f, 0.2f, 0.24f), ground = new Color(0.2f, 0.12f, 0.1f) },
            new Lamp { name = "달밤", sun = new Color(0.55f, 0.66f, 1f), intensity = 0.7f, dim = 0.6f, candle = 0.35f,
                sky = new Color(0.14f, 0.18f, 0.36f), equator = new Color(0.12f, 0.12f, 0.26f), ground = new Color(0.08f, 0.07f, 0.14f) }
        };

        static readonly int Kind = Shader.PropertyToID("_Kind"), Top = Shader.PropertyToID("_Top"), Horizon = Shader.PropertyToID("_Horizon"),
            Far = Shader.PropertyToID("_Far"), Near = Shader.PropertyToID("_Near"), Side = Shader.PropertyToID("_Side"), Dim = Shader.PropertyToID("_Dim"),
            Sky = Shader.PropertyToID("_TWAmbientSky"), Equator = Shader.PropertyToID("_TWAmbientEquator"), Ground = Shader.PropertyToID("_TWAmbientGround");

        public static int SceneCount => Scenes.Length;
        public static int LampCount => Lamps.Length;
        public static string SceneName(int i) => Scenes[i].name;
        public static string LampName(int i) => Lamps[i].name;

        public int SceneIndex { get; private set; } = 1;
        public int LampIndex { get; private set; }

        readonly VivariumTank tank;
        readonly Material[] walls;
        readonly GameObject[] panels;
        readonly Renderer[] glass;
        readonly Dictionary<Light, float> candles = new Dictionary<Light, float>();

        public Mood(VivariumTank tank, Material backdrop)
        {
            this.tank = tank;
            walls = new Material[tank.sides.Length];
            panels = new GameObject[tank.sides.Length];
            glass = new Renderer[tank.sides.Length];
            float size = tank.Sim.size + 0.08f, wall = tank.Sim.wall;
            for (int i = 0; i < panels.Length; i++)
            {
                glass[i] = tank.sides[i].GetChild(0).GetComponent<Renderer>();
                var go = panels[i] = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(go.GetComponent<Collider>());
                go.name = "Backdrop";
                go.transform.SetParent(tank.sides[i], false);
                go.transform.localPosition = new Vector3(0f, wall * 0.5f, size * 0.5f + 0.09f);
                go.transform.localScale = new Vector3(size, wall, 1f);
                walls[i] = new Material(backdrop);
                walls[i].SetFloat(Side, i);
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = walls[i];
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.SetActive(false);
            }
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (light.type != LightType.Directional && Vector3.Distance(light.transform.position, tank.table.position) < 150f) candles[light] = light.intensity;
            Choose(SceneIndex);
        }

        public void Choose(int scene)
        {
            SceneIndex = scene;
            var s = Scenes[scene];
            foreach (var wall in walls)
            {
                wall.SetFloat(Kind, s.kind);
                wall.SetColor(Top, s.top);
                wall.SetColor(Horizon, s.horizon);
                wall.SetColor(Far, s.far);
                wall.SetColor(Near, s.near);
            }
        }

        public void ChooseLamp(int lamp)
        {
            LampIndex = lamp;
            ApplyLamp();
        }

        /// <summary>Atmosphere.SetIndoor가 켠 주황 조명을 고른 조명으로 바꾼다. 닫으면 Atmosphere가 밖의 조명으로 돌린다.</summary>
        public void ApplyLamp()
        {
            var lamp = Lamps[LampIndex];
            var sun = GameManager.Instance.atmosphere.sun;
            sun.color = lamp.sun;
            sun.intensity = lamp.intensity;
            Shader.SetGlobalColor(Sky, lamp.sky);
            Shader.SetGlobalColor(Equator, lamp.equator);
            Shader.SetGlobalColor(Ground, lamp.ground);
            foreach (var pair in candles) pair.Key.intensity = pair.Value * lamp.candle;
            foreach (var wall in walls) wall.SetFloat(Dim, lamp.dim);
        }

        /// <summary>뒤쪽 벽에만 배경을 세운다. 카메라 쪽 유리는 자연 색을 뿌옇게 하므로 펼쳤을 때 숨긴다.</summary>
        public void Show(bool open, Vector3 camera)
        {
            for (int i = 0; i < panels.Length; i++)
            {
                bool behind = Vector3.Dot(tank.sides[i].forward, camera - panels[i].transform.position) < 0f;
                panels[i].SetActive(open && behind && Scenes[SceneIndex].kind >= 0);
                glass[i].enabled = !open || behind;
            }
        }
    }
}
