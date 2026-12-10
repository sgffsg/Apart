using Scripts.Data;
using UnityEditor;
using UnityEngine;

namespace Scripts.Editor
{
    [CustomEditor(typeof(LevelsDB))]
    public sealed class LevelsDBEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var database = (LevelsDB)target;
            EditorGUILayout.LabelField("Уровней", database.GetLastLevelNumber().ToString());
            EditorGUILayout.HelpBox("Редактируйте персонажей и их порядок через редактор: он сохраняет связи конфликтов.", MessageType.Info);
            if (GUILayout.Button("Открыть редактор уровней"))
                ApartLevelEditorWindow.Open(database);
        }
    }
}
