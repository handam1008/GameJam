using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 원래 게임은 잠자리채를 휘두를 때 바람 자국을 바닥과 나란하게 그린다. 내리치는 동작에 맞춰 같은 그림을 세로로 세운다.
    public class ChopArc
    {
        // 원래 게임이 휘두른 자국에 쓰는 수명. 다른 소용돌이 효과는 수명이 달라 건드리지 않는다.
        const float SlashLife = 0.26f, Raise = 0.45f, Shrink = 0.72f, Lean = -30f;

        static readonly ParticleSystem.Particle[] found = new ParticleSystem.Particle[256];
        ParticleSystem flat, upright;

        public void Raised(Transform body)
        {
            if (flat == null && !Find()) return;
            int count = flat.GetParticles(found);
            bool any = false;
            for (int i = 0; i < count; i++)
            {
                if (Mathf.Abs(found[i].startLifetime - SlashLife) > 0.001f || found[i].remainingLifetime <= 0f) continue;
                upright.Emit(new ParticleSystem.EmitParams
                {
                    position = found[i].position + Vector3.up * Raise,
                    velocity = Vector3.zero,
                    startColor = found[i].startColor,
                    startSize = found[i].startSize * Shrink,
                    startLifetime = SlashLife,
                    // 머리 위에서 시작해 앞으로 떨어지는 방향으로 세운다.
                    rotation3D = (Quaternion.AngleAxis(Lean, body.right) * Quaternion.LookRotation(body.right, body.forward)).eulerAngles
                }, 1);
                found[i].remainingLifetime = 0f;
                any = true;
            }
            if (any) flat.SetParticles(found, count);
        }

        bool Find()
        {
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>())
                if (ps.name == "Swooshes") flat = ps;
            if (flat == null) return false;
            upright = Object.Instantiate(flat, flat.transform.parent);
            upright.name = "Upright Swooshes";
            var main = upright.main;
            main.startRotation3D = true;
            var view = upright.GetComponent<ParticleSystemRenderer>();
            view.renderMode = ParticleSystemRenderMode.Mesh;
            view.alignment = ParticleSystemRenderSpace.World;
            view.mesh = Sides();
            return true;
        }

        /// 어느 쪽에서 봐도 보이는 네모
        static Mesh Sides()
        {
            var mesh = new Mesh { name = "Two Sided Quad" };
            Vector3 a = new Vector3(-0.5f, -0.5f), b = new Vector3(0.5f, -0.5f), c = new Vector3(-0.5f, 0.5f), d = new Vector3(0.5f, 0.5f);
            mesh.vertices = new[] { a, b, c, d, a, b, c, d };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one, Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back, Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6 };
            return mesh;
        }
    }
}
