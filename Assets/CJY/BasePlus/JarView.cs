using System.Collections.Generic;
using SnailPlus;
using TinyWorld;
using UnityEngine;

namespace BasePlus
{
    /// 거점에 놓인 비바리움의 모습. 멈춰 있는 땅과 물 위에서 달팽이만 숨을 쉰다.
    public class JarView
    {
        public const float Width = 1.7f;
        const float Stand = 0.55f, ResidentScale = 0.72f;

        public readonly Transform root;
        readonly Transform shell;
        readonly TankSim sim;
        readonly List<(Transform model, float phase)> snails = new List<(Transform, float)>();

        public JarView(VivariumTank tank, float[][] snapshot, IEnumerable<PlacedProp> props, IEnumerable<CreatureInstance> residents)
        {
            sim = new TankSim(tank.Sim.N, tank.Sim.cell, tank.Sim.wall);
            sim.Restore(snapshot);
            root = new GameObject("Jar").transform;
            shell = new GameObject("Shell").transform;
            shell.SetParent(root, false);
            float scale = Width / sim.size;
            shell.localScale = Vector3.one * scale;
            shell.localPosition = Vector3.up * (Stand + 0.5f * scale);

            Object.Instantiate(tank.floor, shell);
            var foot = Object.Instantiate(tank.floor, root);
            foot.localPosition = Vector3.up * (Stand * 0.5f);
            foot.localScale = new Vector3(Width * 0.62f, Stand, Width * 0.62f);
            foreach (var side in tank.sides) CopySide(side);

            var mesh = new TankMesh(shell, tank.terrainMaterial, tank.grassMaterial, tank.waterMaterial, tank.honeyMaterial);
            mesh.BuildTerrain(sim);
            mesh.BuildLiquids(sim);
            mesh.BuildGrass(sim);
            foreach (var p in props) AddProp(p);
            foreach (var c in residents) if (c != null) AddSnail(c);
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        }

        void CopySide(Transform source)
        {
            var side = Object.Instantiate(source, shell);
            // 유리, 테두리, 기둥 다음은 펼쳤을 때만 쓰는 배경 그림이다.
            for (int i = side.childCount - 1; i >= 3; i--) Object.DestroyImmediate(side.GetChild(i).gameObject);
            foreach (var r in side.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
        }

        void AddProp(PlacedProp p)
        {
            var model = MeshMerge.Copy(p.data.model, shell).transform;
            float ground = sim.Ground(p.x, p.z), surface = sim.Surface(p.x, p.z);
            float y = p.data.floats && surface - ground > 0.12f ? surface - p.data.draft * p.scale : ground - 0.03f;
            model.localPosition = new Vector3(p.x, y + p.lift, p.z);
            model.localRotation = Quaternion.Euler(0f, p.yaw, 0f);
            model.localScale = Vector3.one * p.Size;
        }

        void AddSnail(CreatureInstance c)
        {
            float reach = sim.size * 0.5f - 0.9f;
            var at = Vector3.zero;
            for (int i = 0; i < 30; i++)
            {
                at = new Vector3(Random.Range(-reach, reach), 0f, Random.Range(-reach, reach));
                if (c.species.swims == sim.WaterDepth(at.x, at.z) > 0.3f) break;
            }
            at.y = Mathf.Max(sim.Ground(at.x, at.z), sim.Surface(at.x, at.z) - 0.2f);
            var holder = new GameObject("Snail").transform;
            holder.SetParent(shell, false);
            holder.localPosition = at;
            holder.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            holder.localScale = Vector3.one * (ResidentScale * 1.3f * c.Size * Plus.Book.Of(c).size);
            var model = MeshMerge.Copy(c.species.model, holder).transform;
            Tint.Apply(model, c);
            snails.Add((model, Random.value * 6f));
        }

        public void MakeSolid()
        {
            var box = root.gameObject.AddComponent<BoxCollider>();
            float height = Stand + (sim.wall + 0.5f) * Width / sim.size;
            box.center = Vector3.up * (height * 0.5f);
            box.size = new Vector3(Width, height, Width);
        }

        public void Tick()
        {
            foreach (var (model, phase) in snails)
            {
                float s = Mathf.Sin(Time.time * 2.6f + phase) * 0.03f;
                model.localScale = new Vector3(1f - s, 1f - s, 1f + s * 2f);
            }
        }

        public void Destroy()
        {
            // TankMesh가 만든 메시는 게임 오브젝트를 지워도 남는다.
            foreach (var name in new[] { "Terrain", "Grass", "Honey", "Water" }) Object.Destroy(shell.Find(name).GetComponent<MeshFilter>().sharedMesh);
            Object.Destroy(root.gameObject);
        }
    }
}
