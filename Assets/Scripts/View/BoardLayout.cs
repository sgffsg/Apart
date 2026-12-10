using Scripts.Data.Level;
using UnityEngine;

namespace Scripts.View
{
    public static class BoardLayout
    {
        public static Vector3 GetLocationPosition(LevelData level, int index)
        {
            int count = level == null || level.Locations == null ? 0 : level.Locations.Count;
            if (count == 0)
                return Vector3.zero;

            float spacing = GetSpacing(count);
            float x = (index - (count - 1) * 0.5f) * spacing;
            return new Vector3(x, 0f, 0f);
        }

        public static void GetHorizontalRange(LevelData level, out float minX, out float maxX)
        {
            int count = level == null || level.Locations == null ? 0 : level.Locations.Count;
            if (count == 0)
            {
                minX = 0f;
                maxX = 0f;
                return;
            }

            float spacing = GetSpacing(count);
            float span = (count - 1) * spacing;
            minX = -span * 0.5f;
            maxX = span * 0.5f;
        }

        private static float GetSpacing(int count)
        {
            return Mathf.Clamp(18f / Mathf.Max(1, count - 1), 6f, 10f);
        }
    }
}
