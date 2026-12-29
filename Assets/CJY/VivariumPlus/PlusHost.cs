using System.Collections.Generic;
using System.Linq;
using TinyWorld;
using UnityEngine;

namespace VivariumPlus
{
    /// <summary>
    /// CJY 씬에 하나 놓으면 비바리움의 자연 재질, 꾸미기, 교배를 바꾼다. RYU 코드와 프리팹은 고치지 않는다.
    /// GameManager(-100)보다 먼저 깨어나 재질과 버튼을 바꿔 끼운다.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class PlusHost : MonoBehaviour
    {
        [Header("필드와 같은 색 규칙을 쓰는 재질")]
        public Material terrain;
        public Material grass, water, backdrop;
        public Material egg;

        class Body
        {
            public CreatureInstance creature;
            public Transform root;
        }

        const float ShinySeconds = 40f;
        const float BigScale = 1.25f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), TopColor = Shader.PropertyToID("_TopColor"), Emission = Shader.PropertyToID("_EmissionColor");

        readonly Dictionary<CreatureInstance, Genes> genes = new Dictionary<CreatureInstance, Genes>();
        readonly List<Body> bodies = new List<Body>();
        readonly Dictionary<(Material, Color, bool), Material> tinted = new Dictionary<(Material, Color, bool), Material>();
        readonly System.Random random = new System.Random();

        PlusPanel panel;
        CreatureInstance child;
        Genes childGenes;
        Transform eggView;
        Creature dressedAlly;
        bool wasOpen, endingFixed;
        float eggTotal;

        public GameManager Game { get; private set; }
        public Vivarium Home => Game.Vivarium;
        public DecorEditor Editor { get; private set; }
        public Mood Mood { get; private set; }
        public int Births { get; private set; }
        public bool HasEgg => child != null;
        public float EggLeft { get; private set; }
        public float EggProgress => HasEgg ? 1f - EggLeft / eggTotal : 0f;

        void Awake()
        {
            Game = FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            Game.tank.terrainMaterial = terrain;
            Game.tank.grassMaterial = grass;
            Game.tank.waterMaterial = water;
            panel = new PlusPanel(this, FindFirstObjectByType<GameUI>(FindObjectsInactive.Include));
        }

        public Genes GenesOf(CreatureInstance creature)
        {
            if (genes.TryGetValue(creature, out var g)) return g;
            return genes[creature] = Breeding.Wild(random);
        }

        public float QualityFor(CreatureInstance a, CreatureInstance b) =>
            (Home.Comfort(a.species) + Home.Comfort(b.species)) * 0.3f + Decor.Score(Home).Total * 0.4f;

        public string Blocked(CreatureInstance a, CreatureInstance b)
        {
            if (HasEgg) return "이미 알이 있습니다";
            if (a == null || b == null) return "부모 두 마리를 고르세요";
            return Breeding.Blocked(a, GenesOf(a), b, GenesOf(b), Home.Out, Home.Mix(a.species, b.species));
        }

        public Forecast Predict(CreatureInstance a, CreatureInstance b) => Breeding.Predict(a, GenesOf(a), b, GenesOf(b), QualityFor(a, b), Home.Mix(a.species, b.species));

        public bool Breed(CreatureInstance a, CreatureInstance b)
        {
            if (Blocked(a, b) != null) return false;
            Genes ga = GenesOf(a), gb = GenesOf(b);
            var forecast = Predict(a, b);
            child = Breeding.Child(a, ga, b, gb, forecast, random, out childGenes);
            ga.rest = gb.rest = forecast.seconds + Breeding.ParentRest;
            EggLeft = eggTotal = forecast.seconds;
            LayEgg(a, b);
            return true;
        }

        void LayEgg(CreatureInstance a, CreatureInstance b)
        {
            var tank = Game.tank;
            Transform ra = RootOf(a), rb = RootOf(b);
            Vector3 at = ra != null && rb != null ? (ra.localPosition + rb.localPosition) * 0.5f : Vector3.zero;
            for (int i = 0; i < 80 && !ClearFor(at.x, at.z); i++)
                at = new Vector3(Random.Range(-tank.Inner, tank.Inner), 0f, Random.Range(-tank.Inner, tank.Inner)) * 0.9f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.name = "Egg";
            eggView = go.transform;
            eggView.SetParent(tank.transform, false);
            eggView.localPosition = at;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Tinted(egg, Color.Lerp(ElementChart.Color(child.species.element), Color.white, 0.55f), false);
            foreach (var root in new[] { ra, rb })
                if (root != null) Fx.Burst(root.position + Vector3.up * 0.8f, Color.Lerp(Palette.Danger, Palette.Cream, 0.45f), 8, 2f);
            Sfx.Play(Sound.Summon, 0.6f);
        }

        bool ClearFor(float x, float z) =>
            Game.tank.Sim.WaterDepth(x, z) < 0.05f &&
            Home.Props.All(p => new Vector2(p.x - x, p.z - z).magnitude > Decor.Radius(p.data, p.scale) + (p.data.tree ? 1.1f : 0.5f));

        Transform RootOf(CreatureInstance creature) => bodies.Find(b => b.creature == creature && b.root != null)?.root;

        void Hatch()
        {
            var born = child;
            child = null;
            genes[born] = childGenes;
            Births++;
            var at = eggView.position;
            Destroy(eggView.gameObject);
            Home.Add(born);
            Game.tank.Sync();
            Sfx.Play(Sound.Birth, 0.9f, 0f);
            if (Game.VivariumOpen) Fx.Confetti(at + Vector3.up * 0.5f, 30);
            GameUI.Instance.ShowCapture(born, Game.Dex.Own(born));
            string traits = childGenes.traits == Trait.None ? "" : $"   {Traits.List(childGenes.traits)}";
            GameUI.Instance.Toast($"{born.Label} 태어남   잠재력 {Vivarium.PotentialText(born.potential)}{traits}");
        }

        void Update()
        {
            if (Game.tank.Sim == null) return;
            if (Editor == null)
            {
                Editor = new DecorEditor(Game.tank, Game.view.GetComponent<Camera>());
                Mood = new Mood(Game.tank, backdrop);
            }
            bool open = Game.VivariumOpen;
            if (open && !wasOpen) { Editor.Opened(); Mood.ApplyLamp(); panel.Opened(); }
            if (!open && wasOpen) Editor.Closed();
            wasOpen = open;
            if (open) { panel.Update(); Editor.Update(); }
            if (!Game.InTitle) Live(Time.deltaTime);
        }

        void Live(float dt)
        {
            foreach (var pair in genes) pair.Value.rest = Mathf.Max(0f, pair.Value.rest - dt);
            foreach (var c in Home.Residents)
            {
                if (c == Home.Out) continue;
                var g = GenesOf(c);
                var root = RootOf(c);
                if ((g.traits & Trait.Hardy) != 0) c.HpRatio += Vivarium.HealPerSecond * dt;
                if ((g.traits & Trait.Busy) != 0 && c.HpRatio >= 1f && root != null && (g.busyTime += dt) >= Vivarium.GatherSeconds * 1.5f)
                {
                    g.busyTime = 0f;
                    Game.OnGathered(c.species, root.position + Vector3.up);
                }
                if ((g.traits & Trait.Shiny) != 0 && (g.shinyTime += dt) >= ShinySeconds)
                {
                    g.shinyTime = 0f;
                    Home.Give(Mat.Glow, 1);
                    if (Game.VivariumOpen && root != null) Fx.WorldText(root.position + Vector3.up, $"+1 {Materials.Name(Mat.Glow)}", Materials.Color(Mat.Glow), 0.1f);
                }
            }
            if (HasEgg && (EggLeft -= dt) <= 0f) Hatch();
        }

        void LateUpdate()
        {
            if (Editor == null) return;
            Match();
            foreach (var body in bodies)
            {
                if ((GenesOf(body.creature).traits & Trait.Big) == 0 || !body.root.gameObject.activeSelf) continue;
                // VivariumTank가 매 프레임 크기를 새로 정한 다음이라 곱해도 쌓이지 않는다.
                body.root.GetChild(0).localScale *= BigScale;
            }
            DressAlly();
            Editor.ApplyLift();
            Mood.Show(Game.tank.Opened, Game.view.transform.position);
            UpdateEgg();
            panel.LateUpdate();
            FixEnding();
        }

        /// <summary>VivariumTank가 만든 모델과 달팽이를 짝지어 유전된 색을 입힌다.</summary>
        void Match()
        {
            bodies.RemoveAll(b => b.root == null);
            if (bodies.Count == Home.Residents.Count(c => c != Home.Out)) return;
            foreach (Transform root in Game.tank.transform)
            {
                if (!root.name.StartsWith("Resident ") || bodies.Any(b => b.root == root)) continue;
                var owner = Home.Residents.FirstOrDefault(c => c != Home.Out && "Resident " + c.species.name == root.name && bodies.All(b => b.creature != c));
                if (owner == null) continue;
                bodies.Add(new Body { creature = owner, root = root });
                Dress(root, GenesOf(owner));
            }
        }

        void DressAlly()
        {
            if (Game.Ally == dressedAlly) return;
            dressedAlly = Game.Ally;
            if (dressedAlly == null) return;
            var g = GenesOf(dressedAlly.Instance);
            Dress(dressedAlly.transform, g);
        }

        void Dress(Transform root, Genes g)
        {
            bool shiny = (g.traits & Trait.Shiny) != 0;
            if (g.tint == Color.white && !shiny) return;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                r.sharedMaterials = r.sharedMaterials.Select(m => m != null && m.HasProperty(BaseColor) ? Tinted(m, g.tint, shiny) : m).ToArray();
        }

        Material Tinted(Material source, Color tint, bool shiny)
        {
            var key = (source, tint, shiny);
            if (tinted.TryGetValue(key, out var made)) return made;
            made = new Material(source);
            made.SetColor(BaseColor, source.GetColor(BaseColor) * tint);
            if (source.HasProperty(TopColor))
            {
                var top = source.GetColor(TopColor);
                made.SetColor(TopColor, (top * tint).Alpha(top.a));
            }
            if (shiny && source.HasProperty(Emission)) made.SetColor(Emission, source.GetColor(Emission) + source.GetColor(BaseColor) * tint * 0.35f);
            return tinted[key] = made;
        }

        void UpdateEgg()
        {
            if (eggView == null) return;
            eggView.gameObject.SetActive(Game.tank.Opened);
            var at = eggView.localPosition;
            const float height = 0.62f;
            at.y = Game.tank.Sim.Surface(at.x, at.z) + height * 0.4f;
            eggView.localPosition = at;
            float rush = Mathf.Lerp(2f, 14f, EggProgress * EggProgress);
            eggView.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * rush) * Mathf.Lerp(3f, 13f, EggProgress));
            eggView.localScale = new Vector3(0.5f, height, 0.5f);
        }

        /// <summary>엔딩 문구의 태어난 수는 GameManager가 세므로 여기서 태어난 수를 더해 준다.</summary>
        void FixEnding()
        {
            if (endingFixed || Births == 0 || !GameUI.Instance.ending.gameObject.activeSelf) return;
            endingFixed = true;
            GameUI.Instance.endingSummary.text = $"달팽이 {Game.CreaturesCaught}마리를 잡고 {Game.Births + Births}마리가 태어났습니다\n{Mathf.Max(1, (int)Game.PlayTime / 60)}분";
        }
    }
}
