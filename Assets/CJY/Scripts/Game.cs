using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TinyPalworld
{
    public enum Mode { Play, Panel }

    /// <summary>게임 전체 상태와 규칙. TestWorld 씬에는 이 컴포넌트 하나만 있으면 나머지는 실행 시 생성됩니다.</summary>
    public class Game : MonoBehaviour
    {
        public static Game I;

        [Header("기본 머티리얼")]
        public Material lit;
        public Material glass;
        public Material glow;
        [Header("비바리움 머티리얼")]
        public Material terrainMat;
        public Material grassMat;
        public Material waterMat;
        public Material honeyMat;
        [Header("에셋 교체 (id = GameData의 id, 플레이어는 player)")]
        public ModelOverride[] overrides;

        [NonSerialized] public World world;
        [NonSerialized] public Vivarium vivarium;
        [NonSerialized] public Player player;
        [NonSerialized] public GameUI ui;
        [NonSerialized] public Mode mode;
        [NonSerialized] public Creature focus; // 동료가 공격할 대상

        public readonly float[] mats = new float[Db.MatCount];       // 부피로 쓰기 때문에 소수
        public readonly int[] bag = new int[Db.Props.Length];        // 채집한 자연물
        public readonly List<Pal> pals = new List<Pal>();            // 비바리움(=인벤토리)의 모든 생물
        public readonly Pal[] quick = new Pal[Db.QuickSlots];        // 1~3 빠른 소환. pals를 가리키기만 함
        public readonly HashSet<int> weapons = new HashSet<int> { 0 };
        public readonly HashSet<string> dex = new HashSet<string>();
        [NonSerialized] public int weapon, nets = 10, harvested;
        [NonSerialized] public Creature ally;
        bool summonedOnce, won, stopping;
        float graceUntil;

        (string text, Func<bool> done)[] goals;
        int goal;
        public string GoalText => goal < goals.Length ? goals[goal].text : "모든 목표 달성! 자유롭게 비바리움을 키워 보세요.";
        public bool PlayerVulnerable => mode == Mode.Play && Time.time > graceUntil;

        void Awake()
        {
            I = this;
            Shapes.Init(lit, glass, glow, overrides);
            Sfx.Init(gameObject);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Shapes.Hex("#CDE9EE");
            RenderSettings.fogStartDistance = 45; RenderSettings.fogEndDistance = 170;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Shapes.Hex("#A9CBE0");
            RenderSettings.ambientEquatorColor = Shapes.Hex("#A8B79A");
            RenderSettings.ambientGroundColor = Shapes.Hex("#6B6A4E");

            var cam = Camera.main;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Shapes.Hex("#BFE4F0");
            cam.farClipPlane = 260;
            cam.nearClipPlane = 0.15f;

            // 처음부터 만져 볼 수 있는 기본 재료
            mats[(int)Mat.Soil] = 15; mats[(int)Mat.Water] = 15; mats[(int)Mat.Sand] = 8; mats[(int)Mat.Fiber] = 4;

            world = new GameObject("World").AddComponent<World>();
            world.Build();
            player = Player.Create(cam);
            player.ShowWeapon();
            vivarium = new GameObject("Vivarium").AddComponent<Vivarium>();
            vivarium.Build(this);
            vivarium.Wear(player.back);
            ui = new GameObject("UI").AddComponent<GameUI>();
            ui.Build();

            goals = new (string, Func<bool>)[]
            {
                ("생물을 조준하고 우클릭으로 그물 던지기 (좌클릭으로 약하게 만들면 잘 잡힘)", () => pals.Count >= 1),
                ("숫자키 1로 등에 멘 비바리움에서 생물 꺼내기", () => summonedOnce),
                ("Tab으로 비바리움을 열고 흙과 물을 부어 보기", () => vivarium.pouredLand && vivarium.pouredLiquid),
                ("밖에서 E로 나무·꽃·바위 같은 자연물 3개 채집하기", () => harvested >= 3),
                ("채집한 자연물을 비바리움에 놓기", () => vivarium.plantedProp),
                ("재료를 모아 새 무기 제작하기 (Tab → 제작)", () => weapons.Count >= 2),
                ("생물 10마리 모으기 (모을수록 비바리움이 커짐)", () => pals.Count >= 10),
                ("서쪽 바위 지대 깊은 곳의 장수풍뎅이 왕 잡기", () => dex.Contains("king")),
                ("도감 9종 모두 채우기", () => dex.Count >= Db.AllSpecies.Length),
            };
            LockCursor(true);
        }

        void Update()
        {
            if (focus && !focus.Alive) focus = null;
            while (goal < goals.Length && goals[goal].done())
            {
                goal++;
                Sfx.Play("level");
                ui.Toast("목표 달성!");
            }
            if (!won && dex.Count >= Db.AllSpecies.Length) { won = true; ui.Banner("도감 완성!", "작은 세계의 모든 생물을 만났습니다"); }

            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.tabKey.wasPressedThisFrame) { SetMode(mode == Mode.Play ? Mode.Panel : Mode.Play); return; }
            if (mode == Mode.Play)
            {
                if (kb.digit1Key.wasPressedThisFrame) SummonQuick(0);
                if (kb.digit2Key.wasPressedThisFrame) SummonQuick(1);
                if (kb.digit3Key.wasPressedThisFrame) SummonQuick(2);
                if (kb.fKey.wasPressedThisFrame && player.aimed && player.aimed.Alive) { focus = player.aimed; ui.Toast("공격 지시: " + focus.pal.species.name); }
                if (kb.escapeKey.wasPressedThisFrame) LockCursor(false);
            }
            else if (kb.escapeKey.wasPressedThisFrame) SetMode(Mode.Play);
        }

        public void SetMode(Mode m)
        {
            if (mode == m) return;
            mode = m;
            if (m == Mode.Panel) vivarium.PlaceOnTable(); else vivarium.Wear(player.back);
            LockCursor(m == Mode.Play);
            graceUntil = Time.time + 1.5f;
            ui.OnMode();
        }

        public void LockCursor(bool on)
        {
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        // ---------- 재료 / 제작 ----------
        public void AddMat(Mat m, int n, Vector3 at, bool popup = true)
        {
            mats[(int)m] += n;
            if (popup) ui.Popup(at, $"+{n} {Db.MatNames[(int)m]}", Db.MatHex[(int)m]);
        }

        public int CountProp(int index) => Db.Props[index].fromMat is Mat m ? Mathf.FloorToInt(mats[(int)m] + 0.001f) : bag[index];

        public bool CanPay((Mat mat, int n)[] cost)
        {
            foreach (var (m, n) in cost) if (mats[(int)m] < n - 0.001f) return false;
            return true;
        }

        public bool Spend((Mat mat, int n)[] cost)
        {
            if (!CanPay(cost)) return false;
            foreach (var (m, n) in cost) mats[(int)m] = Mathf.Max(0, mats[(int)m] - n);
            return true;
        }

        public bool CraftWeapon(int i)
        {
            if (weapons.Contains(i) || !Spend(Db.Weapons[i].cost)) return false;
            weapons.Add(i);
            Equip(i);
            Sfx.Play("craft");
            ui.Toast(Db.Weapons[i].name + " 제작 완료!");
            return true;
        }

        public bool CraftNets()
        {
            if (!Spend(Db.NetCost)) return false;
            nets += Db.NetsPerCraft;
            Sfx.Play("craft");
            return true;
        }

        public void Equip(int i) { if (weapons.Contains(i)) { weapon = i; player.ShowWeapon(); } }

        public void CycleWeapon(int dir)
        {
            if (weapons.Count < 2) return;
            int i = weapon;
            do i = (i + dir + Db.Weapons.Length) % Db.Weapons.Length; while (!weapons.Contains(i));
            Equip(i);
        }

        // ---------- 생물 관리 ----------
        public void CaughtPal(Pal pal)
        {
            pal.hp = Mathf.Max(pal.hp, Mathf.Round(pal.MaxHp * 0.3f));
            pals.Add(pal);
            vivarium.Add(pal);
            bool fresh = dex.Add(pal.species.id);
            int slot = Array.IndexOf(quick, null);
            if (slot >= 0) quick[slot] = pal;
            ui.Toast($"{pal.species.name} Lv.{pal.level} 포획!{(slot >= 0 ? $" 빠른 소환 {slot + 1}번" : " 비바리움에 들어갔습니다")}{(fresh ? "  <color=#FFE066>도감 등록</color>" : "")}");
            if (vivarium.Refresh(pals.Count))
            {
                if (mode == Mode.Play) vivarium.Wear(player.back);
                Sfx.Play("level");
                ui.Banner("비바리움이 커졌습니다!", $"Lv.{vivarium.level + 1} · 더 넓은 땅을 꾸밀 수 있습니다");
            }
        }

        public void SummonQuick(int slot)
        {
            if (quick[slot] == null) { ui.Toast($"빠른 소환 {slot + 1}번이 비어 있습니다. Tab에서 등록하세요."); return; }
            Summon(quick[slot]);
        }

        /// <summary>비바리움의 아무 생물이나 꺼냅니다. 이미 나와 있으면 다시 넣습니다.</summary>
        public bool Summon(Pal pal)
        {
            bool same = ally && ally.pal == pal;
            if (!same && pal.down) { ui.Toast($"{Db.Ko(pal.species.name, "은", "는")} 비바리움에서 쉬는 중입니다."); return false; }
            Recall();
            if (same) return true;
            vivarium.Remove(pal);
            ally = Creature.Spawn(pal, player.transform.position + player.transform.forward * 2, true);
            Burst.Spawn(ally.Center, "#9BE1FF", 14);
            Sfx.Play("throw");
            summonedOnce = true;
            return true;
        }

        public void Recall()
        {
            if (!ally) return;
            Burst.Spawn(ally.Center, "#9BE1FF", 8);
            vivarium.Add(ally.pal);
            Destroy(ally.gameObject);
            ally = null;
        }

        public void AssignQuick(int slot, Pal pal)
        {
            int old = Array.IndexOf(quick, pal);
            if (old >= 0) quick[old] = quick[slot]; // 이미 등록된 생물이면 자리 교환
            quick[slot] = pal;
        }

        // ---------- 전투 ----------
        public void PlayerHits(Creature c, float dmg)
        {
            focus = c;
            c.TakeDamage(dmg * UnityEngine.Random.Range(0.9f, 1.1f), null);
            if (!stopping) StartCoroutine(HitStop(dmg > 20 ? 0.07f : 0.035f));
        }

        IEnumerator HitStop(float t)
        {
            stopping = true;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(t);
            Time.timeScale = 1;
            stopping = false;
        }

        public void WildDefeated(Creature c)
        {
            int xp = 6 + c.pal.level * 4 + (c.pal.species.boss ? 60 : 0);
            foreach (var p in pals)
            {
                bool active = ally && ally.pal == p;
                if (!active && Array.IndexOf(quick, p) < 0) continue;
                float before = p.MaxHp;
                if (!p.AddXp(active ? xp : xp / 2)) continue;
                p.hp += p.MaxHp - before;
                Sfx.Play("level");
                ui.Toast($"{p.species.name} 레벨 업! Lv.{p.level}");
            }
        }

        public void AllyFainted(Creature c)
        {
            c.pal.down = true;
            ui.Toast($"{Db.Ko(c.pal.species.name, "이", "가")} 쓰러져 비바리움으로 돌아왔습니다.");
            Recall();
        }

        public void PlayerDown()
        {
            Recall();
            focus = null;
            player.hp = Player.MaxHp;
            player.Teleport(new Vector3(0, 0.3f, 0));
            graceUntil = Time.time + 3;
            ui.Banner("쓰러졌습니다", "시작 지점으로 돌아왔습니다");
        }

        void OnDestroy() { Time.timeScale = 1; if (I == this) I = null; }
    }
}
