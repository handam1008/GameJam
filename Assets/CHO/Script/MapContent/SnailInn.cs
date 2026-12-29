using System.Linq;

namespace TinyWorld
{
    /// <summary>쉼터: 비바리움과 보관함의 달팽이를 모두 낫게 한다.</summary>
    public class SnailInn : TownPlace
    {
        protected virtual string Healed => "달팽이가 모두 나았습니다";

        protected override void Open()
        {
            var vivarium = Game.Vivarium;
            bool tired = vivarium.Residents.Concat(vivarium.Box).Any(c => c.Fainted || c.HpRatio < 1f) || Game.player.HpRatio < 1f;
            foreach (var c in vivarium.Residents.Concat(vivarium.Box)) c.HpRatio = 1f;
            if (Game.Ally != null) Game.Ally.ReadStats(vivarium);
            Game.player.HealFull();
            Sfx.Play(tired ? Sound.Birth : Sound.Click, 0.7f, 0f);
            if (tired) Fx.LevelUp(Game.player.transform.position, 1.6f);
            GameUI.Instance.Toast(tired ? Healed : "모두 건강합니다");
        }
    }
}
