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
        public struct Plant { public Vector2 position; public byte kind; public float size, turn; }

        public const float BaseRadius = 9f;
        public const float WaterLevel = -0.6f;
        public const float ShoreLimit = WaterLevel + 0.15f;
        public const float SeabedLevel = WaterLevel - 5f;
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
        public static string[] PlantKinds { get; private set; }
        public static Plant[] Plants { get; private set; }

        static short[] heights;
        static byte[] regions, surfaces;

        static WorldLayout() => Load();

        public static void Load() => Load(Resources.Load<TextAsset>("WorldMap"));

        public static void Load(TextAsset map)
        {
            using (var reader = new BinaryReader(new MemoryStream(map.bytes)))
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
                PlantKinds = new string[reader.ReadInt32()];
                for (int i = 0; i < PlantKinds.Length; i++) PlantKinds[i] = reader.ReadString();
                Plants = new Plant[reader.ReadInt32()];
                for (int i = 0; i < Plants.Length; i++)
                    Plants[i] = new Plant { position = ReadPoint(reader), kind = reader.ReadByte(), size = reader.ReadSingle(), turn = reader.ReadSingle() };
            }
        }

        static Vector2 ReadPoint(BinaryReader reader) => new Vector2(reader.ReadSingle(), reader.ReadSingle());
        static Vector3 ReadVector(BinaryReader reader) => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

        public static float HeightAt(int column, int row) =>
            heights[Mathf.Clamp(row, 0, Rows - 1) * Columns + Mathf.Clamp(column, 0, Columns - 1)] * 0.01f;

        public static float Height(float x, float z)
        {
            float u = (x - Origin.x) / Cell, v = (z - Origin.y) / Cell;
            int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v);
            u -= i; v -= j;
            float side = HeightAt(i + 1, j), up = HeightAt(i, j + 1);
            if (u + v <= 1f)
            {
                float near = HeightAt(i, j);
                return near + (side - near) * u + (up - near) * v;
            }
            float far = HeightAt(i + 1, j + 1);
            return far + (up - far) * (1f - u) + (side - far) * (1f - v);
        }

        public static float Lowest(Vector2 point, float radius)
        {
            float low = Height(point.x, point.y);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                low = Mathf.Min(low, Height(point.x + Mathf.Cos(a) * radius, point.y + Mathf.Sin(a) * radius));
            }
            return low;
        }

        public static Vector3 OnGround(Vector2 point, float lift = 0f) => new Vector3(point.x, Height(point.x, point.y) + lift, point.y);

        static int Nearest(float x, float z) =>
            Mathf.Clamp(Mathf.RoundToInt((z - Origin.y) / Cell), 0, Rows - 1) * Columns + Mathf.Clamp(Mathf.RoundToInt((x - Origin.x) / Cell), 0, Columns - 1);

        public static Region RegionAt(float x, float z) => Regions[regions[Nearest(x, z)]];
        public static Surface SurfaceAt(float x, float z) => (Surface)surfaces[Nearest(x, z)];

        public static bool CanStand(float x, float z)
        {
            return Height(x, z) > ShoreLimit + 0.1f && IsFlat(x, z);
        }

        public static bool IsSeabed(float x, float z) => Height(x, z) < SeabedLevel && IsFlat(x, z);

        static bool IsFlat(float x, float z)
        {
            float height = Height(x, z);
            return Mathf.Abs(Height(x + 1f, z) - height) < StandSlope && Mathf.Abs(Height(x - 1f, z) - height) < StandSlope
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
