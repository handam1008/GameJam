using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TinyWorld
{
    public class MapIcon : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Button button;
        public Image picture;

        public System.Action<bool> hovered;

        public void OnPointerEnter(PointerEventData e) => hovered?.Invoke(true);
        public void OnPointerExit(PointerEventData e) => hovered?.Invoke(false);
    }
}
