using UnityEngine;
using UnityEngine.Rendering;

namespace TinyWorld
{
    [RequireComponent(typeof(VivariumTank))]
    public class TankMood : MonoBehaviour
    {
        struct Scene { public string name; public int kind; public Color top, horizon, far, near; }
        struct Lamp { public string name; public Color sun, sky, side, ground; public float intensity, dim, candle; }

        static readonly Scene[] Scenes =
        {
            new Scene { name = "없음", kind = -1 },
            new Scene { name = "들판", kind = 0, top = Palette.SkyTop, horizon = Palette.Horizon, far = Color.Lerp(Palette.Grass, Palette.SkyMid, 0.45f), near = Palette.Grass },
            new Scene { name = "바닷가", kind = 1, top = Palette.SkyTop, horizon = Palette.Cream, far = Color.Lerp(Palette.Water, Palette.SkyMid, 0.35f), near = Palette.Path },
            new Scene { name = "사막", kind = 2, top = Palette.SkyMid, horizon = Palette.Horizon, far = Palette.Earth, near = Palette.Path },
            new Scene { name = "숲", kind = 3, top = Palette.SkyMid, horizon = Palette.Cream, far = Color.Lerp(Palette.GrassDark, Palette.SkyMid, 0.4f), near = Palette.GrassDark },
            new Scene { name = "밤하늘", kind = 4, top = Palette.Ink, horizon = Palette.Shadow, far = Color.Lerp(Palette.GrassDark, Palette.Ink, 0.45f), near = Color.Lerp(Palette.GrassDark, Palette.Ink, 0.7f) }
        };

        static readonly Lamp[] Lamps =
        {
            new Lamp
            {
                name = "한낮", sun = Palette.Sun, intensity = 1.2f, dim = 1f, candle = 0.1f,
                sky = new Color(0.2f, 0.27f, 0.36f), side = new Color(0.19f, 0.18f, 0.24f), ground = new Color(0.2f, 0.14f, 0.12f)
            },
            new Lamp
            {
                name = "노을", sun = new Color(1f, 0.8f, 0.58f), intensity = 1.15f, dim = 0.92f, candle = 0.6f,
                sky = new Color(0.3f, 0.26f, 0.38f), side = new Color(0.28f, 0.2f, 0.24f), ground = new Color(0.2f, 0.12f, 0.1f)
            },
            new Lamp
            {
                name = "달밤", sun = new Color(0.55f, 0.66f, 1f), intensity = 0.7f, dim = 0.6f, candle = 0.35f,
                sky = new Color(0.14f, 0.18f, 0.36f), side = new Color(0.12f, 0.12f, 0.26f), ground = new Color(0.08f, 0.07f, 0.14f)
            }
        };

        static readonly int Kind = Shader.PropertyToID("_Kind"), Top = Shader.PropertyToID("_Top"), Horizon = Shader.PropertyToID("_Horizon"),
            Far = Shader.PropertyToID("_Far"), Near = Shader.PropertyToID("_Near"), Side = Shader.PropertyToID("_Side"), Dim = Shader.PropertyToID("_Dim");

        [Tooltip("유리벽 뒤에 세우는 그림")] public Material backdrop;
        [Tooltip("책상 위 촛불")] public Light candle;

        public string SceneName => Scenes[scene].name;
        public string LampName => Lamps[lamp].name;

        VivariumTank tank;
        Renderer[] pictures, glass;
        float candleIntensity;
        int scene, lamp;

        public void Build(VivariumTank tank, SaveData saved)
        {
            this.tank = tank;
            candleIntensity = candle.intensity;
            scene = saved != null ? saved.backdrop : 1;
            lamp = saved != null ? saved.lamp : 0;
            glass = System.Array.ConvertAll(tank.sides, s => s.GetChild(0).GetComponent<Renderer>());
            pictures = new Renderer[tank.sides.Length];
            float size = tank.Sim.size + 0.08f, wall = tank.Sim.wall;
            for (int i = 0; i < pictures.Length; i++)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(quad.GetComponent<Collider>());
                quad.name = "Backdrop";
                quad.transform.SetParent(tank.sides[i], false);
                quad.transform.localPosition = new Vector3(0f, wall * 0.5f, size * 0.5f + 0.09f);
                quad.transform.localScale = new Vector3(size, wall, 1f);
                pictures[i] = quad.GetComponent<Renderer>();
                pictures[i].sharedMaterial = new Material(backdrop);
                pictures[i].sharedMaterial.SetFloat(Side, i);
                pictures[i].shadowCastingMode = ShadowCastingMode.Off;
            }
            Paint();
        }

        public void Save(SaveData data)
        {
            data.backdrop = scene;
            data.lamp = lamp;
        }

        public void NextScene()
        {
            scene = (scene + 1) % Scenes.Length;
            Paint();
        }

        public void NextLamp()
        {
            lamp = (lamp + 1) % Lamps.Length;
            Light();
        }

        void Paint()
        {
            var s = Scenes[scene];
            foreach (var picture in pictures)
            {
                var m = picture.sharedMaterial;
                m.SetFloat(Kind, s.kind);
                m.SetColor(Top, s.top);
                m.SetColor(Horizon, s.horizon);
                m.SetColor(Far, s.far);
                m.SetColor(Near, s.near);
            }
        }

        public void Light()
        {
            var l = Lamps[lamp];
            GameManager.Instance.atmosphere.Relight(l.sun, l.intensity, l.sky, l.side, l.ground);
            candle.intensity = candleIntensity * l.candle;
            foreach (var picture in pictures) picture.sharedMaterial.SetFloat(Dim, l.dim);
        }

        void LateUpdate()
        {
            if (pictures == null) return;
            var eye = GameManager.Instance.view.transform.position;
            for (int i = 0; i < pictures.Length; i++)
            {
                bool behind = Vector3.Dot(tank.sides[i].forward, eye - pictures[i].transform.position) < 0f;
                pictures[i].enabled = tank.Opened && behind && Scenes[scene].kind >= 0;
                glass[i].enabled = !tank.Opened || behind;
            }
        }
    }
}
