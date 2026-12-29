using UnityEngine;

namespace BasePlus
{
    /// 발밑에 번지는 옅은 그늘. 햇빛 그림자가 약한 곳에서도 발이 땅에 닿아 보이게 한다.
    public class HeroShadow : MonoBehaviour
    {
        static readonly int Left = Shader.PropertyToID("_Left"), Right = Shader.PropertyToID("_Right"), Body = Shader.PropertyToID("_Body");

        [Tooltip("CJY/ContactShadow 재질")] public Material material;

        Transform box;
        MeshRenderer view;
        MaterialPropertyBlock block;

        public void Cast(Vector3 left, Vector3 right, float leftFloor, float rightFloor, float strength)
        {
            if (material == null) return;
            if (box == null) Build();
            view.enabled = strength > 0.02f;
            if (!view.enabled) return;
            var middle = (left + right) * 0.5f;
            middle.y = (leftFloor + rightFloor) * 0.5f;
            box.SetPositionAndRotation(middle, Quaternion.identity);
            block.SetVector(Left, Foot(left, leftFloor, strength));
            block.SetVector(Right, Foot(right, rightFloor, strength));
            block.SetVector(Body, new Vector4(middle.x, middle.y, middle.z, strength));
            view.SetPropertyBlock(block);
        }

        /// 발이 땅에서 멀어질수록 그늘이 옅어진다.
        static Vector4 Foot(Vector3 ankle, float floor, float strength)
        {
            float height = Mathf.Max(0f, ankle.y - floor - 0.3f);
            return new Vector4(ankle.x, floor, ankle.z, strength * Mathf.Exp(-height * 4f));
        }

        void Build()
        {
            var go = new GameObject("Contact Shadow");
            // 모델 밖에 두어야 물에 비치는 몸이나 피격 반짝임에 섞이지 않는다.
            box = go.transform;
            box.localScale = new Vector3(4.4f, 2.4f, 4.4f);
            go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            view = go.AddComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            block = new MaterialPropertyBlock();
        }

        void OnDisable()
        {
            if (view != null) view.enabled = false;
        }

        void OnDestroy()
        {
            if (box != null) Destroy(box.gameObject);
        }
    }
}
