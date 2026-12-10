using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Scripts.Editor
{
    internal static class ConflictGridGUI
    {
        public const float HeaderHeight = 20f;
        public const float CellHeight = 20f;

        public static float GetHeight(int size)
        {
            return size <= 0 ? EditorGUIUtility.singleLineHeight : HeaderHeight + size * CellHeight;
        }

        public static void Draw(
            Rect rect,
            IList<string> names,
            int size,
            Func<int, int, bool> get,
            Action<int, int, bool> set,
            IList<Color> colors = null)
        {
            if (size <= 0)
                return;

            GUIStyle headerStyle = new GUIStyle(EditorStyles.miniBoldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip
            };
            GUIStyle rowStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip
            };

            float maxName = 40f;
            for (int i = 0; i < size; i++)
            {
                string name = NameAt(names, i);
                maxName = Mathf.Max(maxName, headerStyle.CalcSize(new GUIContent(name)).x);
            }

            float rowLabelWidth = Mathf.Clamp(maxName + 14f, 76f, 170f);
            float cellWidth = Mathf.Clamp(maxName + 14f, 44f, 96f);
            float available = Mathf.Max(40f, rect.width - rowLabelWidth);
            if (size > 0)
            {
                cellWidth = Mathf.Clamp(Mathf.Min(cellWidth, available / size), 22f, 96f);
            }

            for (int column = 0; column < size; column++)
            {
                Rect cellRect = new Rect(rect.x + rowLabelWidth + column * cellWidth, rect.y, cellWidth, HeaderHeight);
                if (colors != null && column < colors.Count)
                    EditorGUI.DrawRect(new Rect(cellRect.x + 2f, cellRect.y + HeaderHeight - 3f, cellRect.width - 4f, 2f), colors[column]);
                GUI.Label(cellRect, new GUIContent(NameAt(names, column), NameAt(names, column)), headerStyle);
            }

            for (int row = 0; row < size; row++)
            {
                float y = rect.y + HeaderHeight + row * CellHeight;
                Rect labelRect = new Rect(rect.x, y, Mathf.Max(20f, rowLabelWidth - 4f), CellHeight);
                string rowName = NameAt(names, row);
                if (colors != null && row < colors.Count)
                    EditorGUI.DrawRect(new Rect(labelRect.x, labelRect.y + 3f, 5f, CellHeight - 6f), colors[row]);
                labelRect.xMin += 8f;
                GUI.Label(labelRect, new GUIContent(rowName, rowName), rowStyle);

                for (int column = 0; column < size; column++)
                {
                    Rect cellRect = new Rect(rect.x + rowLabelWidth + column * cellWidth, y, cellWidth, CellHeight);
                    if (column == row)
                    {
                        GUI.Label(cellRect, "·", EditorStyles.centeredGreyMiniLabel);
                        continue;
                    }

                    float boxSize = 16f;
                    Rect boxRect = new Rect(
                        cellRect.x + (cellRect.width - boxSize) * 0.5f,
                        cellRect.y + (cellRect.height - boxSize) * 0.5f,
                        boxSize,
                        boxSize);

                    bool value = get(row, column);
                    bool next = EditorGUI.Toggle(boxRect, value);
                    if (next != value)
                        set(row, column, next);
                }
            }
        }

        private static string NameAt(IList<string> names, int index)
        {
            if (names == null || index < 0 || index >= names.Count)
                return (index + 1).ToString();

            string name = names[index];
            return string.IsNullOrEmpty(name) ? (index + 1).ToString() : name;
        }
    }
}
