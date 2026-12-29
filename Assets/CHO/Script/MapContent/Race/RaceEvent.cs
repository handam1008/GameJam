using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    public abstract class RaceEvent
    {
        public static readonly RaceEvent[] All =
        {
            new BoosterEvent(), new FrogEvent(), new NapEvent(), new SlipEvent(), new RainEvent(),
            new RollEvent(), new LettuceEvent(), new GustEvent(), new BirdEvent(), new WrongWayEvent(),
            new BoltEvent(), new MoleEvent(), new BubbleEvent(), new GiantEvent(), new SwapEvent(),
            new LoveEvent(), new DanceEvent(), new GhostEvent(), new SaltEvent(), new CannonEvent()
        };

        public abstract string Title { get; }
        public abstract IEnumerator Play(RaceStage stage);

        protected static T Any<T>(IList<T> list, int from = 0) => list[Random.Range(Mathf.Min(from, list.Count - 1), list.Count)];
    }
}
