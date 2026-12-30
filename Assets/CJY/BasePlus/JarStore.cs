using System;
using System.Collections.Generic;
using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 비바리움 하나. 지금 메고 있는 것의 내용은 기존 게임이 들고 있고, 나머지는 여기 넣어 둔다.
    public class Jar
    {
        public string name;
        /// 책상에서의 자리. 메고 있으면 -1
        public int seat = -1;
        public readonly CreatureInstance[] slots = new CreatureInstance[Vivarium.Capacity];
        public readonly List<Egg> eggs = new List<Egg>();
        public readonly List<PlacedProp> props = new List<PlacedProp>();
        public float[][] sim;
        public int backdrop = 1, lamp;
        public bool Placed => seat >= 0;
    }

    /// 비바리움은 하나만 메고 다닌다. 새로 만든 것은 거점 책상에 놓이고, 메고 있는 것과 바꿔 끼운다.
    public class JarStore
    {
        /// 처음에 하나, 그 뒤로 이만큼 레벨이 오를 때마다 하나씩 더 만들 수 있다.
        public const int LevelsPerJar = 3, MaxMade = 6;
        const int TraitBits = 0xFF;
        /// 가운데부터 채운다.
        static readonly int[] SeatOrder = { 2, 3, 1, 4, 0, 5 };

        /// 튜토리얼에서도 만들기 때문에 시작하는 곳 둘레에서 얻는 재료만 쓴다.
        public static readonly (Mat mat, int count)[] Cost = { (Mat.Soil, 10), (Mat.Fiber, 4), (Mat.Wood, 4) };

        public readonly List<Jar> All = new List<Jar>();
        public Jar Active { get; private set; }
        /// 첫 비바리움을 만들기 전. 잡은 달팽이는 메고 있을 칸에 그대로 담아 두고, 모습과 화면만 감춘다.
        public bool Bare { get; private set; }

        readonly Host host;
        Egg lastEgg;
        GameManager Game => host.Game;
        Vivarium Home => Game.Vivarium;
        VivariumTank Tank => Game.tank;

        public IEnumerable<Jar> Placed => All.Where(j => j.Placed).OrderBy(j => j.seat);
        /// Placed.Any()와 같지만 정렬하지 않는다. 매 프레임 묻는 곳에서 쓴다.
        public bool AnyPlaced => All.Exists(j => j.Placed);
        /// 처음부터 메고 있던 것은 치지 않는다.
        public int Made => All.Count - 1;
        public int Allowed => Mathf.Min(MaxMade, 1 + Game.player.Growth.Level / LevelsPerJar);
        public bool Full => Made >= MaxMade;
        public bool CanMake => Made < Allowed;
        /// 다음 것을 만들 수 있게 되는 레벨
        public int NextLevel => Made * LevelsPerJar;

        public JarStore(Host host, BaseSave data)
        {
            this.host = host;
            Bare = !host.Game.HasSave || data.Bare;
            foreach (var record in data.jars) Load(record);
            if (Active == null)
            {
                Active = new Jar { name = "첫 비바리움" };
                All.Insert(0, Active);
            }
            // 예전 저장에서 여러 개 메고 있었거나 마당에 두었던 것, 만들고 아직 놓지 않은 것도 책상으로 옮긴다.
            foreach (var jar in All.Where(j => j != Active && !j.Placed)) jar.seat = FreeSeat();
            for (int i = 0; i < data.kits && Made < MaxMade; i++) AddNew();
        }

        // ---------- 만들기 ----------
        public bool CanCraft => CanMake && Cost.All(c => Home.Whole(c.mat) >= c.count);

        public bool Craft()
        {
            if (!CanCraft) return false;
            foreach (var (mat, count) in Cost) Home.Give(mat, -count);
            if (Bare) Wear();
            else AddNew();
            Sfx.Play(Sound.Craft, 0.8f);
            host.SaveAll();
            return true;
        }

        /// 첫 비바리움은 책상에 두지 않고 바로 등에 멘다.
        public void Wear()
        {
            if (!Bare) return;
            Bare = false;
            Tank.Pulse();
        }

        void AddNew() => All.Add(new Jar { name = NewName(), seat = FreeSeat(), sim = Starter().Snapshot() });

        int FreeSeat() => SeatOrder.First(s => All.All(j => j.seat != s));

        string NewName()
        {
            int number = 2;
            while (All.Any(j => j.name == $"비바리움 {number}")) number++;
            return $"비바리움 {number}";
        }

        /// VivariumTank가 처음 채우는 방식과 같다.
        public TankSim Starter()
        {
            var sim = new TankSim(Tank.Sim.N, Tank.Sim.cell, Tank.Sim.wall);
            var random = new System.Random(All.Count);
            sim.Starter();
            for (int i = 0; i < 180; i++)
            {
                sim.Step(1f / 60f, 0f, 0f);
                if (i % 10 == 0) sim.Grow(random);
            }
            sim.Seed(-1f, 1f, 3.2f, 900);
            return sim;
        }

        // ---------- 바꾸기 ----------
        /// 책상에 놓인 것을 메고, 메고 있던 것을 그 자리에 둔다.
        public void Use(Jar jar)
        {
            if (jar == Active) return;
            Game.RecallAlly();
            (Active.seat, jar.seat) = (jar.seat, -1);
            Stash(Active);
            Active = jar;
            Unstash(jar);
            Sfx.Play(Sound.EnterJar, 0.7f);
            Tank.Pulse();
            GameUI.Instance.Toast($"{jar.name}   달팽이 {Home.Residents.Count()}마리");
            host.SaveAll();
        }

        void Stash(Jar jar)
        {
            Tank.Sync();
            Tank.Editor.Focus(null);
            Tank.Editor.ClearUndo();
            jar.sim = Tank.Sim.Snapshot();
            (jar.backdrop, jar.lamp) = Mood();
            Array.Copy(Home.Slots, jar.slots, jar.slots.Length);
            Array.Clear(Home.Slots, 0, Home.Slots.Length);
            jar.props.Clear();
            jar.props.AddRange(Home.Props);
            foreach (var p in jar.props) Tank.Remove(p);
            jar.eggs.Clear();
            jar.eggs.AddRange(Home.Eggs);
            Home.Eggs.Clear();
            // 화면에 놓인 알을 치우는 길이 부화뿐이다. 알 목록은 이미 비워서 태어나지는 않는다.
            foreach (var egg in jar.eggs) Tank.Hatch(egg);
        }

        void Unstash(Jar jar)
        {
            Tank.Sim.Restore(jar.sim);
            foreach (var p in jar.props) Tank.Spawn(p);
            Array.Copy(jar.slots, Home.Slots, jar.slots.Length);
            Array.Clear(jar.slots, 0, jar.slots.Length);
            Home.Eggs.AddRange(jar.eggs);
            jar.eggs.Clear();
            jar.props.Clear();
            Tank.Sync();
            SetMood(jar.backdrop, jar.lamp);
        }

        (int backdrop, int lamp) Mood()
        {
            if (Tank.Mood == null) return (1, 0);
            var data = new SaveData();
            Tank.Mood.Save(data);
            return (data.backdrop, data.lamp);
        }

        void SetMood(int backdrop, int lamp)
        {
            if (Tank.Mood == null) return;
            for (int i = 0; i < 12 && Mood().backdrop != backdrop; i++) Tank.Mood.NextScene();
            bool lit = false;
            for (int i = 0; i < 12 && Mood().lamp != lamp; i++) { Tank.Mood.NextLamp(); lit = true; }
            // 조명을 바꾸면 들판 빛까지 바뀌므로 되돌린다.
            if (lit && !Tank.Opened) Game.atmosphere.SetIndoor(false);
        }

        /// 두고 온 비바리움에서도 달팽이는 쉰다. 알은 그대로 멈춰 있다가 다시 메면 이어서 익는다.
        public void Tick(float dt)
        {
            if (Game.InTitle) return;
            ShowEggs();
            foreach (var jar in All)
            {
                if (jar == Active) continue;
                foreach (var c in jar.slots)
                {
                    if (c == null) continue;
                    c.HpRatio += Vivarium.HealPerSecond * dt;
                    c.rest = Mathf.Max(0f, c.rest - dt);
                }
            }
        }

        /// 반도에서 받은 알은 비바리움 화면에 놓이지 않아 깨어나거나 바꿀 때 오류가 났다. 새 알이 보이면 바로 놓는다.
        void ShowEggs()
        {
            var newest = Home.Eggs.Count > 0 ? Home.Eggs[Home.Eggs.Count - 1] : null;
            if (newest == lastEgg) return;
            lastEgg = newest;
            Tank.Sync();
        }

        public IEnumerable<CreatureInstance> Residents(Jar jar) => jar == Active ? Home.Slots : jar.slots;
        public int Eggs(Jar jar) => jar == Active ? Home.Eggs.Count : jar.eggs.Count;

        // ---------- 저장 ----------
        public void Save(BaseSave data)
        {
            data.jars = All.Select(Record).ToArray();
            data.owned = !Bare;
        }

        BaseSave.JarRecord Record(Jar jar)
        {
            var record = new BaseSave.JarRecord { name = jar.name, active = jar == Active, seat = jar.seat };
            if (jar == Active) return record;
            record.slots = jar.slots.Select(c => new SaveData.CreatureRecord(c)).ToArray();
            record.notes = jar.slots.Select(c => c == null ? new SnailRecord() : Plus.Book.Of(c)).ToArray();
            record.eggs = jar.eggs.Select(e => new SaveData.EggRecord { child = new SaveData.CreatureRecord(e.child), left = e.left, total = e.total }).ToArray();
            record.props = jar.props.Select(p => new SaveData.PlacedRecord { prop = p.data.name, x = p.x, z = p.z, yaw = p.yaw, lift = p.lift, scale = p.scale, growth = p.growth }).ToArray();
            record.tank = Array.ConvertAll(jar.sim, SaveData.Pack);
            (record.backdrop, record.lamp) = (jar.backdrop, jar.lamp);
            return record;
        }

        void Load(BaseSave.JarRecord record)
        {
            var jar = new Jar { name = record.name, backdrop = record.backdrop, lamp = record.lamp };
            All.Add(jar);
            if (record.active) { Active = jar; return; }
            if (record.seat >= 0 && record.seat < MaxMade && All.All(j => j.seat != record.seat)) jar.seat = record.seat;
            jar.sim = Array.ConvertAll(record.tank, SaveData.Unpack);
            for (int i = 0; i < Mathf.Min(record.slots.Length, jar.slots.Length); i++)
            {
                var c = jar.slots[i] = record.slots[i].Load(Game.database);
                if (c != null) Remember(c, record.notes[i]);
            }
            foreach (var e in record.eggs)
            {
                var child = e.child.Load(Game.database);
                if (child == null) continue;
                child.traits = (Trait)((int)child.traits & TraitBits);
                jar.eggs.Add(new Egg { child = child, left = e.left, total = e.total });
            }
            jar.props.AddRange(record.props.Select(p => p.Load(Game.database)).Where(p => p != null));
        }

        /// SnailBook은 메고 있는 비바리움만 세어 번호를 매긴다. 번호가 겹치지 않게 새로 받고 내용만 옮긴다.
        static void Remember(CreatureInstance c, SnailRecord note)
        {
            c.traits = (Trait)((int)c.traits & TraitBits);
            var own = Plus.Book.Of(c);
            (own.nickname, own.size, own.food, own.clean, own.mood, own.love, own.crown) = (note.nickname, note.size, note.food, note.clean, note.mood, note.love, note.crown);
            if (note.nature != Nature.None) own.nature = note.nature;
        }
    }
}
