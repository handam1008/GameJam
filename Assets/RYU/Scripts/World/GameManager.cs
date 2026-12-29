using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TinyWorld
{
    public enum Page { None, Map, Dex, Craft, Pause, Talk, Race, Place, Achievements }

    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour, IField, IGatherSite, ICompanions, IPantry
    {
        enum State { Title, Intro, Field, Vivarium, Menu, Busy, Ending }

        const float SightRadius = 65f;
        const float TowerSightRadius = 260f;
        const float SaveSeconds = 30f;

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
        public int guardiansNeeded = 4;

        public readonly Vivarium Vivarium = new Vivarium();
        public readonly Workshop Workshop = new Workshop();
        public readonly Dex Dex = new Dex();
        public readonly MapProgress Places = new MapProgress();
        public readonly Notes Notes = new Notes();
        public readonly Achievements Achievements = new Achievements();
        public int Gold { get; set; } = SaveData.StartGold;
        public Explored Explored { get; private set; }
        public Hazards Hazards { get; private set; }
        public Page Page { get; private set; }
        public Creature Ally { get; private set; }
        public int CreaturesCaught { get; private set; }
        public int PropsCaught { get; private set; }
        public int Births { get; private set; }
        public int GuardiansDefeated => Vivarium.Blessings.Count;
        public float PlayTime { get; private set; }

        State state = State.Title;
        bool openedVivarium;
        bool summoned;
        Vector3 revealedAt = Vector3.positiveInfinity;
        WorldLayout.Region region;
        float regionTime;
        SaveData saved;
        float saveLeft = SaveSeconds;
        Transform tinyBoss;

        public bool HasSave => saved != null;
        bool CanSave => state == State.Field || state == State.Vivarium || state == State.Menu;
        public bool InTitle => state == State.Title;
        public bool VivariumOpen => state == State.Vivarium;
        public bool WatchingTank => state == State.Vivarium || state == State.Ending;
        public bool CanControl => state == State.Field;
        public bool CanTakeDamage => state == State.Field;
        public float SpeedScale => Hazards.SpeedScale;
        public bool ShowHud => state == State.Field || state == State.Busy;
        bool AtBase => state == State.Field && Vector3.Distance(player.transform.position, basePoint.position) < WorldLayout.BaseRadius;
        bool InBattle => boss != null && boss.Engaged || Combatant.All.OfType<Creature>().Any(c => c.Rank != Rank.Normal && c.IsAggressive);

        void Awake()
        {
            Instance = this;
            Hazards = GetComponent<Hazards>();
            Explored = new Explored(WorldLayout.Origin, WorldLayout.Size, 4.4f);
            Achievements.Load();
            Vivarium.Mix = (a, b) => database.MixOf(a, b);
            saved = SaveData.Load();
            if (saved != null) { Restore(); return; }
            Vivarium.Give(Mat.Soil, 15);
            Vivarium.Give(Mat.Water, 15);
            Vivarium.Give(Mat.Sand, 8);
        }

        void Restore()
        {
            Vivarium.Load(saved, database);
            Workshop.Load(saved);
            Dex.Load(saved, database);
            Places.Load(saved);
            Explored.Load(saved);
            Notes.Load(saved.notes);
            Gold = saved.gold;
            CreaturesCaught = saved.creaturesCaught;
            PropsCaught = saved.propsCaught;
            Births = saved.births;
            PlayTime = saved.playTime;
            openedVivarium = saved.openedVivarium;
            summoned = saved.summoned;
            Achievements.Restore(this);
        }

        void Save()
        {
            saveLeft = SaveSeconds;
            bool safe = !InBattle;
            var data = new SaveData
            {
                level = player.Growth.Level,
                exp = player.Growth.Exp,
                position = !safe ? basePoint.position : HouseDoor.Inside != null ? HouseDoor.Inside.Step : player.transform.position,
                yaw = safe ? view.Yaw : basePoint.eulerAngles.y,
                mapWidth = WorldLayout.Size.x,
                creaturesCaught = CreaturesCaught,
                propsCaught = PropsCaught,
                births = Births,
                playTime = PlayTime,
                openedVivarium = openedVivarium,
                summoned = summoned,
                landmarks = Landmark.All.Where(l => l.Done).Select(l => l.SaveKey).ToArray(),
                notes = Notes.Save(),
                gold = Gold
            };
            Vivarium.Save(data);
            Workshop.Save(data);
            Dex.Save(data);
            Places.Save(data);
            Explored.Save(data);
            tank.Save(data);
            data.Write();
            Achievements.Write();
        }

        void OnApplicationQuit()
        {
            if (CanSave) Save();
        }

        void Start()
        {
            tank.Build(Vivarium, database, saved);
            view.FrameSnail(tank, database.SpeciesNamed("Snail_Apple"));
            if (saved != null)
            {
                player.Restore(saved.level, saved.exp);
                foreach (var landmark in Landmark.All.Where(l => l.SavedIn(saved.landmarks))) landmark.Restore();
                gate.gameObject.SetActive(GuardiansDefeated < guardiansNeeded);
            }
            UpdateGateLabel();
            region = RegionHere();
        }

        WorldLayout.Region RegionHere() => WorldLayout.RegionAt(player.transform.position.x, player.transform.position.z);

        void UpdateRegion()
        {
            var here = RegionHere();
            if (here.key == region.key) { regionTime = 0f; return; }
            if ((regionTime += Time.deltaTime) < 1f) return;
            region = here;
            atmosphere.Enter(region.key);
            GameUI.Instance.Banner(region.name, "");
        }

        static readonly int PlayerPosId = Shader.PropertyToID("_TWPlayerPos");

        void Update()
        {
            if (state == State.Field)
            {
                UpdateRegion();
                Explore();
            }
            if (boss != null && state != State.Busy && state != State.Ending) boss.Refresh();
            Sfx.PlayMusic(boss != null && boss.Engaged ? Sfx.Track.Boss : WatchingTank ? Sfx.Track.Vivarium : Sfx.Track.Field);
            Shader.SetGlobalVector(PlayerPosId, player.transform.position);

            var egg = Vivarium.TickEggs(Time.deltaTime);
            if (egg != null) OnBorn(egg);
            Vivarium.Heal(Time.deltaTime);
            Vivarium.Rest(Time.deltaTime);
            if (AtBase) player.Heal(0.2f * Time.deltaTime);
            if (ShowHud || VivariumOpen) PlayTime += Time.deltaTime;
            if (CanSave && (saveLeft -= Time.deltaTime) <= 0f) Save();
            if (state != State.Title && state != State.Intro) GameUI.Instance.achievementCard.Add(Achievements.Tick(this, Time.deltaTime));

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.tabKey.wasPressedThisFrame) ToggleVivarium();
                else if (keyboard.mKey.wasPressedThisFrame) TogglePage(Page.Map);
                else if (keyboard.bKey.wasPressedThisFrame) TogglePage(Page.Dex);
                else if (keyboard.cKey.wasPressedThisFrame) TogglePage(Page.Craft);
                else if (keyboard.jKey.wasPressedThisFrame) TogglePage(Page.Achievements);
                else if (keyboard.xKey.wasPressedThisFrame) SwitchWeapon();
                else if (keyboard.escapeKey.wasPressedThisFrame) Back();
            }

            Cursor.lockState = CanControl ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !CanControl;
        }

        void Explore()
        {
            var here = player.transform.position;
            if ((here - revealedAt).sqrMagnitude > 9f)
            {
                revealedAt = here;
                Explored.Reveal(here.x, here.z, SightRadius);
            }
            Landmark tower = null;
            foreach (var l in Landmark.All)
                if (l.kind == LandmarkKind.Tower && !l.Done && l.Near(here)) { tower = l; break; }
            if (tower == null) return;
            tower.Finish();
            Explored.Reveal(here.x, here.z, TowerSightRadius);
            Sfx.Play(Sound.Fanfare, 0.7f, 0f);
            GameUI.Instance.Banner(tower.title, "주변 지도가 밝아졌습니다");
        }

        void Back()
        {
            if (state == State.Menu) ClosePage();
            else if (VivariumOpen && tank.Editor.Focused != null) tank.Editor.Focus(null);
            else if (VivariumOpen) CloseVivarium();
            else TogglePage(Page.Pause);
        }

        public void TogglePage(Page page)
        {
            if (state == State.Menu && Page == page) { ClosePage(); return; }
            if (state != State.Field && state != State.Menu || Page == Page.Race) return;
            if (InBattle && page != Page.Pause) { GameUI.Instance.Toast("전투 중에는 열 수 없습니다"); return; }
            state = State.Menu;
            Page = page;
            Feel.Pause(page == Page.Pause);
            Sfx.Play(Sound.Page, 0.6f);
            GameUI.Instance.ShowPage(page);
        }

        public void ClosePage()
        {
            state = State.Field;
            Page = Page.None;
            Feel.Pause(false);
            Sfx.Play(Sound.Page, 0.4f, 0f, 0.85f);
            GameUI.Instance.ShowPage(Page.None);
        }

        public void Travel(Vector3 position)
        {
            ClosePage();
            StartCoroutine(TravelTo(position, basePoint.eulerAngles.y));
        }

        public System.Func<SpeciesData[], SpeciesData> PickSpecies = kinds => kinds[Random.Range(0, kinds.Length)];
        public System.Func<SpeciesData, WildZone, int> PickLevel = (kind, zone) => Random.Range(zone.minLevel, zone.maxLevel + 1);

        Element NextGuardian => Quests.NextGuardian(Vivarium.Blessings);
        bool BossAway => boss != null && boss.Away;
        bool CanMakeNet => Workshop.CanMake(TinyWorld.Craft.Net, Vivarium);
        static (Mat mat, int count)[] NetCosts => Workshop.Recipes[(int)TinyWorld.Craft.Net].costs;

        public string Objective
        {
            get
            {
                if (CreaturesCaught == 0) return Workshop.AnyNet ? "달팽이 1마리 잡기" : CanMakeNet ? "그물 만들기" : "그물 재료 모으기";
                return NextGuardian != Element.None ? $"{Quests.GuardianName(NextGuardian)} 잡기" : BossAway ? "작은 세계 둘러보기" : "거대 군소 잡기";
            }
        }

        public string ObjectiveNote
        {
            get
            {
                if (CreaturesCaught == 0)
                {
                    if (Workshop.AnyNet) return "좌클릭으로 때려 약하게 만들고 우클릭으로 잡기";
                    if (CanMakeNet) return "C를 눌러 그물 고르기";
                    return "덤불과 나무를 우클릭   " + string.Join("   ", NetCosts.Select(c => $"{Materials.Name(c.mat)} {Mathf.Min(Vivarium.Whole(c.mat), c.count)}/{c.count}"));
                }
                if (NextGuardian == Element.None) return BossAway ? "거대 군소는 시간이 지나면 다시 나타납니다" : "물과 바람 달팽이로 보호막 깨기";
                return $"레벨 {Quests.GuardianLevel(NextGuardian)}   수호신 {GuardiansDefeated}/{guardiansNeeded}";
            }
        }

        public string KeyTip => CreaturesCaught == 0 ? "" : !summoned ? "숫자키 달팽이 꺼내기" : !openedVivarium ? "Tab 비바리움 펼치기" : "";

        public Vector3? ObjectivePoint
        {
            get
            {
                if (state != State.Field && state != State.Menu || HouseDoor.Inside != null) return null;
                if (CreaturesCaught == 0)
                {
                    Vector3? best = null;
                    if (Workshop.AnyNet)
                    {
                        foreach (var c in Combatant.All)
                            if (c is Creature creature && creature.Team == Team.Wild && creature.Rank == Rank.Normal) Closer(ref best, creature.Center);
                        return best;
                    }
                    if (CanMakeNet) return null;
                    foreach (var p in ShrinkableProp.All)
                        if (NetNeeds(p.Data)) Closer(ref best, p.Center);
                    if (best != null) return best;
                    foreach (var z in WildZone.All)
                        if (AnyNetNeeds(z.props)) Closer(ref best, z.transform.position);
                    return best;
                }
                if (NextGuardian == Element.None) return boss != null && !BossAway ? boss.Center : (Vector3?)null;
                Vector3? point = null;
                foreach (var z in WildZone.All)
                    if (z.guardian != null && z.guardian.element == NextGuardian) Closer(ref point, z.guardianPoint.position + Vector3.up);
                return point;
            }
        }

        // 목표 표시는 매 프레임 불리므로 LINQ와 람다 없이 찾는다.
        bool NetNeeds(PropData prop)
        {
            if (prop.giftCount <= 0) return false;
            foreach (var c in NetCosts)
                if (c.mat == prop.gift && Vivarium.Whole(c.mat) < c.count) return true;
            return false;
        }

        bool AnyNetNeeds(PropData[] props)
        {
            foreach (var prop in props)
                if (NetNeeds(prop)) return true;
            return false;
        }

        void Closer(ref Vector3? best, Vector3 p)
        {
            var at = player.transform.position;
            if (best == null || (p - at).sqrMagnitude < (best.Value - at).sqrMagnitude) best = p;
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
            if (!InTitle) return;
            state = State.Intro;
            GameUI.Instance.HideTitle();
            StartCoroutine(EnterField());
        }

        IEnumerator EnterField()
        {
            yield return new WaitUntil(() => view.RevealComplete);
            if (saved == null) state = State.Field;
            else if (saved.mapWidth == WorldLayout.Size.x) yield return TravelTo(saved.position, saved.yaw);
            else yield return TravelTo(basePoint.position, basePoint.eulerAngles.y);
        }

        public void Restart()
        {
            SaveData.Delete();
            Reload();
        }

        public void ToTitle()
        {
            Save();
            Reload();
        }

        static void Reload() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ToggleVivarium()
        {
            if (VivariumOpen) CloseVivarium();
            else if (state == State.Field) OpenVivarium();
        }

        public void OpenVivarium()
        {
            if (InBattle) { GameUI.Instance.Toast("전투 중에는 열 수 없습니다"); return; }
            player.Dismount();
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
            Save();
        }

        public IEnumerator TravelTo(Vector3 position, float yaw, System.Action whileDark = null)
        {
            state = State.Busy;
            RecallAlly();
            yield return GameUI.Instance.Fade(1f);
            whileDark?.Invoke();
            player.Teleport(position);
            view.Yaw = yaw;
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
            yield return TravelTo(basePoint.position, basePoint.eulerAngles.y);
            player.HealFull();
        }

        public void BeginEnding()
        {
            state = State.Busy;
            RecallAlly();
            Achievements.Add(Feats.Boss);
            Earn(500, player.Center + Vector3.up);
            Notes.Write(Boss.BeatenKey, PlayTime);
            Save();
        }

        public void PlayEnding() => StartCoroutine(EndingRoutine());

        IEnumerator EndingRoutine()
        {
            yield return GameUI.Instance.Fade(1f);
            state = State.Ending;
            atmosphere.SetIndoor(true);
            tank.PlaceOnTable();
            tinyBoss = tank.AddTinyBoss(database.bossModel);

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

        public void ContinueGame() => StartCoroutine(ContinueRoutine());

        IEnumerator ContinueRoutine()
        {
            GameUI.Instance.ending.gameObject.SetActive(false);
            yield return GameUI.Instance.Fade(1f);
            Destroy(tinyBoss.gameObject);
            atmosphere.SetIndoor(false);
            tank.Wear();
            state = State.Field;
            boss.Refresh();
            Save();
            yield return GameUI.Instance.Fade(0f);
        }

        public bool Capture(CreatureInstance creature, Creature wild)
        {
            CreaturesCaught++;
            Achievements.Catch(creature.species);
            Vivarium.Add(creature);
            tank.Sync();
            Reward(wild);
            return Dex.Own(creature);
        }

        public void Befriend(SpeciesData species)
        {
            var friend = new CreatureInstance { species = species, potential = 1.4f, traits = Vivarium.WildTrait(), growth = CreatureInstance.NewGrowth(player.Growth.Level) };
            Vivarium.Add(friend);
            tank.Sync();
            GameUI.Instance.ShowCapture(friend, Dex.Own(friend));
            Fx.Confetti(player.Center, 40);
            Sfx.Play(Sound.Fanfare, 0.9f, 0f);
        }

        public bool Craft(Craft craft)
        {
            if (!Workshop.Make(craft, Vivarium)) return false;
            Sfx.Play(Sound.Craft, 0.8f);
            return true;
        }

        /// <summary>잠자리채와 만들어 둔 설계도 무기를 차례로 바꿔 든다</summary>
        public void SwitchWeapon()
        {
            if (!CanControl) return;
            if (!Workshop.HoldNext()) { GameUI.Instance.Toast("바꿔 들 무기가 없습니다. 마을에서 설계도를 얻어 만드세요"); return; }
            Sfx.Play(Sound.Craft, 0.5f, 0f, 1.2f);
            GameUI.Instance.Toast(Workshop.HeldName);
        }

        public void Eat(float ratio, Vector3 at)
        {
            player.Heal(ratio);
            Fx.WorldText(at + Vector3.up * 0.6f, $"+{player.MaxHp * ratio:0}", Palette.Heal, 0.13f);
            Fx.Burst(at, Palette.Heal, 14, 3.5f);
            Sfx.Play(Sound.Eat, 0.7f);
        }

        public void EatCake()
        {
            if (Workshop.Count(TinyWorld.Craft.Cake) == 0) { GameUI.Instance.Toast("꿀떡이 없습니다. C로 만드세요"); return; }
            if (player.HpRatio >= 1f) return;
            Workshop.Use(TinyWorld.Craft.Cake);
            Eat(0.5f, player.Center);
        }

        public Landmark NearLandmark => CanControl ? Landmark.Usable(player.transform.position) : null;
        public Interactable NearInteractable => CanControl ? Interactable.Nearest(player.transform.position) : null;

        public bool UseLandmark()
        {
            var landmark = NearLandmark;
            if (landmark == null)
            {
                var near = NearInteractable;
                if (near == null) return false;
                near.Use();
                return true;
            }
            if (landmark.Use()) return true;
            if (landmark.kind == LandmarkKind.Nest && !TakeEgg(landmark)) return true;
            if (landmark.kind == LandmarkKind.Chest) OpenChest(landmark.point.position);
            if (landmark.kind == LandmarkKind.Statue)
            {
                player.HealFull();
                GameUI.Instance.Toast("석상이 깨어났습니다. 지도에서 눌러 이동합니다");
            }
            landmark.Finish();
            Sfx.Play(Sound.Birth, 0.8f, 0f);
            return true;
        }

        bool TakeEgg(Landmark nest)
        {
            var element = WorldLayout.ElementAt(nest.point.position);
            var kinds = (element == Element.None ? database.species : database.AllSpeciesOf(element)).Where(s => !s.notWild && !s.notInNest).ToArray();
            var child = new CreatureInstance { species = PickSpecies(kinds), potential = 1.2f, traits = Vivarium.WildTrait() };
            bool taken = Vivarium.AddEgg(child);
            if (taken) tank.Sync();
            GameUI.Instance.Toast(taken ? "알을 비바리움에 넣었습니다" : "비바리움에 알 자리가 없습니다");
            return taken;
        }

        void OpenChest(Vector3 at)
        {
            var finds = new[] { (Mat.Wood, 4), (Mat.Fiber, 4), (Mat.Honey, 2), (Mat.Pearl, 2) };
            for (int i = 0; i < finds.Length; i++) Gather(finds[i].Item1, finds[i].Item2, at + Vector3.up * (0.8f + i * 0.7f));
            Workshop.Give(TinyWorld.Craft.Net, 3);
            GameUI.Instance.Toast("그물 3개와 재료를 얻었습니다");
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
            if (HouseDoor.Inside != null) return;
            var element = WorldLayout.ElementAt(at);
            var mat = element == Element.Water || WorldLayout.SurfaceAt(at.x, at.z) == Surface.Water ? Mat.Water : element == Element.Fire ? Mat.Sand : Mat.Soil;
            Gather(mat, mat == Mat.Water ? 5 : 3, at + Vector3.up);
            if (mat == Mat.Soil && Random.value < 0.4f) Gather(Mat.Fiber, 1, at + Vector3.up * 1.7f);
            Fx.Burst(at, Materials.Color(mat), 8, 3f);
            Sfx.Play(Sound.Recall, 0.4f);
        }

        public void OnGathered(SpeciesData species, Vector3 at)
        {
            if (state == State.Ending) return;
            if (Random.value < 0.1f)
            {
                var finds = System.Array.FindAll(database.props, p => p.element == species.element && p.bonus == 0f && !p.sold);
                var found = finds[Random.Range(0, finds.Length)];
                Vivarium.Give(found, 1);
                GameUI.Instance.Toast($"{species.displayName}의 선물: {found.displayName}");
                return;
            }
            var mat = species.gathers[Random.Range(0, species.gathers.Length)];
            Gather(mat, at, mat <= Mat.Water ? 2 : 1);
        }

        public void Gather(Mat mat, Vector3 at, int count = 1)
        {
            if (VivariumOpen) Gather(mat, count, at);
            else Vivarium.Give(mat, count);
        }

        public void OnPropPlaced(PropData prop)
        {
            Achievements.Add(Feats.Decor);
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
            summoned = true;
            tank.Sync();
            Fx.Circle(position, ElementChart.Color(creature.species.element), 1.8f, 0.9f);
            Fx.Flash(position + Vector3.up, ElementChart.Color(creature.species.element), 4f, 0.25f);
            Fx.Burst(position + Vector3.up, ElementChart.Color(creature.species.element), 25);
            Sfx.Play(Sound.Summon);
        }

        public void RecallAlly()
        {
            if (Ally == null) return;
            player.Dismount();
            Fx.Burst(Ally.Center, Palette.Cream, 12);
            Sfx.Play(Sound.Recall, 0.6f);
            Ally.Release();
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

        public void OnWildKilled(Creature creature) => Reward(creature);

        void Reward(Creature creature)
        {
            if (creature.Rank == Rank.Alpha) Achievements.Add(Feats.Alpha);
            float scale = creature.Rank == Rank.Guardian ? 5f : creature.Rank == Rank.Alpha ? 2.5f : 1f;
            int worth = 12 + creature.Level * 4;
            int exp = Mathf.RoundToInt(worth * scale);
            int own = Mathf.RoundToInt(worth * (scale + Growth.Bonus(player.Growth.Level, creature.Level)));
            Fx.WorldText(creature.Center + Vector3.up, $"경험치 +{own}", Palette.Gold, 0.13f);
            Fx.Orbs(creature.Center, Mathf.Min(5 + exp / 6, 14), () => GainExp(exp, own));
            Earn(Mathf.RoundToInt((5 + creature.Level) * scale), creature.Center + Vector3.up * 1.7f);
        }

        public void Earn(int gold, Vector3 at)
        {
            Gold += gold;
            Fx.WorldText(at, $"골드 +{gold}", Palette.Cream, 0.13f);
        }

        void GainExp(int exp, int own)
        {
            foreach (var grown in Vivarium.GainExp(exp))
            {
                Dex.Raise(grown);
                if (grown == Vivarium.Out) Ally.LevelUp(Vivarium);
                else GameUI.Instance.Toast($"{grown.species.displayName} 레벨 {grown.Level}");
            }
            tank.Sync();
            float hp = player.MaxHp, attack = player.Attack;
            if (!player.GainExp(own)) return;
            GameUI.Instance.LevelUp(player.Growth.Level, player.MaxHp - hp, player.Attack - attack);
            Fx.LevelUp(player.transform.position, 1.8f);
            Fx.Confetti(player.Center, 40);
            Feel.HitStop(0.12f);
            Feel.Kick(9f);
            Sfx.Play(Sound.LevelUp, 1f, 0f);
        }

        public void OnGuardianDefeated(WildZone zone)
        {
            var element = zone.guardian.element;
            if (!Vivarium.Blessings.Add(element))
            {
                GameUI.Instance.Banner(zone.guardianName, "시간이 지나면 다시 나타납니다");
                Sfx.Play(Sound.Fanfare, 0.9f, 0f);
                return;
            }
            if (Ally != null) Ally.ReadStats(Vivarium);
            GameUI.Instance.Banner(zone.guardianName, $"{ElementChart.Name(element)} 달팽이가 강해졌습니다");
            Sfx.Play(Sound.Fanfare, 0.9f, 0f);
            Fx.Confetti(player.Center, 40);
            UpdateGateLabel();
            if (GuardiansDefeated < Weapon.All.Length) GameUI.Instance.Toast("새 무기를 만들 수 있습니다. C");
            if (GuardiansDefeated == guardiansNeeded) StartCoroutine(OpenGate());
        }

        void UpdateGateLabel() => gateLabel.SetText(GuardiansDefeated >= guardiansNeeded
            ? ""
            : $"수호신 {GuardiansDefeated}/{guardiansNeeded}");

        IEnumerator OpenGate()
        {
            yield return new WaitForSeconds(3f);
            GameUI.Instance.Banner("소라산 관문이 열렸습니다", "");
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

        void OnBorn(Egg egg)
        {
            Births++;
            Dex.Own(egg.child);
            Sfx.Play(Sound.Birth, 0.9f, 0f);
            tank.Hatch(egg);
            GameUI.Instance.Toast($"알에서 {egg.child.species.displayName} 탄생   {Traits.List(egg.child.traits)}".TrimEnd());
        }
    }
}
