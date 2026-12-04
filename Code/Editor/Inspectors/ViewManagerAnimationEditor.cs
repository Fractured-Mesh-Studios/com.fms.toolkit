using UnityEditor;

namespace UI
{
    //Draws the settings of the selected mode inline, right below the Mode field
    [CustomEditor(typeof(ViewManagerAnimation))]
    public class ViewManagerAnimationEditor : UnityEditor.Editor
    {
        private const string k_mode = "m_mode";
        private const string k_settings = "m_settings";

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var property = serializedObject.GetIterator();
            bool enterChildren = true;
            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (property.name == k_settings) continue;

                using (new EditorGUI.DisabledScope(property.name == "m_Script"))
                    EditorGUILayout.PropertyField(property, true);

                if (property.name == k_mode) 
                {
                    DrawSettings();
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawSettings()
        {
            var settings = serializedObject.FindProperty(k_settings);
            if (settings == null || settings.managedReferenceValue == null) return;

            var child = settings.Copy();
            var end = settings.GetEndProperty();
            if (!child.NextVisible(true) || SerializedProperty.EqualContents(child, end)) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField($"{settings.managedReferenceValue.GetType().Name} Settings", EditorStyles.boldLabel);
            EditorGUI.indentLevel++;
            do
            {
                EditorGUILayout.PropertyField(child, true);
            }
            while (child.NextVisible(false) && !SerializedProperty.EqualContents(child, end));
            EditorGUI.indentLevel--;
            EditorGUILayout.EndVertical();
        }
    }
}
