using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>해류 정류장: 물살을 타고 정해진 곳으로 간다.</summary>
    public class CurrentStop : TownPlace
    {
        [Serializable]
        public class Goal
        {
            public string name, help;
            public Vector3 at;
            public float yaw;
        }

        [TextArea] public string words = "고리 안으로 들어가면 물살이 데려다줘요. 어디로 갈까요?";
        public Goal[] goals = new Goal[0];

        protected override void Open() => PlacePage.Open(title, () => words,
            goals.Select(g => new PlaceChoice { name = g.name, help = g.help, pick = () => { Game.ClosePage(); Game.StartCoroutine(Ride(g)); } }).ToArray());

        // 집 안에서 떠나면 방이 사라지므로 이동은 게임이 맡는다
        IEnumerator Ride(Goal goal)
        {
            Fx.Ring(Game.player.transform.position, Palette.Water, 3f, 0.7f);
            Sfx.Play(Sound.Water, 0.8f, 0f, 0.75f);
            yield return Game.TravelTo(goal.at, goal.yaw);
        }
    }
}
