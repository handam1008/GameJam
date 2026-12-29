using UnityEngine;

namespace TinyWorld
{
    public class Racer : MonoBehaviour
    {
        const float Speed = 4.6f, CheerSeconds = 2.5f, CheerBoost = 1.15f, RivalEdge = 1.06f;
        const float Size = 1.15f, CoastRoom = 11f;

        RaceTrack track;
        Transform body;
        float middle, mood, cheerLeft, landing;

        public string Name { get; private set; }
        public Element Element { get; private set; }
        public bool Mine { get; private set; }
        public float Lane { get; private set; }
        public float Progress { get; set; }
        public float Boost { get; set; } = 1f;
        public float Turn { get; set; }
        public float Roll { get; set; }
        public float Flat { get; set; } = 1f;
        public float Lift { get; set; }
        public float Scale { get; set; } = 1f;
        public Vector3? Held { get; set; }
        public int Place { get; private set; }
        public bool Finished => Place > 0;
        public bool Out { get; private set; }
        public float Height => middle * 2f;
        public bool Cheering => cheerLeft > 0f;
        public Vector3 Center => body.position;
        public Vector3 Top => transform.position + Vector3.up * (Height * Scale + 0.5f);

        public static Racer Create(RaceTrack track, Transform parent, SpeciesData species, CreatureInstance mine, float lane)
        {
            var racer = new GameObject(species.name).AddComponent<Racer>();
            racer.transform.SetParent(parent, false);
            racer.track = track;
            racer.Name = species.displayName;
            racer.Element = species.element;
            racer.Mine = mine != null;
            racer.Lane = lane;
            racer.mood = Random.value * 100f;
            racer.middle = species.height * Size * 0.5f;
            racer.body = new GameObject("Body").transform;
            racer.body.SetParent(racer.transform, false);
            var model = MeshMerge.Copy(species.model, racer.body).transform;
            model.localScale = Vector3.one * Size;
            model.localPosition = Vector3.down * racer.middle;
            Tint.Apply(model, mine);
            racer.Progress = -2f;
            racer.Pose();
            return racer;
        }

        public void Cheer()
        {
            cheerLeft = CheerSeconds;
            Fx.Burst(Top, Palette.Gold, 16, 4f);
            Fx.WorldText(Top, "힘내!", Palette.Gold, 0.14f);
        }

        public void Finish(int place)
        {
            Place = place;
            Boost = Flat = Scale = 1f;
            Turn = Roll = Lift = 0f;
            Held = null;
        }

        public void Retire()
        {
            Out = true;
            gameObject.SetActive(false);
        }

        public void Drop(float from) => landing = from;

        public void Run(float behind)
        {
            cheerLeft -= Time.deltaTime;
            float form = 0.82f + 0.36f * Mathf.PerlinNoise(mood, Time.time * 0.35f) + Mathf.Clamp(behind * 0.008f, 0f, 0.14f);
            float pace = Speed * form * Boost * (Cheering ? CheerBoost : 1f) * (Mine ? 1f : RivalEdge);
            if (Finished) pace = Progress < track.Length + CoastRoom - Place * 1.6f ? 2.5f : 0f;
            Progress += pace * Time.deltaTime;
            landing = Mathf.MoveTowards(landing, 0f, 9f * Time.deltaTime);
            Pose(pace);
        }

        void Pose(float pace = 0f)
        {
            transform.SetPositionAndRotation(Held ?? track.At(Progress, Lane) + Vector3.up * (Lift + landing), track.Facing(Progress, Lane));
            transform.localScale = Vector3.one * Scale;
            float stretch = Mathf.Sin(Time.time * 12f + mood) * Mathf.Clamp01(Mathf.Abs(pace) / Speed) * 0.12f;
            body.localPosition = Vector3.up * (middle * Flat);
            body.localRotation = Quaternion.Euler(Roll, Turn, 0f);
            body.localScale = new Vector3(1f - stretch * 0.4f, Flat * (1f - stretch * 0.4f), 1f + stretch);
        }
    }
}
