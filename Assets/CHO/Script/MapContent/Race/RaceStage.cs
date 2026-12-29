using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    public class RaceStage : MonoBehaviour
    {
        const float LastEvent = 0.88f, NearLane = 0.8f, FarLane = 1.2f;

        public RaceTrack track;
        public RaceCamera lens;

        [Header("이벤트에 나오는 것")]
        public GameObject frog;
        public GameObject tongue;
        public GameObject bird;
        public GameObject lettuce;
        public GameObject bolt;
        public GameObject mole;
        public GameObject bubble;
        public GameObject mushroom;
        public GameObject ghost;
        public GameObject cannon;
        public ParticleSystem rain;

        Transform props;

        public bool Quiet { get; set; }
        public List<Racer> Racers { get; } = new List<Racer>();
        public IEnumerable<Racer> Order => Racers.OrderBy(r => r.Finished ? r.Place : r.Out ? int.MaxValue : Racers.Count + 1).ThenByDescending(r => r.Progress);
        public List<Racer> Free => Order.Where(r => !r.Finished && !r.Out && r.Progress < track.Length * LastEvent).ToList();
        public float Front => Racers.Where(r => !r.Out).Max(r => r.Progress);

        public void Gather(IList<SpeciesData> kinds, CreatureInstance mine)
        {
            Quiet = false;
            props = new GameObject("Racing").transform;
            props.SetParent(transform, false);
            Racers.Add(Racer.Create(track, props, mine.species, mine, NearLane));
            for (int i = 0; i < kinds.Count; i++)
                Racers.Add(Racer.Create(track, props, kinds[i], null, Mathf.Lerp(NearLane, FarLane, (i + 1f) / kinds.Count)));
        }

        public void Clear()
        {
            Racers.Clear();
            Destroy(props.gameObject);
            rain.Stop();
        }

        public Transform Bring(GameObject prefab, Vector3 at) => Instantiate(prefab, at, Quaternion.identity, props).transform;

        public float Within(float progress) => Mathf.Clamp(progress, 1f, track.Length - 8f);

        public void Announce(string title, string text, Racer star)
        {
            if (Quiet) return;
            GameUI.Instance.Banner(title, text);
            if (star != null) lens.Look(star);
        }
    }
}
