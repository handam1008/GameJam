using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BasePlus
{
    /// 씬 파일을 고치지 않고, SnailPlus가 있는 씬이 열릴 때마다 스스로 붙는다.
    /// GameManager(-100)와 플레이어보다 먼저 키를 받아야 해서 순서가 앞선다.
    [DefaultExecutionOrder(-150)]
    public class Host : MonoBehaviour
    {
        /// 기존 게임이 모르는 쪽 번호를 쓰면, 게임은 메뉴 상태가 되고 화면은 우리가 그린다.
        public const Page JarPage = (Page)20, IntroPage = (Page)21;

        public GameManager Game { get; private set; }
        public GameUI Ui { get; private set; }
        public Transform Hud { get; private set; }
        public JarStore Jars { get; private set; }
        public JarDesk Desk { get; private set; }
        public MapPins Pins { get; private set; }
        public Tutorial Tutorial { get; private set; }
        public SwimLesson Swim { get; private set; }
        public BreedLesson Breed { get; private set; }
        public Glow Glow { get; private set; }
        public Harvest Harvest { get; private set; }

        public SlotDrag Slots => slots;
        public SnailPick Pick { get; private set; }
        public Tempers Tempers { get; private set; }
        public SlotNames Names { get; private set; }

        JarScreen screen;
        SlotDrag slots;
        HitPrompt hits;
        TypeTags types;
        Crowns crowns;
        TankLens lens;
        TitleSpot title;
        Rules rules;
        RideGather rideGather;
        SunHeat heat;
        SnowTrail snow;
        ClamGuard clams;
        WaterPace fins;
        LadderGuard rungs;
        Collapse collapse;
        CraftSheet craft;
        HeroRig hero;
        Opening opening;
        bool ready;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= Attach;
            SceneManager.sceneLoaded += Attach;
        }

        static void Attach(Scene scene, LoadSceneMode mode)
        {
            if (FindAnyObjectByType<Plus>() == null || FindAnyObjectByType<Host>() != null) return;
            var go = new GameObject("BasePlus");
            go.AddComponent<Host>().title = new TitleSpot(GameManager.Instance);
            // 비바리움이 아직 없으면 시작 화면에 보여 줄 것이 없어서, 연출의 마지막 장면을 배경으로 쓴다.
            bool saved = GameManager.Instance.HasSave, bare = !saved || BaseSave.Load().Bare;
            var hero = GameManager.Instance.player.GetComponentInChildren<HeroRig>();
            if (hero != null) hero.bare = bare;
            if (bare) (go.GetComponent<Host>().opening = go.AddComponent<Opening>()).played = saved;
            go.AddComponent<Spacing>();
            go.AddComponent<Mating>();
            NetModels.Put(GameManager.Instance.database);
        }

        /// 다른 컴포넌트의 Start가 모두 끝난 다음 프레임에 준비한다.
        void Prepare()
        {
            Game = GameManager.Instance;
            Ui = GameUI.Instance;
            hero = Game.player.GetComponentInChildren<HeroRig>();
            Hud = Ui.prompt.transform.parent;
            var data = Game.HasSave ? BaseSave.Load() : new BaseSave();
            Glow = new Glow(Game.database);
            Harvest = new Harvest(Game);
            gameObject.AddComponent<WaterBefore>();
            gameObject.AddComponent<WaterAfter>();
            Jars = new JarStore(this, data);
            Desk = new JarDesk(this);
            Pins = new MapPins(this, data);
            Swim = new SwimLesson(this, data);
            Tutorial = new Tutorial(this, data);
            Breed = new BreedLesson(this, data);
            screen = new JarScreen(this);
            craft = new CraftSheet(this);
            slots = new SlotDrag(this);
            hits = new HitPrompt(this);
            types = new TypeTags(this);
            crowns = new Crowns(this);
            lens = new TankLens(this);
            rules = new Rules(this);
            Tempers = new Tempers(this);
            heat = new SunHeat(this, rules.Lava);
            snow = new SnowTrail(Game);
            clams = new ClamGuard(Game);
            fins = new WaterPace(Game);
            rungs = new LadderGuard(Game);
            collapse = new Collapse(this, hero);
            gameObject.AddComponent<RulesBefore>().host = this;
            gameObject.AddComponent<RulesAfter>().host = this;
            rideGather = new RideGather(this);
            Names = new SlotNames(this);
            Pick = new SnailPick(this);
            gameObject.AddComponent<HostLate>().host = this;
            ready = true;
        }

        void Update()
        {
            title.Update();
            if (!ready)
            {
                if (GameManager.Instance == null || GameManager.Instance.tank.Sim == null || Plus.Book == null) return;
                Prepare();
            }
            // 시작 연출이 다 밝아진 뒤에 튜토리얼을 연다.
            if (opening == null)
            {
                Swim.Update();
                Tutorial.Update();
            }
            HoldTab();
            Desk.Update();
            Pick.Update();
            Harvest.Update();
            rideGather.Update();
            clams.Update();
            Jars.Tick(Time.deltaTime);
        }

        /// 원래 게임이 이번 프레임을 판정하기 바로 앞과 바로 뒤
        public void BeforeGame()
        {
            rules.Before();
            Tempers.Before();
            fins.Before();
            rungs.Before();
        }

        public void AfterGame()
        {
            rules.After();
            Tempers.After();
            heat.After();
            fins.After();
            rungs.After();
        }

        /// 비바리움이 없으면 펼칠 수도 없다. 이번 프레임만 쉬게 하면 PlusLate가 다시 켠다.
        void HoldTab()
        {
            if (!Jars.Bare || !Game.CanControl || Keyboard.current == null || !Keyboard.current.tabKey.wasPressedThisFrame) return;
            Game.enabled = false;
            Ui.Toast("아직 비바리움이 없습니다");
        }

        public void Late()
        {
            if (hero != null) hero.bare = Jars.Bare;
            if (Jars.Bare && Ui.controlHint.text.StartsWith("Tab")) Ui.controlHint.text = "";
            lens.Late();
            hits.Late();
            Desk.Late();
            screen.Late();
            craft.Late();
            collapse.Late();
            slots.Late();
            Names.Late();
            Pick.Late();
            types.Late();
            crowns.Late();
            rules.Late();
            heat.Late();
            snow.Late();
            rideGather.Late();
            NetModels.Match(Game);
            Pins.Late();
            Swim.Late();
            Tutorial.Late();
            Breed.Late();
            Glow.Tick(Game.player.transform.position);
        }

        public bool InBattle =>
            Game.boss != null && Game.boss.Engaged || Combatant.All.OfType<Creature>().Any(c => c.Rank != Rank.Normal && c.IsAggressive);

        /// 비바리움 내용은 원래 저장과 우리 저장에 나뉘어 있어 항상 함께 적는다.
        public void SaveAll()
        {
            Game.SendMessage("Save");
            Plus.Book.Touch();
            Write();
        }

        public void Write()
        {
            var data = new BaseSave();
            Jars.Save(data);
            Pins.Save(data);
            Swim.Save(data);
            Breed.Save(data);
            Tutorial.Save(data);
            data.Write();
        }

        void OnDestroy()
        {
            if (!ready) return;
            Pick.Dispose();
            Tutorial.Dispose();
            rideGather.Dispose();
            Tempers.Dispose();
            heat.Dispose();
            snow.Dispose();
            fins.Dispose();
            // '처음부터'를 누르면 원래 저장이 지워진 채로 씬이 다시 열린다.
            if (System.IO.File.Exists(SaveData.FilePath)) Write();
            else BaseSave.Delete();
        }
    }

    /// SnailPlus(200)가 화면을 다 고친 뒤에 덧입힌다.
    [DefaultExecutionOrder(300)]
    public class HostLate : MonoBehaviour
    {
        public Host host;
        void LateUpdate() => host.Late();
    }
}
