using System.Collections.Generic;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 마법진은 풀과 땅을 뚫고 보이지만, 플레이어와 달팽이 몸 위에는 겹쳐 그려지지 않아야 한다.
    public class BodyMask
    {
        const float Range = 20f;
        const int LastOpaque = 2500;

        readonly Host host;
        readonly Material material;
        readonly List<MeshRenderer> parts = new List<MeshRenderer>();

        public int Drawn { get; private set; }

        public BodyMask(Host host)
        {
            this.host = host;
            material = new Material(Resources.Load<Shader>("BodyMask"));
        }

        public void Draw(Component target)
        {
            Drawn = 0;
            var player = host.Game.player;
            Add(player);
            foreach (var body in Combatant.All)
                if (body != player && body != target && (body.transform.position - player.transform.position).sqrMagnitude < Range * Range) Add(body);
            if (target != player) Add(target);
        }

        void Add(Component body)
        {
            body.GetComponentsInChildren(parts);
            foreach (var part in parts)
            {
                var look = part.sharedMaterial;
                if (!part.enabled || look == null || look.renderQueue > LastOpaque || !part.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) continue;
                var settings = new RenderParams(material) { layer = part.gameObject.layer };
                for (int i = 0; i < filter.sharedMesh.subMeshCount; i++) Graphics.RenderMesh(settings, filter.sharedMesh, i, part.localToWorldMatrix);
                Drawn++;
            }
        }
    }
}
