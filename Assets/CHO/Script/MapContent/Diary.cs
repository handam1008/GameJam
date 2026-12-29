using System;
using UnityEngine;

namespace TinyWorld
{
    /// <summary>먼저 온 채집가의 일기장. 한 장마다 숨은 장소를 한 줄로 알려 주고 지도에 표시한다. 몇 장은 찢겨 나가 반도에 흩어져 있다.</summary>
    public class Diary : TownPlace
    {
        [Serializable]
        public class Sheet
        {
            [TextArea] public string words;
            [Tooltip("알려 주는 곳")] public Landmark place;
            [Tooltip("찢겨 나가서 주워야 읽을 수 있다")] public bool torn;
        }

        static Diary diary;

        public Sheet[] sheets = new Sheet[0];

        static string ReadKey(int i) => "일기 읽음 " + i;
        static string FoundKey(int i) => "일기 주움 " + i;

        void Awake() => diary = this;

        /// <summary>일기장에 나오는 곳이라 지도에 핀이 있어야 한다</summary>
        public static bool Mentions(Landmark place) => diary != null && Array.Exists(diary.sheets, s => s.place == place);

        /// <summary>일기를 읽어서 지도에 보이는 숨은 장소</summary>
        public static bool Tells(Landmark place)
        {
            if (diary == null || place == null) return false;
            int i = Array.FindIndex(diary.sheets, s => s.place == place);
            return i >= 0 && Game.Places[ReadKey(i)] > 0;
        }

        public static bool Found(int i) => Game.Places[FoundKey(i)] > 0;

        /// <summary>찢어진 장을 주워 그 자리에서 읽는다</summary>
        public static void PickUp(int i)
        {
            Game.Places[FoundKey(i)] = 1;
            if (diary == null) return;
            Mark(i);
            PlacePage.Open("찢어진 일기", () => $"\"{diary.sheets[i].words}\"\n지도에 표시해 두었어요.", PlacePage.Close("접어 넣기"));
        }

        static void Mark(int i)
        {
            if (Game.Places[ReadKey(i)] > 0) return;
            Game.Places[ReadKey(i)] = 1;
            Sfx.Play(Sound.Page, 0.8f, 0f);
        }

        protected override void Open() => Turn(0);

        void Turn(int i)
        {
            var sheet = sheets[i];
            bool gone = sheet.torn && !Found(i);
            if (!gone) Mark(i);
            string words = gone ? "여기는 찢겨 나갔어요. 이 반도 어딘가에 떨어져 있을 거예요." : $"\"{sheet.words}\"\n" + (sheet.place != null && sheet.place.Done ? "이미 다녀온 곳이에요." : "지도에 표시해 두었어요.");
            var next = new PlaceChoice { name = "다음 장", pick = () => Turn(i + 1), can = () => i + 1 < sheets.Length };
            var back = new PlaceChoice { name = "앞 장", pick = () => Turn(i - 1), can = () => i > 0 };
            PlacePage.Open($"{title}  {i + 1}/{sheets.Length}", () => words, next, back, PlacePage.Close("덮기"));
        }
    }
}
