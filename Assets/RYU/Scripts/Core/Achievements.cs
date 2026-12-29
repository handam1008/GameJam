using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    public static class Feats
    {
        public const string Summon = "summon", Ride = "ride", RideMeters = "ridemeters", Vivarium = "vivarium", Decor = "decor", Region = "region", Climb = "climb",
            House = "house", Talk = "talk", Race = "race", RaceWin = "racewin", RaceBetWin = "racebetwin", Dew = "dew", Berry = "berry", Dive = "dive",
            Surf = "surf", Lava = "lava", Glide = "glide", Alpha = "alpha", Boss = "boss";
    }

    public class Achievements
    {
        [Serializable]
        class Record
        {
            public string[] earned = new string[0];
            public NoteRecord[] feats;
            public string[] caught = new string[0], found = new string[0];
        }

        const float CheckSeconds = 0.5f, GlideSeconds = 3f, HeldBreath = 0.5f, LongestStep = 30f;
        const int FirstCaught = 5, FirstFound = 3;
        static readonly List<Achievement> Nothing = new List<Achievement>();

        readonly HashSet<string> earned = new HashSet<string>();
        readonly Notes feats = new Notes();
        readonly List<string> caught = new List<string>(), found = new List<string>();
        float sinceCheck, airTime;
        Vector3? rodeFrom;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "achievements.json");

        public bool Earned(Achievement achievement) => earned.Contains(achievement.id);
        public int Count(string feat) => feats.Has(feat) ? Mathf.FloorToInt(feats.Read(feat)) : 0;

        public void Add(string feat, float amount = 1f) => feats.Write(feat, (feats.Has(feat) ? feats.Read(feat) : 0f) + amount);

        public List<string> Stars(Achievement achievement) => achievement.id == "catch5" ? caught : achievement.id == "dex3" ? found : null;

        public void Catch(SpeciesData species)
        {
            if (caught.Count < FirstCaught) caught.Add(species.name);
        }

        public void Restore(GameManager game)
        {
            if (caught.Count > 0) return;
            foreach (var creature in game.Vivarium.Residents.Concat(game.Vivarium.Box).Where(c => c.generation == 0).Take(game.CreaturesCaught)) Catch(creature.species);
        }

        void Find(Dex dex)
        {
            if (found.Count >= FirstFound) return;
            foreach (var species in dex.InOrder)
                if (found.Count < FirstFound && !found.Contains(species.name)) found.Add(species.name);
        }

        public void Visit(string feat, string place)
        {
            string key = $"{feat}.{place}";
            if (feats.Has(key)) return;
            Add(key);
            Add(feat);
        }

        void Once(string feat, bool happened)
        {
            if (happened && !feats.Has(feat)) Add(feat);
        }

        public void Load()
        {
            if (File.Exists(FilePath)) FromJson(File.ReadAllText(FilePath));
        }

        public void Write()
        {
            string draft = FilePath + ".tmp";
            File.WriteAllText(draft, ToJson());
            File.Delete(FilePath);
            File.Move(draft, FilePath);
        }

        public string ToJson() => JsonUtility.ToJson(new Record { earned = earned.ToArray(), feats = feats.Save(), caught = caught.ToArray(), found = found.ToArray() });

        public void FromJson(string json)
        {
            var record = JsonUtility.FromJson<Record>(json);
            earned.UnionWith(record.earned);
            feats.Load(record.feats);
            caught.AddRange(record.caught);
            found.AddRange(record.found);
        }

        public List<Achievement> Tick(GameManager game, float deltaTime)
        {
            sinceCheck += deltaTime;
            if (sinceCheck < CheckSeconds) return Nothing;
            Watch(game, sinceCheck);
            sinceCheck = 0f;
            var fresh = Collect(game);
            if (fresh.Count > 0) Write();
            return fresh;
        }

        public List<Achievement> Collect(GameManager game)
        {
            Find(game.Dex);
            var fresh = AchievementList.All.Where(a => !Earned(a) && a.Progress(game) >= a.goal).ToList();
            earned.UnionWith(fresh.Select(a => a.id));
            return fresh;
        }

        void Watch(GameManager game, float seconds)
        {
            Once(Feats.Vivarium, game.VivariumOpen);
            Once(Feats.Talk, game.Page == Page.Talk);
            Once(Feats.Summon, game.Ally != null);
            if (HouseDoor.Inside != null) Visit(Feats.House, HouseDoor.Inside.title);
            if (!game.CanControl)
            {
                rodeFrom = null;
                airTime = 0f;
                return;
            }

            var player = game.player;
            var at = player.transform.position;
            Visit(Feats.Region, WorldLayout.RegionAt(at.x, at.z).key);
            Once(Feats.Climb, player.Climbing);
            Once(Feats.Dive, game.Hazards.Air <= HeldBreath);
            WatchRide(player, at, seconds);
        }

        void WatchRide(PlayerController player, Vector3 at, float seconds)
        {
            var mount = player.Mount;
            if (mount == null)
            {
                rodeFrom = null;
                airTime = 0f;
                return;
            }
            Once(Feats.Ride, true);
            Once(Feats.Surf, player.Surfing && player.Swimming);
            Once(Feats.Lava, mount.Species.lavaproof && player.Grounded && WorldLayout.SurfaceAt(at.x, at.z) == Surface.Lava);
            airTime = mount.Element == Element.Wind && !player.Grounded && !player.Swimming && !player.Climbing ? airTime + seconds : 0f;
            Once(Feats.Glide, airTime >= GlideSeconds);

            float step = rodeFrom == null ? 0f : Vector3.Distance(at, rodeFrom.Value);
            if (step < LongestStep) Add(Feats.RideMeters, step);
            rodeFrom = at;
        }
    }
}
