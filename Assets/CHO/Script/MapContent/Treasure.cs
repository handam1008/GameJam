using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>한 번만 여는 보물상자. 무엇이 들었는지 상자마다 정한다.</summary>
    public class Treasure : Landmark
    {
        [Tooltip("저장할 이름")] public string key;
        public TownPlace.Cost[] gifts = new TownPlace.Cost[0];
        public int strongNets;
        [Tooltip("비우면 상자 열기로 뜬다")] public string words;

        public override string Prompt => string.IsNullOrEmpty(words) ? base.Prompt : words;

        static GameManager Game => GameManager.Instance;

        void Awake()
        {
            if (Game.Places[key] > 0) Restore();
        }

        public override bool Use()
        {
            Game.Places[key] = 1;
            foreach (var gift in gifts) Game.Vivarium.Give(gift.mat, gift.count);
            if (strongNets > 0) Game.Workshop.Give(Craft.StrongNet, strongNets);
            string found = string.Join(", ", gifts.Select(g => $"{Materials.Name(g.mat)} {g.count}개"));
            GameUI.Instance.Toast(found + (strongNets > 0 ? $", 튼튼한 그물 {strongNets}개" : "") + "를 얻었습니다");
            Finish();
            Sfx.Play(Sound.Birth, 0.8f, 0f);
            return true;
        }
    }
}
