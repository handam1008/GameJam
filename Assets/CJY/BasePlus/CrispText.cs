using System;
using UnityEngine;
using UnityEngine.UI;

namespace BasePlus
{
    /// 칸을 키우면 작게 찍은 글자 그림이 늘어나 뭉개진다. 늘어난 만큼 글자를 크게 찍고 도로 줄여 또렷하게 둔다.
    public class CrispText
    {
        readonly Text text;
        readonly int font;
        readonly Vector2 size;
        readonly Vector3 scale;

        CrispText(Text text)
        {
            this.text = text;
            font = text.fontSize;
            size = text.rectTransform.sizeDelta;
            scale = text.rectTransform.localScale;
        }

        /// 칸 바로 아래에 있고 크기가 고정된 글자만 다룬다.
        public static CrispText[] Under(Transform cell)
        {
            var found = Array.FindAll(cell.GetComponentsInChildren<Text>(true),
                t => t.transform.parent == cell && !t.resizeTextForBestFit && t.rectTransform.anchorMin == t.rectTransform.anchorMax);
            return Array.ConvertAll(found, t => new CrispText(t));
        }

        public void Fit(float zoom)
        {
            int wanted = Mathf.Max(1, Mathf.RoundToInt(font * zoom));
            if (text.fontSize == wanted) return;
            float real = wanted / (float)font;
            text.fontSize = wanted;
            text.rectTransform.sizeDelta = size * real;
            text.rectTransform.localScale = scale / real;
        }
    }
}
