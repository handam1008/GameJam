using UnityEngine;

namespace TinyWorld
{
    public class Explored
    {
        const float Edge = 8f;

        public readonly Texture2D Texture;
        readonly byte[] cells;
        readonly int columns, rows;
        readonly Vector2 origin, size;

        public Explored(Vector2 origin, Vector2 size, float cell)
        {
            this.origin = origin;
            this.size = size;
            columns = Mathf.CeilToInt(size.x / cell);
            rows = Mathf.CeilToInt(size.y / cell);
            cells = new byte[columns * rows];
            Texture = new Texture2D(columns, rows, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp, name = "Explored" };
            Upload();
        }

        void Upload()
        {
            Texture.SetPixelData(cells, 0);
            Texture.Apply(false);
        }

        public void Save(SaveData data) => data.explored = System.Convert.ToBase64String(cells);

        public void Load(SaveData data)
        {
            var saved = System.Convert.FromBase64String(data.explored);
            if (saved.Length != cells.Length) return;
            saved.CopyTo(cells, 0);
            Upload();
        }

        Vector2 Cell => new Vector2(size.x / columns, size.y / rows);

        public bool Seen(float x, float z)
        {
            int c = (int)((x - origin.x) / Cell.x), r = (int)((z - origin.y) / Cell.y);
            return c >= 0 && r >= 0 && c < columns && r < rows && cells[r * columns + c] > 127;
        }

        public void Reveal(float x, float z, float radius)
        {
            var cell = Cell;
            float u = (x - origin.x) / cell.x, v = (z - origin.y) / cell.y;
            int reachC = Mathf.CeilToInt((radius + Edge) / cell.x), reachR = Mathf.CeilToInt((radius + Edge) / cell.y);
            for (int r = Mathf.Max(0, (int)v - reachR); r <= Mathf.Min(rows - 1, (int)v + reachR); r++)
                for (int c = Mathf.Max(0, (int)u - reachC); c <= Mathf.Min(columns - 1, (int)u + reachC); c++)
                {
                    float distance = new Vector2((c + 0.5f - u) * cell.x, (r + 0.5f - v) * cell.y).magnitude;
                    byte light = (byte)(255f * Mathf.Clamp01((radius + Edge - distance) / Edge));
                    int i = r * columns + c;
                    if (light > cells[i]) cells[i] = light;
                }
            Upload();
        }
    }
}
