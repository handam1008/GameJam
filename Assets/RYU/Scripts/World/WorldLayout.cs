using System.IO;
using UnityEngine;

namespace TinyWorld
{
    public enum Surface : byte { Ground, Road, Water, Lava, Shell }

    public static class WorldLayout
    {
        public struct Region { public string key, name; public Vector2 position; }
        public struct Bridge { public Vector3 from, to; }
        public struct Place { public string kind, name; public Vector2 position; }
        public struct Plant { public Vector2 position; public byte kind; public float size; public Color root, tip; }

        public const float BaseRadius = 9f;
        public const float WaterLevel = -0.6f;
        public const float ShoreLimit = WaterLevel + 0.15f;
        public const int ShoreLayer = 4;
        public const int Solid = ~(1 << ShoreLayer);
        const float StandSlope = 0.55f;

        public static readonly Vector3 Arena = new Vector3(110f, 26f, 187f);
        public static readonly Vector3 Gate = new Vector3(99f, 0f, 129.8f);

        public static int Columns { get; private set; }
        public static int Rows { get; private set; }
        public static float Cell { get; private set; }
        public static Vector2 Origin { get; private set; }
        public static Vector2 Size => new Vector2(Columns - 1, Rows - 1) * Cell;
        public static Region[] Regions { get; private set; }
        public static Bridge[] Bridges { get; private set; }
        public static Place[] Places { get; private set; }
        public static Plant[] Plants { get; private set; }

        static short[] heights;
        static byte[] regions, surfaces;

        static WorldLayout() => Load();

        public static void Load()
        {
            using (var reader = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("WorldMap").bytes)))
            {
                Columns = reader.ReadInt32();
                Rows = reader.ReadInt32();
                Cell = reader.ReadSingle();
                Origin = ReadPoint(reader);
                heights = new short[Columns * Rows];
                for (int i = 0; i < heights.Length; i++) heights[i] = reader.ReadInt16();
                regions = reader.ReadBytes(heights.Length);
                surfaces = reader.ReadBytes(heights.Length);
                Regions = new Region[reader.ReadInt32()];
                for (int i = 0; i < Regions.Length; i++) Regions[i] = new Region { key = reader.ReadString(), name = reader.ReadString(), position = ReadPoint(reader) };
                Bridges = new Bridge[reader.ReadInt32()];
                for (int i = 0; i < Bridges.Length; i++) Bridges[i] = new Bridge { from = ReadVector(reader), to = ReadVector(reader) };
                Places = new Place[reader.ReadInt32()];
                for (int i = 0; i < Places.Length; i++) Places[i] = new Place { kind = reader.ReadString(), name = reader.ReadString(), position = ReadPoint(reader) };
                Plants = new Plant[reader.ReadInt32()];
                for (int i = 0; i < Plants.Length; i++)
                    Plants[i] = new Plant { position = ReadPoint(reader), kind = reader.ReadByte(), size = reader.ReadSingle(), root = ReadColor(reader), tip = ReadColor(reader) };
            }
        }

        static Vector2 ReadPoint(BinaryReader reader) => new Vector2(reader.ReadSingle(), reader.ReadSingle());
        static Vector3 ReadVector(BinaryReader reader) => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        static Color ReadColor(BinaryReader reader) => new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), 255);

        public static float HeightAt(int column, int row) =>
            heights[Mathf.Clamp(row, 0, Rows - 1) * Columns + Mathf.Clamp(column, 0, Columns - 1)] * 0.01f;

        public static float Height(float x, float z)
        {
            float u = (x - Origin.x) / Cell, v = (z - Origin.y) / Cell;
            int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v);
            return Mathf.Lerp(Mathf.Lerp(HeightAt(i, j), HeightAt(i + 1, j), u - i), Mathf.Lerp(HeightAt(i, j + 1), HeightAt(i + 1, j + 1), u - i), v - j);
        }

        public static Vector3 OnGround(Vector2 point, float lift = 0f) => new Vector3(point.x, Height(point.x, point.y) + lift, point.y);

        static int Nearest(float x, float z) =>
            Mathf.Clamp(Mathf.RoundToInt((z - Origin.y) / Cell), 0, Rows - 1) * Columns + Mathf.Clamp(Mathf.RoundToInt((x - Origin.x) / Cell), 0, Columns - 1);

        public static Region RegionAt(float x, float z) => Regions[regions[Nearest(x, z)]];
        public static Surface SurfaceAt(float x, float z) => (Surface)surfaces[Nearest(x, z)];

        public static bool CanStand(float x, float z)
        {
            float height = Height(x, z);
            return height > ShoreLimit + 0.1f
                && Mathf.Abs(Height(x + 1f, z) - height) < StandSlope && Mathf.Abs(Height(x - 1f, z) - height) < StandSlope
                && Mathf.Abs(Height(x, z + 1f) - height) < StandSlope && Mathf.Abs(Height(x, z - 1f) - height) < StandSlope;
        }

        public static Element ElementAt(Vector3 position) => ElementOf(RegionAt(position.x, position.z).key);

        public static Element ElementOf(string region)
        {
            switch (region)
            {
                case "fire": case "desert": return Element.Fire;
                case "lake": case "coral": return Element.Water;
                case "wind": return Element.Wind;
                case "earth": case "swamp": case "pen": return Element.Earth;
                default: return Element.None;
            }
        }
    }
}
