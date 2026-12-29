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
        public bool placed;
        public Vector3 position;
        public float yaw;
        public readonly CreatureInstance[] slots = new CreatureInstance[Vivarium.Capacity];
        public readonly List<Egg> eggs = new List<Egg>();
        public readonly List<PlacedProp> props = new List<PlacedProp>();
        public float[][] sim;
        public int backdrop = 1, lamp;
    }

    /// 비바리움 여러 개를 만들고, 메고 있는 것과 바꿔 끼운다.
    public class JarStore
    {
        public const int LevelsPerJar = 3;
        public const int MaxCarried = 5, MaxPlaced = 6;
        const int TraitBits = 0xFF;

        public static readonly (Mat mat, int count)[] Cost = { (Mat.Sand, 10), (Mat.Stone, 6), (Mat.Wood, 4) };

        public readonly List<Jar> All = new List<Jar>();
        public Jar Active { get; private set; }
        public int Kits { get; private set; }

        readonly Host host;
        GameManager Game => host.Game;
        Vivarium Home => Game.Vivarium;
        VivariumTank Tank => Game.tank;

        public IEnumerable<Jar> Carried => All.Where(j => !j.placed);
        public IEnumerable<Jar> Placed => All.Where(j => j.placed);
        public int CarryLimit => Mathf.Min(MaxCarried, 1 + Game.player.Growth.Level / LevelsPerJar);
        public bool CanCarryMore => Carried.Count() < CarryLimit;
        public bool CanPlaceMore => Placed.Count() < MaxPlaced;
        public bool Full => All.Count + Kits >= MaxPlaced + 1;

        public JarStore(Host host, BaseSave data)
        {
            this.host = host;
            Kits = data.kits;
            foreach (var record in data.jars) Load(record);
            if (Active == null)
            {
                Active = new Jar { name = "첫 비바리움" };
                All.Insert(0, Active);
            }
        }

        // ---------- 만들기 ----------
        public bool CanCraft => !Full && Cost.All(c => Home.Whole(c.mat) >= c.count);

        public bool Craft()
        {
            if (!CanCraft) return false;
            foreach (var (mat, count) in Cost) Home.Give(mat, -count);
            Kits++;
            Sfx.Play(Sound.Craft, 0.8f);
            host.SaveAll();
            return true;
        }

        public Jar Unpack(Vector3 position, float yaw)
        {
            Kits--;
            var jar = new Jar { name = NewName(), placed = true, position = position, yaw = yaw, sim = Starter().Snapshot() };
            All.Add(jar);
            return jar;
        }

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
        /// 다른 비바리움을 멘다. 놓여 있던 것이면 메고 있던 것을 그 자리에 둔다.
        public void Use(Jar jar)
        {
            if (jar == Active) return;
            Game.RecallAlly();
            if (jar.placed)
            {
                (Active.placed, Active.position, Active.yaw) = (true, jar.position, jar.yaw);
                jar.placed = false;
            }
            Stash(Active);
            Active = jar;
            Unstash(jar);
            Sfx.Play(Sound.EnterJar, 0.7f);
            Tank.Pulse();
            GameUI.Instance.Toast($"{jar.name}   달팽이 {Home.Residents.Count()}마리");
            host.SaveAll();
        }

        public void UseNext()
        {
            var carried = Carried.ToList();
            if (carried.Count > 1) Use(carried[(carried.IndexOf(Active) + 1) % carried.Count]);
        }

        public void PickUp(Jar jar)
        {
            if (!jar.placed || !CanCarryMore) return;
            jar.placed = false;
            Sfx.Play(Sound.Recall, 0.7f);
            GameUI.Instance.Toast($"{jar.name} 챙김   X로 바꿔 멥니다");
            host.SaveAll();
        }

        public void PutDown(Jar jar, Vector3 position, float yaw)
        {
            if (jar == Active) UseNext();
            if (jar == Active) return;
            (jar.placed, jar.position, jar.yaw) = (true, position, yaw);
        }

        void Stash(Jar jar)
        {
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

        /// 두고 온 비바리움에서도 달팽이는 쉬고 알은 익는다.
        public void Tick(float dt)
        {
            if (Game.InTitle) return;
            foreach (var jar in All)
            {
                if (jar == Active) continue;
                foreach (var c in jar.slots)
                {
                    if (c == null) continue;
                    c.HpRatio += Vivarium.HealPerSecond * dt;
                    c.rest = Mathf.Max(0f, c.rest - dt);
                }
                foreach (var egg in jar.eggs) egg.left = Mathf.Max(0f, egg.left - dt);
            }
        }

        public IEnumerable<CreatureInstance> Residents(Jar jar) => jar == Active ? Home.Slots : jar.slots;
        public int Eggs(Jar jar) => jar == Active ? Home.Eggs.Count : jar.eggs.Count;

        // ---------- 저장 ----------
        public void Save(BaseSave data)
        {
            data.kits = Kits;
            data.jars = All.Select(Record).ToArray();
        }

        BaseSave.JarRecord Record(Jar jar)
        {
            var record = new BaseSave.JarRecord { name = jar.name, active = jar == Active, placed = jar.placed, position = jar.position, yaw = jar.yaw };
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
            var jar = new Jar { name = record.name, placed = record.placed, position = record.position, yaw = record.yaw, backdrop = record.backdrop, lamp = record.lamp };
            All.Add(jar);
            if (record.active) { Active = jar; return; }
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
            (own.nickname, own.size, own.food, own.clean, own.mood, own.love) = (note.nickname, note.size, note.food, note.clean, note.mood, note.love);
        }
    }
}
