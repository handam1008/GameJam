using System.Collections;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>뿌리 굴. 가까이 가면 찾은 굴이 되고, 찾은 굴끼리는 뿌리를 타고 오간다.</summary>
    public class RootCave : TownPlace
    {
        [Tooltip("찾은 뒤 고르는 줄에 뜨는 글")] public string help;
        [Tooltip("아직 못 찾았을 때 어디쯤인지 알려 주는 글")] public string hint;
        [Tooltip("다른 굴에서 왔을 때 나오는 자리")] public Transform exit;
        [Tooltip("못 찾은 동안 막고 있는 뿌리")] public GameObject shut;
        [Tooltip("찾으면 켜지는 빛")] public GameObject glow;
        public float findReach = 9f;

        string Key => "굴 " + title;
        bool Found => Game.Places[Key] > 0;
        static RootCave[] Caves => All.OfType<RootCave>().OrderBy(c => c.title).ToArray();

        void Awake() => Look();

        void Look()
        {
            shut.SetActive(!Found);
            glow.SetActive(Found);
        }

        void Update()
        {
            if (Found || !Game.CanControl || (Game.player.transform.position - point.position).sqrMagnitude > findReach * findReach) return;
            Game.Places[Key] = 1;
            Look();
            var caves = Caves;
            GameUI.Instance.Toast($"{title}을 찾았습니다 ({caves.Count(c => c.Found)}/{caves.Length}). 찾은 굴끼리 오갈 수 있습니다");
            Fx.Burst(glow.transform.position, Palette.Leaf, 24, 5f);
            Sfx.Play(Sound.Gate, 0.7f, 0f, 1.15f);
        }

        protected override void Open()
        {
            var others = Caves.Where(c => c != this).ToArray();
            string words = others.Any(c => c.Found) ? "뿌리가 땅속으로 이어져 있어요. 어느 굴로 갈까요?" : "뿌리가 땅속으로 이어져 있어요. 다른 굴을 찾으면 타고 갈 수 있어요.";
            PlacePage.Open(title, () => words, others.Select(c => new PlaceChoice
            {
                name = c.Found ? c.title : "아직 못 찾은 굴",
                help = c.Found ? c.help : c.hint,
                can = () => c.Found,
                pick = () => { Game.ClosePage(); StartCoroutine(Ride(c)); }
            }).ToArray());
        }

        IEnumerator Ride(RootCave goal)
        {
            Fx.Burst(Game.player.Center, Palette.Leaf, 20, 5f);
            Sfx.Play(Sound.Earth, 0.8f, 0f, 1.1f);
            yield return Game.TravelTo(goal.exit.position, goal.exit.eulerAngles.y);
            Fx.Ring(Game.player.transform.position, Palette.Leaf, 3f, 0.7f);
        }
    }
}
