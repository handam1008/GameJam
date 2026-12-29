using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>색이 돌아온 땅의 큰 꽃. 보관함의 달팽이를 놓아주면 그 자리에 살면서 둘레의 색을 돌려준다.</summary>
    public class ColorFlower : TownPlace
    {
        const int PerPage = 4;

        [Serializable]
        public class Gift
        {
            [Tooltip("이만큼 놓아주면")] public int count;
            public Cost[] gifts;
        }

        public Gift[] gifts = new Gift[0];
        [Tooltip("모두 돌아왔을 때 알에서 나올 달팽이")] public SpeciesData egg;
        [Tooltip("놓아준 달팽이가 사는 곳")] public FreedSnails home;

        static int Freed => Game.Places[PaleLand.Key];
        static List<CreatureInstance> Box => Game.Vivarium.Box;

        protected override void Open() => Choose(0);

        void Choose(int from)
        {
            if (Freed >= PaleLand.Whole)
            {
                PlacePage.Open(title, () => "반도에 색이 모두 돌아왔어요. 놓아준 달팽이들이 여기서 잘 지내고 있어요.", PlacePage.Close("닫기"));
                return;
            }
            var list = Box.OrderBy(c => c.Level).ToArray();
            if (list.Length == 0)
            {
                PlacePage.Open(title, () => "이 땅은 달팽이가 떠나면서 색을 잃었어요.\n보관함에 달팽이를 넣어 오면 여기에 놓아줄 수 있어요.", PlacePage.Close("알겠어요"));
                return;
            }
            var rows = list.Skip(from).Take(PerPage).Select(c => new PlaceChoice
            {
                name = c.Label, help = "이 달팽이를 놓아줘요", model = c.species.model, pick = () => Confirm(c, from)
            }).ToList();
            if (list.Length > PerPage) rows.Add(new PlaceChoice { name = "다른 달팽이 보기", pick = () => Choose(from + PerPage < list.Length ? from + PerPage : 0) });
            PlacePage.Open(title, () => $"달팽이를 놓아주면 이 땅에 색이 돌아와요. ({Freed}/{PaleLand.Whole})\n보관함의 달팽이 가운데 누구를 놓아줄까요?", rows.ToArray());
        }

        void Confirm(CreatureInstance snail, int from) =>
            PlacePage.Open(title, () => $"{snail.Label}, 정말 놓아줄까요?\n놓아주면 다시 데려올 수 없어요. 대신 이 땅에서 계속 살아요.",
                new PlaceChoice { name = "놓아줄게요", pick = () => Free(snail) },
                new PlaceChoice { name = "아직 안 놓아줄래요", pick = () => Choose(from) });

        void Free(CreatureInstance snail)
        {
            if (!Box.Remove(snail)) return;
            Game.ClosePage();
            PaleLand.Grow();
            home.Add(snail.species, Freed - 1);
            Sfx.Play(Sound.Birth, 0.9f, 0f);
            Feel.Kick(6f);
            string words = $"안녕, {snail.species.displayName}! 땅에 색이 번집니다 ({Freed}/{PaleLand.Whole})";
            var gift = Array.Find(gifts, g => g.count == Freed);
            if (gift != null)
            {
                foreach (var c in gift.gifts) Game.Vivarium.Give(c.mat, c.count);
                words += "\n" + string.Join(", ", gift.gifts.Select(c => $"{Materials.Name(c.mat)} {c.count}개")) + "를 얻었습니다";
            }
            if (Freed == PaleLand.Whole)
            {
                var child = new CreatureInstance { species = egg, potential = 1.5f, traits = Trait.Shiny | Trait.Hardy };
                bool room = Game.Vivarium.AddEgg(child);
                if (!room) Game.Vivarium.Add(child);
                words = "반도에 색이 모두 돌아왔습니다! " + (room ? "꽃 속에서 알 하나를 찾아 비바리움에 넣었습니다" : $"새 친구가 따라옵니다: {egg.displayName}");
                Fx.Confetti(Game.player.Center, 60);
                Sfx.Play(Sound.Fanfare, 0.9f, 0f);
            }
            GameUI.Instance.Toast(words);
        }
    }
}
