using System.Collections.Generic;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 얼음 달팽이가 얼음 지역 밖을 지나간 자리에 남는 눈자국. 시간이 지나면 서서히 녹아 사라진다.
    public class SnowTrail
    {
        // 원래 게임의 속성 표에는 얼음 지역이 빠져 있어 지역 이름으로 가린다.
        const string IceRegion = "mount";
        const int Across = 7;
        const float Gap = 0.35f, Life = 16f, FadeFrom = 0.3f, Thick = 0.2f, Care = 70f, Redraw = 0.1f, Break = 3f;

        struct Print
        {
            public Vector3[] spots;
            public Vector3 side, up;
            public float born, seed;
            public bool first;
        }

        class Track
        {
            public readonly List<Print> prints = new List<Print>();
            public Vector3 last;
            public bool going;
        }

        static readonly RaycastHit[] hits = new RaycastHit[8];

        readonly GameManager game;
        readonly Material material;
        readonly Mesh mesh = new Mesh { name = "Snow Trail" };
        readonly Dictionary<Creature, Track> tracks = new Dictionary<Creature, Track>();
        readonly List<Creature> melted = new List<Creature>();
        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> faces = new List<int>();
        float redraw;

        public int Prints { get; private set; }

        public SnowTrail(GameManager game)
        {
            this.game = game;
            material = new Material(Resources.Load<Shader>("SnowTrail"));
            mesh.MarkDynamic();
        }

        public void Dispose()
        {
            Object.Destroy(mesh);
            Object.Destroy(material);
        }

        public void Late()
        {
            var here = game.player.transform.position;
            bool added = false;
            foreach (var body in Combatant.All)
                if (body is Creature c && c.Element == Element.Ice && !c.Covered && (c.transform.position - here).sqrMagnitude < Care * Care) added |= Step(c);

            if (tracks.Count == 0) return;
            if (added || (redraw -= Time.deltaTime) <= 0f)
            {
                redraw = Redraw;
                foreach (var pair in tracks)
                {
                    var prints = pair.Value.prints;
                    int old = 0;
                    while (old < prints.Count && Time.time - prints[old].born > Life) old++;
                    if (old > 0) prints.RemoveRange(0, old);
                    if (prints.Count == 0) melted.Add(pair.Key);
                }
                foreach (var c in melted) tracks.Remove(c);
                melted.Clear();
                Build();
            }
            if (Prints > 1) Graphics.RenderMesh(new RenderParams(material) { receiveShadows = true }, mesh, 0, Matrix4x4.identity);
        }

        bool Step(Creature c)
        {
            var at = c.transform.position;
            tracks.TryGetValue(c, out var track);
            if (WorldLayout.RegionAt(at.x, at.z).key == IceRegion || !Ground(at, out var spot, out var up))
            {
                if (track != null) track.going = false;
                return false;
            }
            if (track == null) tracks[c] = track = new Track { last = at };
            var moved = at - track.last;
            float distance = moved.magnitude;
            if (track.going && distance < Gap) return false;
            bool first = !track.going || distance > Break;
            track.last = at;
            track.going = true;
            if (first) moved = c.transform.forward;
            var side = Vector3.Cross(up, moved).normalized;
            float seed = Mathf.Repeat(at.x * 3.7f + at.z * 5.3f, 1f), width = c.Radius * (1.05f + seed * 0.25f);
            var spots = new Vector3[Across];
            for (int k = 0; k < Across; k++)
            {
                var p = spot + side * ((k * 2f / (Across - 1) - 1f) * width);
                spots[k] = Ground(p, out var floor, out _) ? floor : p;
            }
            track.prints.Add(new Print { spots = spots, side = side, up = up, born = Time.time, seed = seed, first = first });
            return true;
        }

        /// 발밑의 땅. 물 위나 용암 위, 공중에는 눈이 남지 않는다.
        static bool Ground(Vector3 at, out Vector3 spot, out Vector3 up)
        {
            spot = at;
            up = Vector3.up;
            if (WorldLayout.SurfaceAt(at.x, at.z) == Surface.Lava) return false;
            int count = Physics.RaycastNonAlloc(at + Vector3.up, Vector3.down, hits, 1.7f, WorldLayout.Solid, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance >= best || hits[i].collider.GetComponentInParent<Combatant>() != null) continue;
                (best, spot, up) = (hits[i].distance, hits[i].point, hits[i].normal);
            }
            return best < float.MaxValue && spot.y > WorldLayout.WaterLevel;
        }

        void Build()
        {
            points.Clear();
            normals.Clear();
            colors.Clear();
            faces.Clear();
            Prints = 0;
            foreach (var track in tracks.Values)
                for (int i = 0; i < track.prints.Count; i++)
                {
                    var print = track.prints[i];
                    bool start = i == 0 || print.first, end = start || i == track.prints.Count - 1 || track.prints[i + 1].first;
                    float melt = Mathf.InverseLerp(Life * FadeFrom, Life, Time.time - print.born);
                    float fade = 1f - melt * melt * (3f - 2f * melt);
                    for (int k = 0; k < Across; k++)
                    {
                        // 가운데는 몸에 눌려 낮고 양옆으로 눈이 밀려 올라간다.
                        float across = k * 2f / (Across - 1) - 1f, bank = Mathf.Abs(across);
                        float rise = k == 0 || k == Across - 1 ? 0f : (0.35f + bank * 0.9f + print.seed * 0.3f) * Thick * fade;
                        points.Add(print.spots[k] + print.up * (0.06f + rise));
                        normals.Add((print.up - print.side * (across * 0.55f)).normalized);
                        colors.Add(new Color(bank, print.seed, 1f, end || k == 0 || k == Across - 1 ? 0f : fade));
                        if (start || k == 0) continue;
                        int now = points.Count - 1, before = now - Across;
                        faces.Add(before - 1); faces.Add(now - 1); faces.Add(now);
                        faces.Add(before - 1); faces.Add(now); faces.Add(before);
                    }
                    Prints++;
                }
            mesh.Clear();
            mesh.indexFormat = points.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(faces, 0);
        }
    }
}
