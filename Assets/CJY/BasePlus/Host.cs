using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;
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
        public Glow Glow { get; private set; }
        public Harvest Harvest { get; private set; }

        public SlotDrag Slots => slots;
        public SnailPick Pick { get; private set; }
        public SlotNames Names { get; private set; }

        JarScreen screen;
        SlotDrag slots;
        HitPrompt hits;
        TypeTags types;
        Crowns crowns;
        TankLens lens;
        CatchCircle circle;
        TitleSpot title;
        Rules rules;
        RideGather rideGather;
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
            go.AddComponent<Spacing>();
            go.AddComponent<Mating>();
            NetModels.Put(GameManager.Instance.database);
        }

        /// 다른 컴포넌트의 Start가 모두 끝난 다음 프레임에 준비한다.
        void Prepare()
        {
            Game = GameManager.Instance;
            Ui = GameUI.Instance;
            Hud = Ui.prompt.transform.parent;
            var data = Game.HasSave ? BaseSave.Load() : new BaseSave();
            Glow = new Glow(Game.database);
            Harvest = new Harvest(Game);
            gameObject.AddComponent<WaterBefore>();
            gameObject.AddComponent<WaterAfter>();
            Jars = new JarStore(this, data);
            Desk = new JarDesk(this);
            Pins = new MapPins(this, data);
            Tutorial = new Tutorial(this, data);
            screen = new JarScreen(this);
            slots = new SlotDrag(this);
            hits = new HitPrompt(this);
            types = new TypeTags(this);
            crowns = new Crowns(this);
            lens = new TankLens(this);
            circle = new CatchCircle(this);
            rules = new Rules(this);
            gameObject.AddComponent<RulesBefore>().rules = rules;
            gameObject.AddComponent<RulesAfter>().rules = rules;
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
            Tutorial.Update();
            Desk.Update();
            Pick.Update();
            Harvest.Update();
            rideGather.Update();
            Jars.Tick(Time.deltaTime);
        }

        public void Late()
        {
            lens.Late();
            hits.Late();
            Desk.Late();
            screen.Late();
            slots.Late();
            Names.Late();
            Pick.Late();
            types.Late();
            crowns.Late();
            circle.Late();
            rules.Late();
            rideGather.Late();
            NetModels.Match(Game);
            Pins.Late();
            Tutorial.Late();
            Glow.Tick(Game.player.transform.position);
        }

        public bool InBattle =>
            Game.boss != null && Game.boss.Engaged || Combatant.All.OfType<Creature>().Any(c => c.IsGuardian && c.IsAggressive);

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
            Tutorial.Save(data);
            data.Write();
        }

        void OnDestroy()
        {
            if (!ready) return;
            Pick.Dispose();
            rideGather.Dispose();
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
