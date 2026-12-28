using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TinyWorld
{
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        enum State { Title, Field, Vivarium, Busy, Ending }

        public static GameManager Instance { get; private set; }

        public GameDatabase database;
        public PlayerController player;
        public ThirdPersonCamera view;
        public VivariumTank tank;
        public Boss boss;
        public Transform basePoint;
        public Transform gate;
        public Atmosphere atmosphere;
        public WorldLabel gateLabel;
        public int guardiansNeeded = 2;

        public readonly Vivarium Vivarium = new Vivarium();
        public Creature Ally { get; private set; }
        public int CreaturesCaught { get; private set; }
        public int PropsCaught { get; private set; }
        public int Births { get; private set; }
        public int GuardiansDefeated => Vivarium.Blessings.Count;
        public float PlayTime { get; private set; }

        State state = State.Title;
        bool openedVivarium;
        bool placedProp;
        string region;
        float regionTime;

        public bool InTitle => state == State.Title;
        public bool VivariumOpen => state == State.Vivarium;
        public bool WatchingTank => state == State.Vivarium || state == State.Ending;
        public bool CanControl => state == State.Field;
        public bool CanTakeDamage => state == State.Field;
        public bool ShowHud => state == State.Field || state == State.Busy;
        bool AtBase => state == State.Field && Vector3.Distance(player.transform.position, basePoint.position) < WorldLayout.BaseRadius;
        bool InBattle => boss != null && boss.Engaged || Combatant.All.OfType<Creature>().Any(c => c.IsGuardian && c.IsAggressive);

        void Awake()
        {
            Instance = this;
            Vivarium.Give(Mat.Soil, 15);
            Vivarium.Give(Mat.Water, 15);
            Vivarium.Give(Mat.Sand, 8);
            Vivarium.Give(Mat.Fiber, 4);
        }

        void Start()
        {
            tank.Build(Vivarium, database);
            UpdateGateLabel();
            region = RegionName();
        }

        string RegionName() => WorldLayout.RegionAt(player.transform.position.x, player.transform.position.z).name;

        void UpdateRegion()
        {
            string here = RegionName();
            if (here == region) { regionTime = 0f; return; }
            if ((regionTime += Time.deltaTime) < 1f) return;
            region = here;
            GameUI.Instance.Banner(region, "");
        }

        void Update()
        {
            if (state == State.Field) UpdateRegion();
            Sfx.PlayMusic(boss != null && boss.Engaged ? Sfx.Track.Boss : WatchingTank ? Sfx.Track.Vivarium : Sfx.Track.Field);
            Shader.SetGlobalVector("_TWPlayerPos", player.transform.position);

            var child = Vivarium.TickBreeding(Time.deltaTime);
            if (child != null) OnBorn(child);
            Vivarium.Heal(Time.deltaTime);
            if (AtBase) player.Heal(0.2f * Time.deltaTime);
            if (ShowHud || VivariumOpen) PlayTime += Time.deltaTime;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.tabKey.wasPressedThisFrame) ToggleVivarium();
                else if (VivariumOpen && keyboard.escapeKey.wasPressedThisFrame) CloseVivarium();
            }

            Cursor.lockState = CanControl ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !CanControl;
        }

        public string Objective
        {
            get
            {
                if (CreaturesCaught == 0) return "달팽이를 때려 약하게 만들고 우클릭으로 잡기";
                if (PropsCaught == 0) return "나무나 바위를 우클릭으로 담기";
                if (!openedVivarium) return "Tab으로 비바리움 펼치기";
                if (!placedProp) return "담아 온 것을 비바리움에 놓기";
                if (GuardiansDefeated < guardiansNeeded) return $"지역 수호자 쓰러뜨리기 {GuardiansDefeated}/{guardiansNeeded}";
                return "물과 바람 달팽이로 거대 군소 잡기";
            }
        }

        public Vector3? ObjectivePoint
        {
            get
            {
                if (state != State.Field) return null;
                if (CreaturesCaught == 0) return Closest(Combatant.All.OfType<Creature>().Where(c => c.Team == Team.Wild && !c.IsGuardian).Select(c => c.Center));
                if (PropsCaught == 0) return Closest(ShrinkableProp.All.Select(p => p.Center));
                if (!openedVivarium || !placedProp) return null;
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

        public IShrinkable CatchTarget
        {
            get
            {
                var target = CanControl ? player.AimedShrinkable() : null;
                return target != null && target.CanShrink(out _) ? target : null;
            }
        }

        public void StartGame()
        {
            state = State.Field;
            GameUI.Instance.HideTitle();
        }

        public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        public void ToggleVivarium()
        {
            if (VivariumOpen) CloseVivarium();
            else if (state == State.Field) OpenVivarium();
        }

        public void OpenVivarium()
        {
            if (InBattle) { GameUI.Instance.Toast("전투 중에는 비바리움을 펼칠 수 없습니다"); return; }
            state = State.Vivarium;
            openedVivarium = true;
            Sfx.Play(Sound.EnterJar);
            atmosphere.SetIndoor(true);
            tank.PlaceOnTable();
            tank.Editor.ResetView();
            GameUI.Instance.vivarium.gameObject.SetActive(true);
        }

        public void CloseVivarium()
        {
            state = State.Field;
            atmosphere.SetIndoor(false);
            tank.Wear();
            GameUI.Instance.vivarium.gameObject.SetActive(false);
        }

        IEnumerator ReturnToBase()
        {
            state = State.Busy;
            RecallAlly();
            yield return GameUI.Instance.Fade(1f);
            player.Teleport(basePoint.position);
            view.Yaw = basePoint.eulerAngles.y;
            state = State.Field;
            yield return GameUI.Instance.Fade(0f);
        }

        public void OnPlayerDown()
        {
            if (state != State.Field) return;
            GameUI.Instance.Toast("쓰러졌습니다");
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
            tank.PlaceOnTable();
            var tinyBoss = tank.AddTinyBoss(database.bossModel);

            Vector3 center = tank.transform.position;
            Vector3 nearPosition = center + new Vector3(1.5f, 4.6f, -tank.Half - 3.5f);
            Vector3 farPosition = center + new Vector3(20f, 27f, -58f);
            var cam = view.transform;
            StartCoroutine(GameUI.Instance.Fade(0f));
            const float duration = 10f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (t > 2f && t - Time.deltaTime <= 2f) Fx.Confetti(center + Vector3.up * 2f, 50);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 2f) / (duration - 2f)));
                cam.position = Vector3.Lerp(nearPosition, farPosition, k);
                cam.LookAt(Vector3.Lerp(tinyBoss.position + Vector3.up * 0.7f, center + Vector3.up * 3f, k));
                yield return null;
            }
            Sfx.Play(Sound.Fanfare, 1f, 0f);
            GameUI.Instance.ShowEnding();
        }

        public void Capture(CreatureInstance creature)
        {
            CreaturesCaught++;
            Vivarium.Add(creature);
            tank.Sync();
        }

        public void Capture(PropData prop, Vector3 at)
        {
            PropsCaught++;
            Vivarium.Give(prop, 1);
            Fx.WorldText(at, "+1 " + prop.displayName, Palette.Cream, 0.11f);
            if (prop.giftCount > 0) Gather(prop.gift, prop.giftCount, at + Vector3.up * 0.7f);
        }

        void Gather(Mat mat, int count, Vector3 at)
        {
            Vivarium.Give(mat, count);
            Fx.WorldText(at, $"+{count} {Materials.Name(mat)}", Materials.Color(mat), 0.1f);
        }

        public void Scoop(Vector3 at)
        {
            var element = WorldLayout.ElementAt(at);
            var mat = element == Element.Water || WorldLayout.SurfaceAt(at.x, at.z) == Surface.Water ? Mat.Water : element == Element.Fire ? Mat.Sand : Mat.Soil;
            Gather(mat, mat == Mat.Water ? 5 : 3, at + Vector3.up);
            Fx.Burst(at, Materials.Color(mat), 8, 3f);
            Sfx.Play(Sound.Recall, 0.4f);
        }

        public void OnGathered(SpeciesData species, Vector3 at)
        {
            if (state == State.Ending) return;
            if (Random.value < 0.1f)
            {
                var finds = System.Array.FindAll(database.props, p => p.element == species.element && p.bonus == 0f);
                var found = finds[Random.Range(0, finds.Length)];
                Vivarium.Give(found, 1);
                GameUI.Instance.Toast($"{species.displayName}의 선물: {found.displayName}");
                return;
            }
            var mat = species.gathers[Random.Range(0, species.gathers.Length)];
            int count = mat <= Mat.Water ? 2 : 1;
            if (VivariumOpen) Gather(mat, count, at);
            else Vivarium.Give(mat, count);
        }

        public void OnPropPlaced(PropData prop)
        {
            placedProp = true;
            if (prop.bonus > 0f) GameUI.Instance.Toast($"{ElementChart.Name(prop.element)} 달팽이가 강해졌습니다");
        }

        public void SummonSlot(int index)
        {
            if (Vivarium.Slots[index] != null) Summon(Vivarium.Slots[index]);
        }

        public void Summon(CreatureInstance creature)
        {
            if (Vivarium.Out == creature) return;
            if (creature.Fainted) { GameUI.Instance.Toast("아직 기절해 있습니다"); return; }
            RecallAlly();
            Vector3 position = player.transform.position + player.transform.right * 1.8f;
            Ally = Creature.SpawnAlly(creature, Vivarium, position);
            Vivarium.Out = creature;
            tank.Sync();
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
            Vivarium.Out = null;
            tank.Sync();
        }

        public void UseAllySkill()
        {
            if (Ally != null) Ally.UseSkill();
        }

        public void OnAllyFainted(Creature ally)
        {
            GameUI.Instance.Toast($"{ally.Label} 기절");
            RecallAlly();
        }

        public void OnWildKilled(Creature creature)
        {
            int exp = creature.IsGuardian ? 50 : 10;
            Fx.WorldText(creature.Center + Vector3.up, $"경험치 +{exp}", Palette.Gold, 0.13f);
            if (!player.GainExp(exp)) return;
            GameUI.Instance.Toast($"레벨 {player.Growth.Level}");
            Sfx.Play(Sound.Fanfare, 0.7f, 0f);
            Fx.Confetti(player.Center, 30);
        }

        public void OnGuardianDefeated(Element element)
        {
            Vivarium.Blessings.Add(element);
            GameUI.Instance.Banner($"{ElementChart.Name(element)} 수호자 처치", $"{ElementChart.Name(element)} 달팽이가 강해졌습니다");
            Sfx.Play(Sound.Fanfare, 0.9f, 0f);
            Fx.Confetti(player.Center, 40);
            UpdateGateLabel();
            if (GuardiansDefeated == guardiansNeeded) StartCoroutine(OpenGate());
        }

        void UpdateGateLabel() => gateLabel.SetText(GuardiansDefeated >= guardiansNeeded
            ? ""
            : $"수호자 {GuardiansDefeated}/{guardiansNeeded}");

        IEnumerator OpenGate()
        {
            yield return new WaitForSeconds(3f);
            GameUI.Instance.Banner("북쪽 관문이 열렸습니다", "");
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

        void OnBorn(CreatureInstance child)
        {
            Births++;
            Sfx.Play(Sound.Birth, 0.9f, 0f);
            GameUI.Instance.Toast($"{child.Label} 태어남");
            tank.Sync();
        }
    }
}
