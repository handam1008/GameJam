using UnityEngine;

namespace TinyWorld
{
    public enum JobKind { Bring, Cabbage, Catch, Hatch }

    /// <summary>골드를 받는 부탁 하나. 재료나 양배추를 가져다주거나, 달팽이를 잡거나, 알을 깨운다.</summary>
    public class Job
    {
        public JobKind kind;
        public Mat mat;
        public int count, gold;
        /// <summary>골드와 함께 받는 것</summary>
        public Craft? gift;
        public int gifts;
        public string ask = "", thanks = "";

        static GameManager Game => GameManager.Instance;

        /// <summary>잡은 수와 태어난 수는 부탁을 받은 때부터 센다</summary>
        public int Now => kind == JobKind.Catch ? Game.CreaturesCaught : kind == JobKind.Hatch ? Game.Births : 0;

        public int Have(int from) => kind == JobKind.Bring ? Game.Vivarium.Whole(mat) : kind == JobKind.Cabbage ? Cabbages.Count : Now - from;
        public bool Ready(int from) => Have(from) >= count;

        public string Goal => kind == JobKind.Bring ? $"{Materials.Name(mat)} {count}개 가져오기" : kind == JobKind.Cabbage ? $"양배추 {count}개 가져오기"
            : kind == JobKind.Catch ? $"달팽이 {count}마리 잡기" : $"비바리움에서 알 {count}개 깨우기";

        public string Pay => $"{gold}골드" + (gift is Craft craft ? $", {Workshop.Recipes[(int)craft].name} {gifts}개" : "");

        /// <summary>"3/8   120골드"</summary>
        public string Line(int from) => $"{Mathf.Min(count, Mathf.Max(0, Have(from)))}/{count}   {Pay}";

        /// <summary>가져온 것을 내고 값을 받는다</summary>
        public void Finish()
        {
            if (kind == JobKind.Bring) Game.Vivarium.Give(mat, -count);
            if (kind == JobKind.Cabbage) Cabbages.Count -= count;
            if (gift is Craft craft) Game.Workshop.Give(craft, gifts);
            Game.Gold += gold;
            Sfx.Play(Sound.Fanfare, 0.7f, 0f);
            Fx.Confetti(Game.player.Center, 24);
            GameUI.Instance.Toast($"{Pay} 받았습니다");
        }
    }
}
