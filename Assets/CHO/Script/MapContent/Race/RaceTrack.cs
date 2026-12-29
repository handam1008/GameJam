using UnityEngine;

namespace TinyWorld
{
    public class RaceTrack : MonoBehaviour
    {
        const int Steps = 360;
        const float StartAngle = -90f;

        readonly float[] reached = new float[Steps + 1];

        public float Length => reached[Steps];

        void Awake() => Measure();

        public void Measure()
        {
            for (int i = 1; i <= Steps; i++)
                reached[i] = reached[i - 1] + Vector3.Distance(Point(StartAngle + i - 1, 1f), Point(StartAngle + i, 1f));
        }

        Vector3 Point(float angle, float lane) =>
            transform.TransformPoint(Mathf.Cos(angle * Mathf.Deg2Rad) * lane, 0f, Mathf.Sin(angle * Mathf.Deg2Rad) * lane);

        float AngleAt(float distance)
        {
            distance = Mathf.Repeat(distance, Length);
            int i = System.Array.BinarySearch(reached, distance);
            if (i < 0) i = ~i;
            i = Mathf.Clamp(i, 1, Steps);
            return StartAngle + i - 1 + Mathf.InverseLerp(reached[i - 1], reached[i], distance);
        }

        public Vector3 At(float distance, float lane)
        {
            var point = Point(AngleAt(distance), lane);
            point.y = WorldLayout.Height(point.x, point.z);
            return point;
        }

        public Quaternion Facing(float distance, float lane) => Quaternion.LookRotation(At(distance + 0.6f, lane) - At(distance - 0.6f, lane));
    }
}
