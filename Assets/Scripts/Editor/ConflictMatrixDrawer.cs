using Scripts.Data.Conflict;
using UnityEditor;
using UnityEngine;

namespace Scripts.Editor
{
    [CustomPropertyDrawer(typeof(ConflictMatrix))]
    public sealed class ConflictMatrixDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            SerializedProperty sizeProperty = property.FindPropertyRelative("size");
            SerializedProperty cellsProperty = property.FindPropertyRelative("cells");

            int size = sizeProperty != null ? Mathf.Max(0, sizeProperty.intValue) : 0;
            if (size <= 0)
                return EditorGUIUtility.singleLineHeight;

            bool valid = cellsProperty != null && cellsProperty.arraySize == size * size;
            if (!valid)
                return EditorGUIUtility.singleLineHeight * 2f + 4f;

            return EditorGUIUtility.singleLineHeight + ConflictGridGUI.GetHeight(size);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty sizeProperty = property.FindPropertyRelative("size");
            SerializedProperty cellsProperty = property.FindPropertyRelative("cells");

            Rect labelRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);

            int size = sizeProperty != null ? Mathf.Max(0, sizeProperty.intValue) : 0;
            if (size <= 0)
            {
                EditorGUI.LabelField(labelRect, label.text, "нет акторов");
                return;
            }

            if (cellsProperty == null || cellsProperty.arraySize != size * size)
            {
                EditorGUI.LabelField(labelRect, label.text, "матрица повреждена");
                Rect hint = new Rect(
                    labelRect.x,
                    labelRect.y + EditorGUIUtility.singleLineHeight,
                    position.width,
                    EditorGUIUtility.singleLineHeight);
                EditorGUI.LabelField(hint, "Откройте Apart/Levels/Level Editor, чтобы пересобрать.");
                return;
            }

            EditorGUI.LabelField(labelRect, label);

            SerializedProperty actors = FindActors(property);
            string[] names = new string[size];
            for (int i = 0; i < size; i++)
                names[i] = ActorLabel(actors, i);

            Rect gridRect = new Rect(
                position.x,
                position.y + EditorGUIUtility.singleLineHeight,
                position.width,
                ConflictGridGUI.GetHeight(size));

            int capturedSize = size;
            SerializedProperty capturedCells = cellsProperty;
            ConflictGridGUI.Draw(
                gridRect,
                names,
                size,
                (row, column) => capturedCells.GetArrayElementAtIndex(row * capturedSize + column).boolValue,
                (row, column, value) =>
                {
                    capturedCells.GetArrayElementAtIndex(row * capturedSize + column).boolValue = value;
                    capturedCells.GetArrayElementAtIndex(column * capturedSize + row).boolValue = value;
                });
        }

        private static SerializedProperty FindActors(SerializedProperty property)
        {
            string path = property.propertyPath;
            const string suffix = "Conflicts";
            if (string.IsNullOrEmpty(path) || !path.EndsWith(suffix))
                return null;

            string actorsPath = path.Substring(0, path.Length - suffix.Length) + "Actors";
            return property.serializedObject.FindProperty(actorsPath);
        }

        private static string ActorLabel(SerializedProperty actors, int index)
        {
            if (actors == null || index < 0 || index >= actors.arraySize)
                return (index + 1).ToString();

            SerializedProperty actor = actors.GetArrayElementAtIndex(index);
            SerializedProperty displayName = actor.FindPropertyRelative("DisplayName");
            SerializedProperty id = actor.FindPropertyRelative("Id");

            string name = displayName != null ? displayName.stringValue : string.Empty;
            if (string.IsNullOrEmpty(name) && id != null)
                name = id.stringValue;
            if (string.IsNullOrEmpty(name))
                name = (index + 1).ToString();

            return name;
        }
    }
}
