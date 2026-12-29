using System.Collections.Generic;
using System.Linq;

namespace TinyWorld
{
    public class Dex
    {
        readonly HashSet<SpeciesData> seen = new HashSet<SpeciesData>();
        readonly Dictionary<SpeciesData, int> owned = new Dictionary<SpeciesData, int>();
        readonly Dictionary<SpeciesData, int> best = new Dictionary<SpeciesData, int>();

        public int Found => owned.Count;
        public IEnumerable<SpeciesData> InOrder => owned.Keys;
        public bool Seen(SpeciesData species) => seen.Contains(species);
        public int Owned(SpeciesData species) => owned.TryGetValue(species, out int n) ? n : 0;
        public int BestLevel(SpeciesData species) => best.TryGetValue(species, out int n) ? n : 0;

        public void See(SpeciesData species) => seen.Add(species);

        public void Save(SaveData data) =>
            data.dex = seen.Select(s => new SaveData.DexRecord { species = s.name, owned = Owned(s), best = BestLevel(s) }).ToArray();

        public void Load(SaveData data, GameDatabase database)
        {
            foreach (var record in data.dex)
            {
                var species = database.SpeciesNamed(record.species);
                if (species == null) continue;
                See(species);
                if (record.owned == 0) continue;
                owned[species] = record.owned;
                best[species] = record.best;
            }
        }

        public bool Own(CreatureInstance creature)
        {
            See(creature.species);
            owned[creature.species] = Owned(creature.species) + 1;
            Raise(creature);
            return Owned(creature.species) == 1;
        }

        public void Raise(CreatureInstance creature)
        {
            if (creature.Level > BestLevel(creature.species)) best[creature.species] = creature.Level;
        }
    }
}
