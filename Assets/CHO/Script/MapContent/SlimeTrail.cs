using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SlimeTrail : MonoBehaviour
    {
        const int Across = 7;
        const float Spacing = 0.25f, Life = 7f, Thickness = 0.07f;

        struct Smear
        {
            public Vector3 at, side, normal;
            public Vector3[] spots;
            public float born;
            public bool first;
        }

        public ParticleSystem drips;

        readonly List<Smear> smears = new List<Smear>();
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> faces = new List<int>();
        Mesh mesh;
        bool climbing;
        float squelch;

        void Awake()
        {
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            mesh = new Mesh();
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void OnDestroy() => Destroy(mesh);

        void LateUpdate()
        {
            var player = GameManager.Instance.player;
            bool stuck = player.Climbing && player.Mount != null;
            if (stuck) Smudge(player);
            climbing = stuck;
            if (smears.Count == 0) return;
            smears.RemoveAll(s => Time.time - s.born > Life);
            Draw();
        }

        void Smudge(PlayerController player)
        {
            var body = player.transform;
            if (climbing && smears.Count > 0 && Vector3.Distance(body.position, smears[smears.Count - 1].at) < Spacing) return;
            if (!climbing) Splat(body);
            float width = player.Mount.Radius * Random.Range(0.85f, 1.05f);
            smears.Add(new Smear { at = body.position, side = body.right, normal = body.up, spots = Spread(body, width), born = Time.time, first = !climbing || smears.Count == 0 });
            drips.Emit(new ParticleSystem.EmitParams { position = body.position + body.up * 0.15f + body.right * Random.Range(-width, width), velocity = body.up * Random.Range(0.2f, 0.9f), startSize = Random.Range(0.06f, 0.16f) }, 1);
            if (Time.time < squelch) return;
            squelch = Time.time + 0.45f;
            Sfx.Play(Sound.Water, 0.14f, 0.2f);
        }

        static Vector3[] Spread(Transform body, float width)
        {
            var spots = new Vector3[Across];
            for (int k = 0; k < Across; k++)
            {
                spots[k] = body.position + body.right * ((k * 2f / (Across - 1) - 1f) * width);
                if (Physics.Raycast(spots[k] + body.up * 0.8f, -body.up, out var hit, 1.6f, WorldLayout.Solid, QueryTriggerInteraction.Ignore) && hit.collider.GetComponent<Combatant>() == null)
                    spots[k] = hit.point;
            }
            return spots;
        }

        void Splat(Transform body)
        {
            for (int i = 0; i < 14; i++)
            {
                var way = Quaternion.AngleAxis(Random.value * 360f, body.up) * body.right;
                drips.Emit(new ParticleSystem.EmitParams { position = body.position + way * 0.4f, velocity = way * Random.Range(1f, 2.6f) + body.up * Random.Range(0.6f, 1.8f), startSize = Random.Range(0.08f, 0.2f) }, 1);
            }
            Sfx.Play(Sound.Water, 0.4f);
            squelch = Time.time + 0.45f;
        }

        void Draw()
        {
            points.Clear();
            normals.Clear();
            colors.Clear();
            faces.Clear();
            for (int i = 0; i < smears.Count; i++)
            {
                var smear = smears[i];
                bool end = i == 0 || smear.first || i == smears.Count - 1 || smears[i + 1].first;
                float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Life * 0.4f, Life, Time.time - smear.born));
                for (int k = 0; k < Across; k++)
                {
                    float across = k * 2f / (Across - 1) - 1f, bulge = 1f - across * across;
                    points.Add(smear.spots[k] + smear.normal * (0.04f + bulge * Thickness));
                    normals.Add((smear.normal + smear.side * (across * 0.9f)).normalized);
                    colors.Add(new Color(1f, 1f, 1f, end || k == 0 || k == Across - 1 ? 0f : fade));
                    if (i == 0 || smear.first || k == 0) continue;
                    int here = points.Count - 1, back = here - Across;
                    faces.Add(back - 1); faces.Add(here - 1); faces.Add(here);
                    faces.Add(back - 1); faces.Add(here); faces.Add(back);
                }
            }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(faces, 0);
        }
    }
}
