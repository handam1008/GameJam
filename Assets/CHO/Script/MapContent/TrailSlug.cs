using System.Collections.Generic;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>플레이어가 지나간 자리를 그대로 따라오는 민달팽이. 따라잡으면 덤비고, 물을 건너면 자국을 놓친다.</summary>
    public class TrailSlug : MonoBehaviour
    {
        enum Mode { Sleep, Follow, Lost, Fight }

        const float Notice = 9f, Catch = 2.6f, Far = 70f, Step = 1.2f, Speed = 6f, HomeSpeed = 3f, LostSeconds = 3f, AwaySeconds = 90f;

        public SpeciesData species;
        public int level = 56;
        public Transform model;
        [Tooltip("쫓기는 동안 자국이 빛난다")] public ParticleSystem prints;

        readonly List<Vector3> trail = new List<Vector3>();
        Mode mode;
        Vector3 home, last;
        Creature live;
        bool cut;
        float wait;

        static GameManager Game => GameManager.Instance;

        void Start() => home = transform.position;

        void Update()
        {
            var at = Game.player.transform.position;
            if (mode == Mode.Fight) { Rest(); return; }
            if (!Game.CanControl || HouseDoor.Inside != null) { if (mode == Mode.Follow) Lose(false); return; }

            if (mode == Mode.Sleep)
            {
                Creep(home, HomeSpeed);
                if (Time.time < wait || InWater(at) || (at - transform.position).sqrMagnitude > Notice * Notice) return;
                mode = Mode.Follow;
                cut = false;
                trail.Clear();
                Mark(at);
                Sfx.Play(Sound.Warning, 0.4f, 0f, 1.4f);
                GameUI.Instance.Toast("민달팽이가 자국을 쫓아옵니다. 물을 건너면 놓칩니다");
            }
            else if (mode == Mode.Follow) Follow(at);
            else
            {
                // 자국을 놓치면 두리번거리다가 집으로 돌아간다
                transform.Rotate(0f, Mathf.Sin(Time.time * 3f) * 90f * Time.deltaTime, 0f);
                if (Time.time < wait) return;
                mode = Mode.Sleep;
                wait = Time.time + 6f;
            }
            float breath = Mathf.Sin(Time.time * (mode == Mode.Follow ? 9f : 2.4f)) * 0.05f;
            model.localScale = new Vector3(1f - breath * 0.5f, 1f - breath, 1f + breath);
        }

        void Follow(Vector3 at)
        {
            if (InWater(at)) cut = true;
            else if (!cut && (at - last).sqrMagnitude > Step * Step) Mark(at);

            float away = Vector3.Distance(at, transform.position);
            if (away < Catch && !cut) { Attack(); return; }
            if (away > Far) { Lose(false); return; }
            if (trail.Count == 0) { if (cut) Lose(true); return; }
            if (Creep(trail[0], Speed)) trail.RemoveAt(0);
        }

        void Mark(Vector3 at)
        {
            last = at;
            trail.Add(at);
            prints.Emit(new ParticleSystem.EmitParams { position = at + Vector3.up * 0.08f }, 1);
        }

        /// <summary>한 점으로 기어간다. 다 왔으면 true</summary>
        bool Creep(Vector3 to, float speed)
        {
            Vector3 way = to - transform.position, flat = new Vector3(way.x, 0f, way.z);
            if (flat.sqrMagnitude < 0.04f) return true;
            transform.position = Vector3.MoveTowards(transform.position, to, speed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 8f * Time.deltaTime);
            return false;
        }

        static bool InWater(Vector3 at) => Game.player.Swimming || WorldLayout.SurfaceAt(at.x, at.z) == Surface.Water && at.y < WorldLayout.Height(at.x, at.z) + 0.6f;

        void Lose(bool byWater)
        {
            mode = Mode.Lost;
            wait = Time.time + LostSeconds;
            trail.Clear();
            if (!byWater) return;
            Fx.WorldText(transform.position + Vector3.up * 2f, "?", Palette.Cream, 1.4f);
            GameUI.Instance.Toast("민달팽이가 자국을 놓쳤습니다");
        }

        void Attack()
        {
            mode = Mode.Fight;
            trail.Clear();
            model.gameObject.SetActive(false);
            Fx.Burst(transform.position + Vector3.up * 0.6f, Palette.Cream, 16, 4f);
            wait = float.PositiveInfinity;
            live = Creature.SpawnWild(species, level, Rank.Normal, species.displayName, transform.position, captured =>
            {
                Game.player.ForgetTarget(live);
                live = null;
                wait = Time.time + AwaySeconds;
            });
        }

        // 싸우던 민달팽이가 사라지면 한참 뒤에 집에서 다시 나온다. 멀리 두고 가면 치운다
        void Rest()
        {
            if (live != null)
            {
                if ((Game.player.transform.position - live.transform.position).sqrMagnitude < Far * Far) return;
                Game.player.ForgetTarget(live);
                live.Release();
                live = null;
                wait = Time.time;
            }
            if (Time.time < wait) return;
            transform.position = home;
            model.gameObject.SetActive(true);
            mode = Mode.Sleep;
            wait = 0f;
        }
    }
}
