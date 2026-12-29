using System.Collections.Generic;
using System.Linq;
using SnailPlus;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 왕관을 쓴 수호신은 잡은 뒤에도 들판, 비바리움, 책상, 초상화에서 왕관을 쓰고 있다.
    public class Crowns
    {
        const int NotKing = 1, King = 2;
        /// 야생 수호신을 잡으면 늘 이 잠재력으로 시작한다. (Creature.Caught)
        const float CaughtGuardian = 1.4f;
        const string Name = "KeptCrown";

        static readonly Dictionary<GameObject, GameObject> crowned = new Dictionary<GameObject, GameObject>();

        readonly Host host;

        GameManager Game => host.Game;
        static GameObject Prefab => GameManager.Instance.database.crown;

        public Crowns(Host host) => this.host = host;

        /// 잠재력은 돌보면서 오르므로 처음 볼 때 한 번만 판단해 기록에 남긴다.
        public static bool Wears(CreatureInstance c)
        {
            var note = Plus.Book.Of(c);
            if (note.crown == 0)
            {
                note.crown = c.generation == 0 && c.potential == CaughtGuardian ? King : NotKing;
                Plus.Book.Touch();
            }
            return note.crown == King;
        }

        public static void PutOn(Transform model, CreatureInstance c)
        {
            if (!Wears(c) || model.Find(Name) != null) return;
            var holder = new GameObject(Name).transform;
            holder.SetParent(model, false);
            holder.localPosition = Vector3.up * c.species.height;
            MeshMerge.Copy(Prefab, holder);
        }

        public static Texture Portrait(CreatureInstance c)
        {
            var model = c.species.model;
            if (!Wears(c)) return Portraits.Of(model);
            if (!crowned.TryGetValue(model, out var dressed) || dressed == null)
            {
                dressed = crowned[model] = Object.Instantiate(model);
                dressed.name = model.name + " Crown";
                Object.Instantiate(Prefab, dressed.transform).transform.localPosition = Vector3.up * c.species.height;
            }
            dressed.SetActive(true); // 켜져 있어야 사진에 찍힌다.
            var texture = Portraits.Of(dressed);
            dressed.SetActive(false);
            return texture;
        }

        public void Late()
        {
            var home = Game.Vivarium;
            foreach (var c in home.Residents.Concat(home.Box))
            {
                if (!Wears(c)) continue;
                var view = Game.tank.ViewOf(c);
                if (view != null) PutOn(view.GetChild(0), c);
            }

            var ally = Game.Ally;
            // 타고 있을 때는 왕관 자리에 사람이 앉는다.
            if (ally != null && ally.Instance != null && Wears(ally.Instance)) ally.transform.Find(Prefab.name).gameObject.SetActive(!ally.Ridden);

            var ui = host.Ui;
            if (Game.ShowHud)
                for (int i = 0; i < ui.slots.Length; i++)
                    if (home.Slots[i] != null) ui.slots[i].portrait.texture = Portrait(home.Slots[i]);
            if (Game.VivariumOpen)
            {
                for (int i = 0; i < ui.vivarium.residents.Length; i++)
                    if (home.Slots[i] != null) ui.vivarium.residents[i].portrait.texture = Portrait(home.Slots[i]);
                if (ui.vivarium.box.activeSelf)
                    foreach (var cell in ui.vivarium.boxGrid.GetComponentsInChildren<DragCell>())
                        if (cell.creature != null) cell.GetComponent<SnailCell>().portrait.texture = Portrait(cell.creature);
            }
            if (ui.captureCard.gameObject.activeSelf)
            {
                var caught = home.Residents.Concat(home.Box).LastOrDefault(c => c.Label == ui.captureName.text);
                if (caught != null) ui.capturePortrait.texture = Portrait(caught);
            }
        }
    }
}
