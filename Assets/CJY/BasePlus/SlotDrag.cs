using System;
using System.Collections.Generic;
using System.Linq;
using TinyWorld;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BasePlus
{
    public class DragCell : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<DragCell> began;
        public Action<PointerEventData> moved, ended;
        /// 보관함 칸에만 있다. 생물칸은 -1이 아닌 번호로 찾는다.
        public CreatureInstance creature;
        public int slot = -1;

        public void OnBeginDrag(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) began(this); }
        public void OnDrag(PointerEventData e) => moved(e);
        public void OnEndDrag(PointerEventData e) => ended(e);
    }

    public class WheelCell : MonoBehaviour, IScrollHandler
    {
        public Action<int> turned;
        public void OnScroll(PointerEventData e) { if (e.scrollDelta.y != 0f) turned(e.scrollDelta.y > 0f ? -1 : 1); }
    }

    /// 비바리움의 생물칸 1~6과 보관함을 끌어다 놓아 자리를 바꾼다. 휠은 SnailPick이 맡는다.
    public class SlotDrag
    {
        readonly Host host;
        readonly VivariumPanel panel;
        readonly RawImage ghost;
        DragCell held;

        GameManager Game => host.Game;
        Vivarium Home => Game.Vivarium;

        public SlotDrag(Host host)
        {
            this.host = host;
            panel = host.Ui.vivarium;
            for (int i = 0; i < panel.residents.Length; i++)
            {
                Watch(panel.residents[i], i, null);
            }
            ghost = SnailPlus.PlusUi.Rect("DragGhost", panel.transform, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 110f).gameObject.AddComponent<RawImage>();
            ghost.raycastTarget = false;
            ghost.gameObject.SetActive(false);
        }

        void Watch(SnailCell cell, int slot, CreatureInstance creature)
        {
            var drag = cell.gameObject.AddComponent<DragCell>();
            drag.slot = slot;
            drag.creature = creature;
            drag.began = Begin;
            drag.moved = e => { if (held != null) ghost.transform.position = e.position; };
            drag.ended = End;
        }

        CreatureInstance Of(DragCell cell) => cell.slot >= 0 ? Home.Slots[cell.slot] : cell.creature;

        void Begin(DragCell cell)
        {
            var creature = Of(cell);
            if (creature == null) return;
            held = cell;
            ghost.texture = Portraits.Of(creature.species.model);
            ghost.color = creature.tint.Alpha(0.85f);
            ghost.transform.SetAsLastSibling();
            ghost.transform.position = cell.transform.position;
            ghost.gameObject.SetActive(true);
            Sfx.Play(Sound.Hover, 0.6f);
        }

        void End(PointerEventData e)
        {
            if (held == null) return;
            var from = held;
            held = null;
            ghost.gameObject.SetActive(false);
            Drop(from, e.position, e.pressEventCamera);
        }

        public void Drop(DragCell from, Vector2 at, Camera camera)
        {
            bool Over(Component c) => c.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)c.transform, at, camera);
            int to = Array.FindIndex(panel.residents, Over);
            bool done = false;
            if (to >= 0) done = from.slot >= 0 ? Swap(from.slot, to) : Bring(from.creature, to);
            else if (from.slot >= 0)
            {
                var cell = panel.box.activeSelf ? BoxCells().FirstOrDefault(Over) : null;
                if (cell != null) done = Bring(cell.creature, from.slot);
                else if (Over(panel.boxButton) || panel.box.activeSelf && Over(panel.box.transform)) done = Store(from.slot);
            }
            if (!done) return;
            if (to >= 0) Select(to);
            Sfx.Play(Sound.Click);
        }

        public bool Swap(int a, int b)
        {
            if (a == b) return false;
            (Home.Slots[a], Home.Slots[b]) = (Home.Slots[b], Home.Slots[a]);
            return true;
        }

        /// 보관함에서 칸으로. 그 칸에 있던 달팽이는 보관함으로 간다.
        public bool Bring(CreatureInstance creature, int slot)
        {
            if (!Home.Box.Contains(creature)) return false;
            Recall(slot);
            Home.Withdraw(creature, slot);
            Game.tank.Sync();
            return true;
        }

        public bool Store(int slot)
        {
            if (Home.Slots[slot] == null) return false;
            Recall(slot);
            Home.Store(slot);
            Game.tank.Sync();
            return true;
        }

        void Recall(int slot)
        {
            if (Home.Out != null && Home.Out == Home.Slots[slot]) Game.RecallAlly();
        }

        /// 이미 고른 칸을 다시 누르면 가까이 보기가 열리므로 다른 칸일 때만 고른다.
        void Select(int slot)
        {
            if (panel.breed.activeSelf || Game.tank.Editor.Focused != null || panel.residents[slot].mark.enabled) return;
            panel.residents[slot].button.onClick.Invoke();
        }

        IEnumerable<DragCell> BoxCells() => panel.boxGrid.GetComponentsInChildren<DragCell>();

        public void Late()
        {
            if (held != null && (!Game.VivariumOpen || Of(held) == null)) { held = null; ghost.gameObject.SetActive(false); }
            if (Game.VivariumOpen && panel.box.activeSelf) WatchBox();
        }

        /// 보관함 화면은 목록 순서대로 칸을 만든다. 새 칸과 아직 짝이 없는 달팽이를 같은 순서로 잇는다.
        void WatchBox()
        {
            var fresh = panel.boxGrid.GetComponentsInChildren<SnailCell>().Where(c => c.GetComponent<DragCell>() == null).ToList();
            if (fresh.Count == 0) return;
            var known = new HashSet<CreatureInstance>(BoxCells().Select(c => c.creature));
            var waiting = Home.Box.Where(c => !known.Contains(c)).ToList();
            for (int i = 0; i < Mathf.Min(fresh.Count, waiting.Count); i++) Watch(fresh[i], -1, waiting[i]);
        }
    }
}
