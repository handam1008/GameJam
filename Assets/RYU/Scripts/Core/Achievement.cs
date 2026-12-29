using System;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    public enum Tier { Easy, Normal, Hard }

    public class Achievement
    {
        public readonly string id, title, help;
        public readonly Tier tier;
        public readonly int goal;
        readonly Func<GameManager, int> progress;

        public Achievement(Tier tier, string id, string title, string help, int goal, Func<GameManager, int> progress)
        {
            this.tier = tier;
            this.id = id;
            this.title = title;
            this.help = help;
            this.goal = goal;
            this.progress = progress;
        }

        public Texture Picture => Resources.Load<Texture>("Achievements/" + id);

        public Texture PictureIn(GameManager game)
        {
            var stars = game.Achievements.Stars(this);
            if (stars == null || stars.Count < goal) return Picture;
            return Portraits.Group(stars.Select(game.database.SpeciesNamed).Where(s => s != null).Select(s => s.model).ToArray());
        }

        public int Progress(GameManager game) => Math.Min(goal, progress(game));
    }
}
