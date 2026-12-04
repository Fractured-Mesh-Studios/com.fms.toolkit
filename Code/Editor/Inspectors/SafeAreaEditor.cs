using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    //Lists every UIDocument in the scene that will be affected by the safe area
    [CustomEditor(typeof(SafeArea))]
    public class SafeAreaEditor : UnityEditor.Editor
    {
        private bool m_includeInactive = true;
        private bool m_expanded = true;
        private string m_search = string.Empty;
        private UnityEditor.IMGUI.Controls.SearchField m_searchField;
        private readonly List<UIDocument> m_documents = new List<UIDocument>();
        private readonly List<UIDocument> m_rows = new List<UIDocument>();
        private ReorderableList m_list;

        public override void OnInspectorGUI()
        {
            var target = (SafeArea)this.target;

            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script");
            serializedObject.ApplyModifiedProperties();

            m_includeInactive = EditorGUILayout.Toggle("Include inactive", m_includeInactive);

            //Filters by GameObject name. The All/None button only affects the filtered documents
            m_documents.Clear();
            foreach (var document in Collect(target, m_includeInactive))
            {
                if (Matches(document, m_search)) m_documents.Add(document);
            }

            //The first row of the list is the search field
            m_rows.Clear();
            m_rows.Add(null);
            m_rows.AddRange(m_documents);

            if (m_list == null)
            {
                m_list = new ReorderableList(m_rows, typeof(UIDocument), false, true, false, false)
                {
                    elementHeight = EditorGUIUtility.singleLineHeight + 4f,
                    drawHeaderCallback = DrawHeader,
                    drawElementCallback = DrawElement,
                };
            }

            if (m_expanded)
            {
                m_list.DoLayoutList();
            }
            else
            {
                var rect = GUILayoutUtility.GetRect(0f, m_list.headerHeight, GUILayout.ExpandWidth(true));
                if (Event.current.type == EventType.Repaint)
                    ReorderableList.defaultBehaviours.DrawHeaderBackground(rect);
                DrawHeader(new Rect(rect.x + 6f, rect.y + 1f, rect.width - 12f, rect.height - 2f));
            }
        }

        private static bool Matches(UIDocument document, string search)
        {
            if (string.IsNullOrWhiteSpace(search)) return true;
            return document.name.IndexOf(search.Trim(), System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void DrawHeader(Rect rect)
        {
            var count = $"{m_documents.Count} items";
            float width = EditorStyles.miniLabel.CalcSize(new GUIContent(count)).x;

            var owner = (SafeArea)target;
            bool allEnabled = m_documents.TrueForAll(d => !owner.IsExcluded(d));
            const float buttonWidth = 40f;
            var buttonRect = new Rect(rect.xMax - width - buttonWidth - 6f, rect.y + 1f, buttonWidth, rect.height - 2f);
            if (GUI.Button(buttonRect, allEnabled ? "None" : "All", EditorStyles.miniButton))
            {
                Undo.RecordObject(owner, allEnabled ? "Disable All Safe Area Documents" : "Enable All Safe Area Documents");
                foreach (var d in m_documents) owner.SetExcluded(d, allEnabled);
                EditorUtility.SetDirty(owner);
            }

            var foldoutRect = new Rect(rect.x + 10f, rect.y, rect.width - width - buttonWidth - 16f, rect.height);
            m_expanded = EditorGUI.Foldout(foldoutRect, m_expanded, "Affected Documents", true);
            EditorGUI.LabelField(new Rect(rect.xMax - width, rect.y, width, rect.height), count, EditorStyles.miniLabel);
        }

        private void DrawElement(Rect rect, int index, bool isActive, bool isFocused)
        {
            rect.y += 2f;
            rect.height = EditorGUIUtility.singleLineHeight;

            if (index == 0)
            {
                m_searchField ??= new UnityEditor.IMGUI.Controls.SearchField();
                m_search = m_searchField.OnGUI(rect, m_search);
                return;
            }

            var document = m_rows[index];
            if (document == null) return;

            var owner = (SafeArea)target;
            bool enabled = !owner.IsExcluded(document);
            var toggleRect = new Rect(rect.x, rect.y, 16f, rect.height);
            bool newEnabled = EditorGUI.Toggle(toggleRect, enabled);
            if (newEnabled != enabled)
            {
                Undo.RecordObject(owner, "Toggle Safe Area Document");
                owner.SetExcluded(document, !newEnabled);
                EditorUtility.SetDirty(owner);
            }
            rect.xMin += 20f;

            const float labelWidth = 150f;
            var labelRect = new Rect(rect.x, rect.y, labelWidth, rect.height);
            var fieldRect = new Rect(rect.x + labelWidth + 4f, rect.y, rect.width - labelWidth - 4f, rect.height);

            using (new EditorGUI.DisabledScope(!newEnabled || !document.isActiveAndEnabled))
                EditorGUI.LabelField(labelRect, new GUIContent($"[{document.name}]", GetPath(document.transform)));

            //Read only: changes are ignored, clicking pings the object
            EditorGUI.ObjectField(fieldRect, document, typeof(UIDocument), true);
        }

        //Same rule as runtime: every root UIDocument of the scene, in hierarchy order
        private static List<UIDocument> Collect(SafeArea owner, bool includeInactive)
        {
            var result = new List<UIDocument>();
            var scene = owner.gameObject.scene;
            if (!scene.IsValid())
            {
                AddDocuments(owner.transform.root.gameObject, includeInactive, result);
                return result;
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                AddDocuments(root, includeInactive, result);
            }
            return result;
        }

        private static void AddDocuments(GameObject root, bool includeInactive, List<UIDocument> result)
        {
            foreach (var document in root.GetComponentsInChildren<UIDocument>(includeInactive))
            {
                if (SafeArea.IsCandidate(document)) result.Add(document);
            }
        }

        private static string GetPath(Transform t)
        {
            string path = t.name;
            while (t.parent != null)
            {
                t = t.parent;
                path = $"{t.name}/{path}";
            }
            return path;
        }
    }
}
