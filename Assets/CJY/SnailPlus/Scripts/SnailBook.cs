using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TinyWorld;
using UnityEngine;

namespace SnailPlus
{
    [Serializable]
    public class SnailRecord
    {
        public int id;
        public string nickname = "";
        public float size = 1f;
        public float food = 75f, clean = 75f, mood = 65f, love;
        /// 0 아직 모름, 1 없음, 2 왕관을 쓴 수호신이었음
        public int crown;
        public Nature nature;

        public static readonly float[] LoveSteps = { 10f, 30f, 70f, 130f, 220f };

        public int Hearts => LoveSteps.Count(s => love >= s);
        public float NextLove => Hearts >= LoveSteps.Length ? 1f : Mathf.InverseLerp(Hearts == 0 ? 0f : LoveSteps[Hearts - 1], LoveSteps[Hearts], love);
    }

    /// 달팽이 한 마리마다 이름, 크기, 돌봄 상태를 적어 둔다. 번호는 저장 파일에 함께 남는 traits의 빈 윗자리에 적는다.
    public class SnailBook
    {
        [Serializable]
        class Pages { public List<SnailRecord> records = new List<SnailRecord>(); }

        const int IdShift = 8;
        const float FoodSeconds = 900f, CleanSeconds = 1500f, MoodSeconds = 1200f;
        const float WriteDelay = 1f;

        readonly SnailPlusConfig config;
        readonly Vivarium home;
        readonly Dictionary<int, SnailRecord> records = new Dictionary<int, SnailRecord>();
        readonly System.Random random = new System.Random();
        int last;
        float writeLeft = -1f;

        static string FilePath => Path.Combine(Application.persistentDataPath, "snailplus.json");
        static int IdOf(CreatureInstance c) => (int)c.traits >> IdShift;

        IEnumerable<CreatureInstance> Everyone => home.Residents.Concat(home.Box).Concat(home.Eggs.Select(e => e.child));

        public SnailBook(SnailPlusConfig config, Vivarium home)
        {
            this.config = config;
            this.home = home;
            var saved = Read();
            foreach (var c in Everyone)
            {
                int id = IdOf(c);
                if (id == 0) continue;
                last = Mathf.Max(last, id);
                records[id] = saved.Find(r => r.id == id) ?? new SnailRecord { id = id, size = config.RollSize(new System.Random(id)) };
                // 성격이 생기기 전에 저장된 달팽이
                if (records[id].nature == Nature.None) records[id].nature = RollNature(random);
            }
            Register(null);
        }

        static Nature RollNature(System.Random random) => (Nature)random.Next((int)Nature.Timid, (int)Nature.Mature + 1);

        static List<SnailRecord> Read()
        {
            if (!File.Exists(FilePath)) return new List<SnailRecord>();
            try { return JsonUtility.FromJson<Pages>(File.ReadAllText(FilePath))?.records ?? new List<SnailRecord>(); }
            catch (ArgumentException) { return new List<SnailRecord>(); }
        }

        /// 아직 번호가 없는 달팽이를 적는다. sizeOf는 방금 잡은 야생 달팽이의 크기를 알려 준다.
        public void Register(Func<CreatureInstance, float?> sizeOf)
        {
            foreach (var c in Everyone)
                if (IdOf(c) == 0) Add(c, sizeOf?.Invoke(c) ?? config.RollSize(random));
        }

        void Add(CreatureInstance c, float size)
        {
            c.traits = (Trait)((int)c.traits & ((1 << IdShift) - 1) | ++last << IdShift);
            records[last] = new SnailRecord { id = last, size = size, nature = RollNature(random) };
            int min = config.RuleOf(c.species).minLevel;
            if (c.Level < min) c.growth = CreatureInstance.NewGrowth(min);
            Touch();
        }

        public SnailRecord Of(CreatureInstance c)
        {
            if (!records.TryGetValue(IdOf(c), out var record))
            {
                Add(c, config.RollSize(random));
                record = records[last];
            }
            return record;
        }

        public string NameOf(CreatureInstance c)
        {
            string nickname = Of(c).nickname;
            return string.IsNullOrEmpty(nickname) ? c.species.displayName : nickname;
        }

        public string NatureOf(CreatureInstance c) => config.lines.NameOf(Of(c).nature);

        public string LabelOf(CreatureInstance c) => $"{NameOf(c)} Lv.{c.Level}";

        public void Rename(CreatureInstance c, string nickname)
        {
            nickname = nickname.Trim();
            Of(c).nickname = nickname == c.species.displayName ? "" : nickname;
            Touch();
        }

        public void Touch() => writeLeft = WriteDelay;

        public void Tick(float dt)
        {
            foreach (var c in home.Residents.Concat(home.Box))
            {
                var r = Of(c);
                r.food = Mathf.Max(0f, r.food - 100f / FoodSeconds * dt);
                r.clean = Mathf.Max(0f, r.clean - 100f / CleanSeconds * dt);
                r.mood = Mathf.Max(0f, r.mood - 100f / MoodSeconds * dt);
            }
            if (writeLeft > 0f && (writeLeft -= Time.unscaledDeltaTime) <= 0f) Write();
        }

        public void Write()
        {
            writeLeft = -1f;
            var pages = new Pages { records = Everyone.Select(Of).ToList() };
            string draft = FilePath + ".tmp";
            File.WriteAllText(draft, JsonUtility.ToJson(pages));
            File.Delete(FilePath);
            File.Move(draft, FilePath);
        }
    }
}
