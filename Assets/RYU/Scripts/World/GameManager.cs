using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TinyWorld
{
    /// 게임 전체 흐름: 타이틀 → 필드 ↔ 비바리움 → 보스 → 엔딩
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        enum State { Title, Field, Vivarium, Busy, Ending }

        public static GameManager Instance { get; private set; }

        public GameDatabase database;
        public PlayerController player;
        public ThirdPersonCamera view;
        public VivariumRoom room;
        public Boss boss;
        public Transform basePoint;
        public Transform table;
        public JarView[] tableJars;
        public Transform gate;
        public Atmosphere atmosphere;
        public WorldLabel gateLabel;
        public int guardiansNeeded = 2;

        public readonly List<Vivarium> Jars = new List<Vivarium>();
        public Vivarium Carried { get; private set; }
        public Creature Ally { get; private set; }
        public int CreaturesCaught { get; private set; }
        public int PropsCaught { get; private set; }
        public int Births { get; private set; }
        public int GuardiansDefeated => Jars.Count - 1;
        public float PlayTime { get; private set; }

        State state = State.Title;
        bool menuOpen;
        bool visitedVivarium;

        public bool InTitle => state == State.Title;
        public bool InsideVivarium => state == State.Vivarium;
        public bool CanControl => (state == State.Field || state == State.Vivarium) && !menuOpen;
        public bool CanTakeDamage => state == State.Field;
        public bool IsCinematic => state == State.Ending;
        public bool ShowHud => state != State.Title && state != State.Ending;
        public bool NearTable => state == State.Field && Vector3.Distance(player.transform.position, table.position) < 5.5f;
        bool NearExit => state == State.Vivarium && Vector3.Distance(player.transform.position, room.exit.position) < 3.5f;

        void Awake()
        {
            Instance = this;
            Carried = new Vivarium("첫 비바리움", Element.None);
            Jars.Add(Carried);
        }

        void Start()
        {
            RefreshJars();
            UpdateGateLabel();
        }

        void Update()
        {
            Sfx.PlayMusic(boss != null && boss.Engaged ? Sfx.Track.Boss : InsideVivarium || IsCinematic ? Sfx.Track.Vivarium : Sfx.Track.Field);
            Shader.SetGlobalVector("_TWPlayerPos", player.transform.position);

            foreach (var jar in Jars)
            {
                var child = jar.TickBreeding(Time.deltaTime);
                if (child != null) OnBorn(jar, child);
                // 거점에 둔 비바리움은 천천히, 안에 들어가 돌보는 비바리움은 빠르게 회복한다.
                if (jar != Carried && !InsideVivarium) jar.Heal(0.04f * Time.deltaTime);
            }
            if (InsideVivarium)
            {
                room.Current.Heal(0.2f * Time.deltaTime);
                player.Heal(0.2f * Time.deltaTime);
            }
            if (ShowHud) PlayTime += Time.deltaTime;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (menuOpen && keyboard.escapeKey.wasPressedThisFrame) CloseMenu();
                else if (InsideVivarium && keyboard.tabKey.wasPressedThisFrame) { if (menuOpen) CloseMenu(); else OpenMenu(); }
            }

            Cursor.lockState = CanControl ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !CanControl;
        }

        public string Objective
        {
            get
            {
                if (InsideVivarium) return "흙을 쌓고 물을 부어 나만의 작은 세계를 꾸며 보세요";
                if (CreaturesCaught == 0) return "잠자리채로 달팽이를 약하게 만들고 우클릭으로 그물을 던지세요";
                if (PropsCaught == 0) return "나무나 바위에도 그물을 던져 담으세요. 같은 속성 달팽이가 강해집니다";
                if (!visitedVivarium) return "거점 책상(E)에서 비바리움 안으로 들어가 보세요";
                if (GuardiansDefeated < guardiansNeeded) return $"지역 수호자를 쓰러뜨려 테마 비바리움을 얻으세요 ({GuardiansDefeated}/{guardiansNeeded})";
                return "북쪽 관문의 거대 군소를 잡으세요! 보호막: 불 → 땅 (물, 바람 달팽이 필요)";
            }
        }

        /// 목표가 있는 곳. 화면의 길잡이 표시가 가리킨다.
        public Vector3? ObjectivePoint
        {
            get
            {
                if (state != State.Field) return null;
                if (CreaturesCaught == 0) return Closest(Combatant.All.OfType<Creature>().Where(c => c.Team == Team.Wild && !c.IsGuardian).Select(c => c.Center));
                if (PropsCaught == 0) return Closest(ShrinkableProp.All.Select(p => p.Center));
                if (!visitedVivarium) return table.position + Vector3.up * 2f;
                if (GuardiansDefeated < guardiansNeeded) return Closest(Combatant.All.OfType<Creature>().Where(c => c.IsGuardian && !c.IsDown).Select(c => c.Center));
                return boss != null ? boss.Center : (Vector3?)null;
            }
        }

        Vector3? Closest(IEnumerable<Vector3> points)
        {
            Vector3? best = null;
            foreach (var p in points)
                if (best == null || (p - player.transform.position).sqrMagnitude < (best.Value - player.transform.position).sqrMagnitude) best = p;
            return best;
        }

        public string Prompt
        {
            get
            {
                if (!CanControl) return null;
                if (NearTable) return "E  비바리움 관리 / 들어가기";
                if (NearExit) return "E  밖으로 나가기";
                if (InsideVivarium) return "Tab  비바리움 정리, 번식    빛나는 돌에서 E 나가기";
                var target = player.AimedShrinkable();
                return target != null && target.CanShrink(out _) ? $"우클릭  {target.Label} 잡기!" : null;
            }
        }

        // ── 흐름 ─────────────────────────────────────────

        public void StartGame()
        {
            state = State.Field;
            GameUI.Instance.HideTitle();
        }

        public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        public void Interact()
        {
            if (NearTable) OpenMenu();
            else if (NearExit) LeaveVivarium();
        }

        public void OpenMenu()
        {
            menuOpen = true;
            RecallAlly();
            GameUI.Instance.OpenMenu(InsideVivarium ? room.Current : Carried);
        }

        public void CloseMenu()
        {
            menuOpen = false;
            GameUI.Instance.CloseMenu();
        }

        public void EnterVivarium(Vivarium jar)
        {
            CloseMenu();
            StartCoroutine(EnterRoutine(jar));
        }

        IEnumerator EnterRoutine(Vivarium jar)
        {
            state = State.Busy;
            RecallAlly();
            Sfx.Play(Sound.EnterJar);
            Fx.Circle(player.transform.position, Palette.Magic, 2.2f, 1f);
            Fx.Burst(player.Center, Palette.Magic, 40);
            Feel.Kick(-14f);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                player.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.08f, Ease.OutCubic(t / 0.6f));
                yield return null;
            }
            yield return GameUI.Instance.Fade(1f);
            player.transform.localScale = Vector3.one;
            player.Teleport(room.entry.position);
            view.Yaw = room.entry.eulerAngles.y;
            view.Pitch = 10f;
            atmosphere.SetIndoor(true);
            room.Show(jar);
            visitedVivarium = true;
            state = State.Vivarium;
            yield return GameUI.Instance.Fade(0f);
        }

        public void LeaveVivarium()
        {
            if (!InsideVivarium) return;
            StartCoroutine(ReturnToBase());
        }

        IEnumerator ReturnToBase()
        {
            state = State.Busy;
            RecallAlly();
            yield return GameUI.Instance.Fade(1f);
            player.Teleport(basePoint.position);
            view.Yaw = basePoint.eulerAngles.y;
            atmosphere.SetIndoor(false);
            state = State.Field;
            RefreshJars(); // 꾸민 모습을 등에 멘 병에도 보여준다
            yield return GameUI.Instance.Fade(0f);
        }

        public void OnPlayerDown()
        {
            if (state != State.Field) return;
            GameUI.Instance.Toast("쓰러졌습니다... 거점에서 다시 일어납니다");
            StartCoroutine(PlayerDownRoutine());
        }

        IEnumerator PlayerDownRoutine()
        {
            yield return ReturnToBase();
            player.HealFull();
        }

        public void BeginEnding()
        {
            state = State.Busy;
            RecallAlly();
        }

        public void PlayEnding() => StartCoroutine(EndingRoutine());

        IEnumerator EndingRoutine()
        {
            yield return GameUI.Instance.Fade(1f);
            state = State.Ending;
            atmosphere.SetIndoor(true);
            room.Show(Carried);
            room.exit.gameObject.SetActive(false);
            var tinyBoss = room.AddBoss(database.bossModel);
            Vector3 beside = room.transform.position + new Vector3(3f, 0f, -2f);
            player.Teleport(new Vector3(beside.x, room.land.HeightAt(beside) + 0.05f, beside.z));

            // 작아진 군소 앞에서 시작해 유리병 밖, 책상 전체가 보이는 곳까지 물러난다.
            Vector3 center = room.transform.position;
            Vector3 nearPosition = center + new Vector3(1.2f, 4.2f, -7f);
            Vector3 farPosition = center + new Vector3(20f, 27f, -58f);
            var cam = view.transform;
            StartCoroutine(GameUI.Instance.Fade(0f));
            const float duration = 10f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (t > 2f && t - Time.deltaTime <= 2f) Fx.Confetti(center + Vector3.up * 2f, 50);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 2f) / (duration - 2f)));
                cam.position = Vector3.Lerp(nearPosition, farPosition, k);
                cam.LookAt(Vector3.Lerp(tinyBoss.position + Vector3.up * 1.6f, center + Vector3.up * 7f, k));
                yield return null;
            }
            Sfx.Play(Sound.Fanfare, 1f, 0f);
            GameUI.Instance.ShowEnding();
        }

        // ── 비바리움과 생물 ───────────────────────────────

        public void Capture(CreatureInstance creature)
        {
            Carried.TryAdd(creature);
            CreaturesCaught++;
            RefreshJars();
        }

        public void Capture(PropData prop)
        {
            Carried.TryAdd(prop);
            PropsCaught++;
            GameUI.Instance.Toast($"{prop.displayName}을(를) 담았다! {ElementChart.Name(prop.element)} 달팽이 +{prop.bonus * 100f:0}%");
            RefreshJars();
        }

        public void Summon(int index)
        {
            if (index >= Carried.Creatures.Count) return;
            var creature = Carried.Creatures[index];
            if (Ally != null && Ally.Instance == creature) return;
            if (creature.Fainted) { GameUI.Instance.Toast("기절한 달팽이는 비바리움 안에서 회복해야 합니다"); return; }
            RecallAlly();
            Vector3 position = player.transform.position + player.transform.right * 1.8f;
            Ally = Creature.SpawnAlly(creature, Carried, position);
            Fx.Circle(position, ElementChart.Color(creature.species.element), 1.8f, 0.9f);
            Fx.Flash(position + Vector3.up, ElementChart.Color(creature.species.element), 4f, 0.25f);
            Fx.Burst(position + Vector3.up, ElementChart.Color(creature.species.element), 25);
            Sfx.Play(Sound.Summon);
        }

        public void RecallAlly()
        {
            if (Ally == null) return;
            Fx.Burst(Ally.Center, Palette.Cream, 12);
            Sfx.Play(Sound.Recall, 0.6f);
            Destroy(Ally.gameObject);
            Ally = null;
        }

        public void UseAllySkill()
        {
            if (Ally != null) Ally.UseSkill();
        }

        public void OnAllyFainted(Creature ally)
        {
            GameUI.Instance.Toast($"{ally.Label}이(가) 기절했다! 비바리움에서 회복하세요");
            RecallAlly();
        }

        public void OnGuardianDefeated(Element element)
        {
            Jars.Add(new Vivarium(ElementChart.Name(element) + " 비바리움", element));
            GameUI.Instance.Banner($"{ElementChart.Name(element)} 비바리움 획득!", $"{ElementChart.Name(element)} 달팽이의 체력과 공격 +{Vivarium.ThemeBonus * 100f:0}%");
            Sfx.Play(Sound.Fanfare, 0.9f, 0f);
            Fx.Confetti(player.Center, 40);
            RefreshJars();
            UpdateGateLabel();
            if (GuardiansDefeated == guardiansNeeded) StartCoroutine(OpenGate());
        }

        void UpdateGateLabel() => gateLabel.SetText(GuardiansDefeated >= guardiansNeeded
            ? "군소의 웅덩이\n보호막: 불 → 땅\n물, 바람 달팽이가 필요합니다"
            : $"잠긴 관문\n수호자 {GuardiansDefeated}/{guardiansNeeded}");

        IEnumerator OpenGate()
        {
            yield return new WaitForSeconds(3f);
            GameUI.Instance.Banner("북쪽 관문이 열렸다", "거대 군소가 기다립니다");
            Sfx.Play(Sound.Gate);
            Feel.Shake(0.7f);
            Vector3 closed = gate.position;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                gate.position = closed + Vector3.down * (t / 3f * 9f);
                yield return null;
            }
            gate.gameObject.SetActive(false);
        }

        public void Carry(Vivarium jar)
        {
            Carried = jar;
            RefreshJars();
        }

        public bool MoveCreature(CreatureInstance creature, Vivarium from, Vivarium to)
        {
            if (!to.TryAdd(creature)) return false;
            from.Creatures.Remove(creature);
            RefreshJars();
            return true;
        }

        public bool MoveProp(PropData prop, Vivarium from, Vivarium to)
        {
            if (!to.TryAdd(prop)) return false;
            from.Props.Remove(prop);
            RefreshJars();
            return true;
        }

        public void Release(CreatureInstance creature, Vivarium jar)
        {
            jar.Creatures.Remove(creature);
            RefreshJars();
        }

        public void Release(PropData prop, Vivarium jar)
        {
            jar.Props.Remove(prop);
            RefreshJars();
        }

        void OnBorn(Vivarium jar, CreatureInstance child)
        {
            Births++;
            Sfx.Play(Sound.Birth, 0.9f, 0f);
            GameUI.Instance.Toast($"{jar.Name}에서 {child.Label}이(가) 태어났다! 잠재력 {child.potential:0.00}");
            RefreshJars();
        }

        void RefreshJars()
        {
            player.backJar.Show(Carried);
            for (int i = 0; i < tableJars.Length; i++)
            {
                bool visible = i < Jars.Count && Jars[i] != Carried;
                tableJars[i].gameObject.SetActive(visible);
                if (visible) tableJars[i].Show(Jars[i]);
            }
            if (InsideVivarium) room.Show(room.Current);
            GameUI.Instance.RefreshMenu();
        }
    }
}
