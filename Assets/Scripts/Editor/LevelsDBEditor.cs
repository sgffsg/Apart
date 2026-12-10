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
            DrawDefaultInspector();

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Конфликты редактируются галочками: матрица симметрична, отметка ставится в обе стороны.", MessageType.Info);
        }
    }
}
