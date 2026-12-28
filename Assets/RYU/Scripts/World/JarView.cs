using UnityEngine;

namespace TinyWorld
{
    /// 유리병 안에 내용물을 아주 작게 보여준다. 등에 멘 병과 책상 위 병이 함께 쓴다.
    public class JarView : MonoBehaviour
    {
        [Tooltip("내용물이 놓일 바닥 가운데")] public Transform content;
        public float contentRadius = 0.3f;
        public float modelScale = 0.17f;

        const float LandScale = 0.47f / Terrarium.Extent;

        Vector3 baseScale;
        float pulse;
        Mesh soil, water;

        void Awake() => baseScale = transform.localScale;

        public void Show(Vivarium jar)
        {
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
            ShowLand(jar.Land);
            int index = 0;
            foreach (var prop in jar.Props) Place(prop.model, index++);
            foreach (var creature in jar.Creatures) Place(creature.species.model, index++);
        }

        /// 꾸민 땅과 물도 아주 작게 보인다.
        void ShowLand(Terrarium land)
        {
            if (soil == null) { soil = new Mesh(); water = new Mesh(); }
            TerrariumView.FillSoil(land, soil);
            TerrariumView.FillWater(land, water);
            var room = GameManager.Instance.room;
            foreach (var (mesh, source) in new[] { (soil, room.ground), (water, room.land.water.GetComponent<Renderer>()) })
            {
                var layer = new GameObject("Land", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                layer.SetParent(content, false);
                layer.localPosition = Vector3.up * 0.025f;
                layer.localScale = Vector3.one * LandScale;
                layer.GetComponent<MeshFilter>().sharedMesh = mesh;
                layer.GetComponent<MeshRenderer>().sharedMaterial = source.sharedMaterial;
            }
        }

        public void Pulse() => pulse = 1f;

        void Update()
        {
            pulse = Mathf.MoveTowards(pulse, 0f, 2.2f * Time.deltaTime);
            transform.localScale = baseScale * (1f + Mathf.Sin(pulse * Mathf.PI * 3f) * pulse * 0.28f);
            content.Rotate(0f, 12f * Time.deltaTime, 0f);
        }

        void Place(GameObject model, int index)
        {
            float angle = index * 360f / Vivarium.Capacity;
            var t = Instantiate(model, content).transform;
            foreach (var c in t.GetComponentsInChildren<Collider>()) c.enabled = false;
            t.localPosition = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * contentRadius;
            t.localRotation = Quaternion.Euler(0f, angle + 90f, 0f);
            t.localScale = Vector3.one * modelScale;
        }
    }
}
