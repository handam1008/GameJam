using UnityEngine;

namespace TinyWorld
{
    /// 월드에 떠 있는 안내 글자. 항상 카메라를 본다.
    public class WorldLabel : MonoBehaviour
    {
        [TextArea] public string text;
        public float size = 0.12f;
        TextMesh mesh;

        void Awake()
        {
            mesh = gameObject.AddComponent<TextMesh>();
            mesh.font = GameUI.Font;
            mesh.fontSize = 60;
            mesh.characterSize = size;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.text = text;
            mesh.fontStyle = FontStyle.Bold;
            mesh.color = Palette.Ink.Alpha(0.85f);
            GetComponent<MeshRenderer>().sharedMaterial = GameUI.Font.material;
        }

        public void SetText(string value) => mesh.text = value;

        void LateUpdate()
        {
            GetComponent<MeshRenderer>().enabled = GameManager.Instance.CanControl;
            transform.rotation = Camera.main.transform.rotation;
        }
    }
}
