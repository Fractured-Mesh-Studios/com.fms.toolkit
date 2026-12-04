using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UI;
using System.Collections.Generic;

namespace UI.Editor
{
    [CustomPropertyDrawer(typeof(VisualSelectorAttribute))]
    public class ParentNameSelectorPropertyDrawer : PropertyDrawer
    {
        private string[] m_hierarchyNames;
        private string[] m_hierarchyValues;
        private int m_selectedIndex;
        private bool m_useAutomaticDropdown = true;
        private const float ToggleWidth = 15f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.LabelField(position, label.text, "Use ParentNameSelector only on string fields");
                return;
            }

            var targetObject = property.serializedObject.targetObject as MonoBehaviour;
            if (targetObject == null)
            {
                EditorGUI.LabelField(position, label.text, "Target must be a MonoBehaviour");
                return;
            }

            BuildHierarchy(targetObject);

            EditorGUI.BeginProperty(position, label, property);

            Rect labelRect = new Rect(position.x, position.y, EditorGUIUtility.labelWidth, EditorGUIUtility.singleLineHeight);
            EditorGUI.LabelField(labelRect, label);

            Rect contentRect = new Rect(position.x + EditorGUIUtility.labelWidth, position.y, position.width - EditorGUIUtility.labelWidth, EditorGUIUtility.singleLineHeight);

            Rect toggleRect = new Rect(contentRect.x, contentRect.y, ToggleWidth, EditorGUIUtility.singleLineHeight);
            m_useAutomaticDropdown = EditorGUI.Toggle(toggleRect, m_useAutomaticDropdown);

            Rect fieldRect = new Rect(contentRect.x + ToggleWidth + 5, contentRect.y, contentRect.width - ToggleWidth - 5, EditorGUIUtility.singleLineHeight);

            if (m_useAutomaticDropdown)
            {
                string current = property.stringValue;
                var buttonContent = new GUIContent(string.IsNullOrEmpty(current) ? "(Empty)" : current);
                if (EditorGUI.DropdownButton(fieldRect, buttonContent, FocusType.Keyboard))
                {
                    var serializedObject = property.serializedObject;
                    string propertyPath = property.propertyPath;
                    var root = BuildTree(targetObject);
                    UnityEditor.PopupWindow.Show(fieldRect, new VisualElementTreePopup(root, current, fieldRect.width, value =>
                    {
                        serializedObject.Update();
                        var prop = serializedObject.FindProperty(propertyPath);
                        if (prop != null)
                        {
                            prop.stringValue = value;
                            serializedObject.ApplyModifiedProperties();
                        }
                    }));
                }
            }
            else
            {
                property.stringValue = EditorGUI.TextField(fieldRect, property.stringValue);
            }

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        private void BuildHierarchy(MonoBehaviour targetObject)
        {
            var uiDocument = targetObject.GetComponentInParent<UIDocument>();

            if (uiDocument == null || uiDocument.rootVisualElement == null)
            {
                m_hierarchyNames = new string[] { "(No available)" };
                m_hierarchyValues = new string[] { string.Empty };
                m_selectedIndex = 0;
                return;
            }

            var names = new List<string> { "(Empty)" };
            var values = new List<string> { string.Empty };
            TraverseVisualElement(uiDocument.rootVisualElement, "", names, values, 0);

            m_hierarchyNames = names.ToArray();
            m_hierarchyValues = values.ToArray();
        }

        private void TraverseVisualElement(VisualElement element, string parentPath, List<string> names, List<string> values, int depth)
        {
            if (element == null)
                return;

            if (!string.IsNullOrEmpty(element.name))
            {
                string indent = GetIndentString(depth);
                names.Add($"{indent}{element.name}");
                values.Add(element.name);
            }

            foreach (var child in element.Children())
            {
                TraverseVisualElement(child, parentPath, names, values, depth + 1);
            }
        }

        private string GetIndentString(int depth)
        {
            if (depth == 0)
                return string.Empty;

            string indent = string.Empty;
            for (int i = 0; i < depth - 1; i++)
            {
                indent += "    ";
            }
            indent += "|-->";
            return indent;
        }

        private void FindCurrentIndex(string currentValue)
        {
            m_selectedIndex = System.Array.IndexOf(m_hierarchyValues, currentValue);
            if (m_selectedIndex < 0)
            {
                m_selectedIndex = 0;
            }
        }

        private static VisualElementTreePopup.Node BuildTree(MonoBehaviour targetObject)
        {
            var root = new VisualElementTreePopup.Node(string.Empty, typeof(VisualElement));
            var uiDocument = targetObject.GetComponentInParent<UIDocument>();
            if (uiDocument != null && uiDocument.rootVisualElement != null)
            {
                bool isPrefab = PrefabUtility.IsPartOfAnyPrefab(uiDocument.gameObject)
                    || UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(uiDocument.gameObject) != null;
                string iconName = isPrefab ? "Prefab Icon" : "GameObject Icon";
                if (EditorGUIUtility.isProSkin) iconName = "d_" + iconName;
                var rootIcon = EditorGUIUtility.IconContent(iconName).image;

                int before = root.Children.Count;
                AddNodes(uiDocument.rootVisualElement, root);
                if (!string.IsNullOrEmpty(uiDocument.rootVisualElement.name) && root.Children.Count > before)
                {
                    root.Children[before].IconOverride = rootIcon;
                }

                var all = new List<VisualElementTreePopup.Node>();
                CollectNodes(root, all);
                var counts = new Dictionary<string, int>();
                foreach (var n in all)
                    counts[n.Name] = counts.TryGetValue(n.Name, out var c) ? c + 1 : 1;
                foreach (var n in all)
                    n.IsDuplicate = counts[n.Name] > 1;
            }
            return root;
        }

        private static void CollectNodes(VisualElementTreePopup.Node node, List<VisualElementTreePopup.Node> result)
        {
            foreach (var child in node.Children)
            {
                result.Add(child);
                CollectNodes(child, result);
            }
        }

        private static void AddNodes(VisualElement element, VisualElementTreePopup.Node parent)
        {
            if (element == null)
                return;

            var target = parent;
            if (!string.IsNullOrEmpty(element.name))
            {
                target = new VisualElementTreePopup.Node(element.name, element.GetType());
                parent.Children.Add(target);
            }

            foreach (var child in element.Children())
            {
                AddNodes(child, target);
            }
        }
    }

    internal class VisualElementTreePopup : PopupWindowContent
    {
        internal class Node
        {
            public readonly string Name;
            public readonly System.Type Type;
            public readonly List<Node> Children = new List<Node>();
            public Texture IconOverride;
            public bool IsDuplicate;

            public Node(string name, System.Type type)
            {
                Name = name;
                Type = type;
            }
        }

        private struct Row
        {
            public Node Node;
            public bool[] AncestorHasNext;
            public bool IsLast;
            public bool HasChildren;
            public bool Expanded;
            public bool IsMatch;
        }

        private const float RowHeight = 18f;
        private const float Indent = 14f;
        private const float Left = 4f;
        private const float SearchHeight = 24f;

        private static readonly HashSet<string> s_collapsed = new HashSet<string>();

        private readonly Node m_root;
        private readonly string m_current;
        private readonly float m_width;
        private readonly System.Action<string> m_onSelect;
        private readonly UnityEditor.IMGUI.Controls.SearchField m_searchField = new UnityEditor.IMGUI.Controls.SearchField();
        private string m_filter = string.Empty;
        private Vector2 m_scroll;
        private GUIContent m_icon;

        public VisualElementTreePopup(Node root, string current, float width, System.Action<string> onSelect)
        {
            m_root = root;
            m_current = current;
            m_width = width;
            m_onSelect = onSelect;
        }

        public override Vector2 GetWindowSize()
        {
            return new Vector2(Mathf.Max(m_width, 260f), 340f);
        }

        public override void OnOpen()
        {
            m_icon = EditorGUIUtility.IconContent(EditorGUIUtility.isProSkin ? "d_GameObject Icon" : "GameObject Icon");
            m_searchField.SetFocus();
        }

        public override void OnGUI(Rect rect)
        {
            m_filter = m_searchField.OnGUI(new Rect(rect.x + 4, rect.y + 4, rect.width - 8, 18), m_filter);
            bool filtering = !string.IsNullOrEmpty(m_filter);

            var rows = new List<Row>();
            BuildRows(m_root, rows, new List<bool>(), filtering);

            Rect listRect = new Rect(rect.x, rect.y + SearchHeight, rect.width, rect.height - SearchHeight);
            int totalRows = rows.Count + (filtering ? 0 : 1);
            Rect viewRect = new Rect(0, 0, listRect.width - 16, totalRows * RowHeight);
            m_scroll = GUI.BeginScrollView(listRect, m_scroll, viewRect);

            float y = 0;
            if (!filtering)
            {
                DrawEmptyRow(new Rect(0, y, listRect.width, RowHeight));
                y += RowHeight;
            }

            foreach (var row in rows)
            {
                DrawRow(new Rect(0, y, listRect.width, RowHeight), row, filtering);
                y += RowHeight;
            }

            if (filtering && rows.Count == 0)
            {
                GUI.Label(new Rect(Left, 0, listRect.width, RowHeight), "No results", EditorStyles.miniLabel);
            }

            GUI.EndScrollView();

            if (Event.current.type == EventType.MouseMove)
            {
                editorWindow.Repaint();
            }
        }

        private void BuildRows(Node parent, List<Row> rows, List<bool> ancestors, bool filtering)
        {
            var visible = new List<Node>();
            foreach (var child in parent.Children)
            {
                if (!filtering || SubtreeMatches(child))
                    visible.Add(child);
            }

            for (int i = 0; i < visible.Count; i++)
            {
                var node = visible[i];
                bool isLast = i == visible.Count - 1;
                bool hasChildren = filtering ? HasMatchingChild(node) : node.Children.Count > 0;
                bool expanded = filtering || !s_collapsed.Contains(GetKey(node, ancestors.Count));

                rows.Add(new Row
                {
                    Node = node,
                    AncestorHasNext = ancestors.ToArray(),
                    IsLast = isLast,
                    HasChildren = hasChildren,
                    Expanded = expanded,
                    IsMatch = !filtering || Matches(node)
                });

                if (hasChildren && expanded)
                {
                    ancestors.Add(!isLast);
                    BuildRows(node, rows, ancestors, filtering);
                    ancestors.RemoveAt(ancestors.Count - 1);
                }
            }
        }

        private bool Matches(Node node)
        {
            return node.Name.IndexOf(m_filter, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool SubtreeMatches(Node node)
        {
            return Matches(node) || HasMatchingChild(node);
        }

        private bool HasMatchingChild(Node node)
        {
            foreach (var child in node.Children)
            {
                if (SubtreeMatches(child))
                    return true;
            }
            return false;
        }

        private static string GetKey(Node node, int depth)
        {
            return depth + "/" + node.Name;
        }

        private void DrawEmptyRow(Rect rowRect)
        {
            DrawBackground(rowRect, string.IsNullOrEmpty(m_current));
            GUI.Label(new Rect(rowRect.x + Left + Indent, rowRect.y, rowRect.width, rowRect.height), "(Empty)");
            HandleClick(rowRect, string.Empty);
        }

        private void DrawRow(Rect rowRect, Row row, bool filtering)
        {
            int depth = row.AncestorHasNext.Length;
            DrawBackground(rowRect, row.Node.Name == m_current);

            if (Event.current.type == EventType.Repaint)
            {
                var lineColor = EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.25f) : new Color(0f, 0f, 0f, 0.3f);
                float midY = rowRect.y + rowRect.height * 0.5f;

                for (int k = 1; k < depth; k++)
                {
                    if (row.AncestorHasNext[k])
                    {
                        EditorGUI.DrawRect(new Rect(ColumnX(k - 1), rowRect.y, 1, rowRect.height), lineColor);
                    }
                }

                if (depth > 0)
                {
                    float x = ColumnX(depth - 1);
                    float bottom = row.IsLast ? midY : rowRect.yMax;
                    EditorGUI.DrawRect(new Rect(x, rowRect.y, 1, bottom - rowRect.y), lineColor);
                    float endX = Left + depth * Indent + (row.HasChildren ? 2f : Indent);
                    EditorGUI.DrawRect(new Rect(x, midY, endX - x, 1), lineColor);
                }
            }

            float arrowX = rowRect.x + Left + depth * Indent;
            Rect arrowRect = new Rect(arrowX, rowRect.y, Indent, rowRect.height);
            if (row.HasChildren && !filtering)
            {
                bool expanded = EditorGUI.Foldout(arrowRect, row.Expanded, GUIContent.none);
                if (expanded != row.Expanded)
                {
                    string key = GetKey(row.Node, depth);
                    if (expanded) s_collapsed.Remove(key);
                    else s_collapsed.Add(key);
                }
            }

            Rect iconRect = new Rect(arrowX + Indent, rowRect.y + 1, 16, 16);
            var icon = row.Node.IconOverride != null ? row.Node.IconOverride : GetIcon(row.Node.Type);
            if (icon == null && m_icon != null)
            {
                icon = m_icon.image;
            }
            if (icon != null)
            {
                GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
            }

            if (Event.current.type == EventType.Repaint)
            {
                float nameWidth = EditorStyles.boldLabel.CalcSize(new GUIContent(row.Node.Name)).x;
                var typeRect = new Rect(iconRect.xMax + 6 + nameWidth, rowRect.y, rowRect.width, rowRect.height);
                var prevColor = GUI.color;
                GUI.color = new Color(prevColor.r, prevColor.g, prevColor.b, 0.45f);
                GUI.Label(typeRect, $"({row.Node.Type.Name})", EditorStyles.miniLabel);
                GUI.color = prevColor;
            }

            var style = row.IsMatch ? EditorStyles.label : EditorStyles.centeredGreyMiniLabel;
            var labelRect = new Rect(iconRect.xMax + 2, rowRect.y, rowRect.width - iconRect.xMax, rowRect.height);
            if (row.IsMatch)
            {
                GUI.Label(labelRect, row.Node.Name, filtering ? EditorStyles.boldLabel : style);
            }
            else
            {
                var prev = GUI.color;
                GUI.color = new Color(prev.r, prev.g, prev.b, 0.5f);
                GUI.Label(labelRect, row.Node.Name, EditorStyles.label);
                GUI.color = prev;
            }

            if (row.Node.IsDuplicate)
            {
                var warnRect = new Rect(rowRect.xMax - 36, rowRect.y + 1, 16, 16);
                var warn = EditorGUIUtility.IconContent("console.warnicon.sml");
                GUI.Label(warnRect, new GUIContent(warn.image, $"Duplicate name '{row.Node.Name}'. Query will resolve to the first match."));
            }

            HandleClick(rowRect, row.Node.Name);
        }

        private static readonly Dictionary<string, string> s_iconNames = new Dictionary<string, string>
        {
            { "Button", "Button" },
            { "Toggle", "Toggle" },
            { "ToggleButtonGroup", "ToggleButtonGroup" },
            { "RadioButton", "RadioButton" },
            { "RadioButtonGroup", "RadioButtonGroup" },
            { "Slider", "Slider" },
            { "SliderInt", "SliderInt" },
            { "MinMaxSlider", "MinMaxSlider" },
            { "ProgressBar", "ProgressBar" },
            { "Scroller", "Scroller" },
            { "ScrollView", "ScrollView" },
            { "ListView", "ListView" },
            { "TreeView", "TreeView" },
            { "MultiColumnListView", "MultiColumnListView" },
            { "MultiColumnTreeView", "MultiColumnTreeView" },
            { "Foldout", "Foldout" },
            { "DropdownField", "Dropdown" },
            { "EnumField", "Enum" },
            { "TextField", "TextField" },
            { "IntegerField", "IntegerField" },
            { "FloatField", "FloatField" },
            { "Image", "Image" },
            { "Label", "Label" },
            { "TextElement", "Label" },
            { "GroupBox", "GroupBox" },
            { "TabView", "TabView" },
            { "Tab", "Tab" },
            { "TemplateContainer", "VisualElement" },
            { "VisualElement", "VisualElement" }
        };

        private static readonly string[] s_iconFolders =
        {
            "UIBuilderPackageResources/Icons/{0}/Library/{1}.png",
            "UIBuilderPackageResources/Icons/{0}/Library/{1}@2x.png",
            "Packages/com.unity.ui.builder/Editor/UIBuilderPackageResources/Icons/{0}/Library/{1}.png"
        };

        private static readonly Dictionary<System.Type, Texture> s_iconCache = new Dictionary<System.Type, Texture>();

        private static Texture GetIcon(System.Type type)
        {
            if (type == null)
                return null;

            if (s_iconCache.TryGetValue(type, out var cached))
                return cached;

            Texture texture = null;
            for (var t = type; t != null && texture == null; t = t.BaseType)
            {
                if (s_iconNames.TryGetValue(t.Name, out var iconName))
                {
                    texture = LoadBuilderIcon(iconName);
                }
            }

            s_iconCache[type] = texture;
            return texture;
        }

        private static Dictionary<string, string> s_bundleIconPaths;
        private static AssetBundle s_editorBundle;

        private static void IndexEditorBundle()
        {
            s_bundleIconPaths = new Dictionary<string, string>();
            var method = typeof(EditorGUIUtility).GetMethod("GetEditorAssetBundle",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            s_editorBundle = method?.Invoke(null, null) as AssetBundle;
            // Debug.Log($"[VisualSelector] GetEditorAssetBundle method found: {method != null}, bundle: {(s_editorBundle != null ? s_editorBundle.name : "null")}");
            if (s_editorBundle == null)
                return;

            var allNames = s_editorBundle.GetAllAssetNames();
            // try
            // {
            //     string dumpPath = System.IO.Path.GetFullPath("Library/VisualSelector_EditorBundle.txt");
            //     System.IO.File.WriteAllLines(dumpPath, allNames);
            //     Debug.Log($"[VisualSelector] Editor bundle assets: {allNames.Length}. Full list written to: {dumpPath}");
            // }
            // catch (System.Exception e)
            // {
            //     Debug.LogWarning($"[VisualSelector] Could not write bundle dump: {e.Message}");
            // }

            string skin = EditorGUIUtility.isProSkin ? "/dark/" : "/light/";
            string otherSkin = EditorGUIUtility.isProSkin ? "/light/" : "/dark/";
            var scores = new Dictionary<string, int>();
            var sizeSuffix = new System.Text.RegularExpressions.Regex(@"@\d+x$");

            foreach (var path in allNames)
            {
                if (!path.EndsWith(".png") || path.StartsWith("builtin skins/"))
                    continue;

                bool isBuilder = path.Contains("builder");
                if (!isBuilder && !path.Contains("icons/"))
                    continue;

                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                bool hiRes = sizeSuffix.IsMatch(file);
                file = sizeSuffix.Replace(file, string.Empty);
                bool darkPrefix = file.StartsWith("d_");
                if (darkPrefix) file = file.Substring(2);
                if (file.EndsWith(" icon")) file = file.Substring(0, file.Length - 5);
                file = file.Replace(" ", string.Empty).Replace("-", string.Empty).Replace("_", string.Empty);

                int score = 0;
                if (isBuilder) score += 16;
                if (path.Contains("/library/")) score += 8;
                if (path.Contains(skin)) score += 4;
                else if (path.Contains(otherSkin)) score -= 4;
                if (darkPrefix == EditorGUIUtility.isProSkin) score += 2;
                if (path.EndsWith("@2x.png")) score += 1;

                if (!scores.TryGetValue(file, out var best) || score > best)
                {
                    scores[file] = score;
                    s_bundleIconPaths[file] = path;
                }
            }

            // var report = new List<string>();
            // foreach (var name in s_iconNames.Values)
            // {
            //     string key = name.ToLowerInvariant();
            //     report.Add(s_bundleIconPaths.TryGetValue(key, out var p) ? $"{name} -> {p}" : $"{name} -> (missing)");
            // }
            // Debug.Log($"[VisualSelector] Indexed icons: {s_bundleIconPaths.Count}\n{string.Join("\n", report)}");
        }

        private static Texture LoadBuilderIcon(string iconName)
        {
            if (s_bundleIconPaths == null)
                IndexEditorBundle();

            if (s_editorBundle != null && s_bundleIconPaths.TryGetValue(iconName.ToLowerInvariant(), out var bundlePath))
            {
                var bundleTexture = s_editorBundle.LoadAsset<Texture2D>(bundlePath);
                if (bundleTexture != null)
                    return bundleTexture;
            }

            string skin = EditorGUIUtility.isProSkin ? "Dark" : "Light";
            foreach (var format in s_iconFolders)
            {
                var texture = EditorGUIUtility.Load(string.Format(format, skin, iconName)) as Texture;
                if (texture != null)
                    return texture;
            }
            // Debug.LogWarning($"[VisualSelector] Icon not found
            return null;
        }

        private static float ColumnX(int column)
        {
            return Left + column * Indent + Indent * 0.5f;
        }

        private static void DrawBackground(Rect rowRect, bool selected)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            if (selected)
            {
                EditorGUI.DrawRect(rowRect, EditorGUIUtility.isProSkin ? new Color(0.17f, 0.36f, 0.53f) : new Color(0.23f, 0.45f, 0.69f, 0.6f));
            }
            else if (rowRect.Contains(Event.current.mousePosition))
            {
                EditorGUI.DrawRect(rowRect, new Color(0.5f, 0.5f, 0.5f, 0.2f));
            }
        }

        private void HandleClick(Rect rowRect, string value)
        {
            var evt = Event.current;
            if (evt.type == EventType.MouseDown && evt.button == 0 && rowRect.Contains(evt.mousePosition))
            {
                m_onSelect?.Invoke(value);
                evt.Use();
                editorWindow.Close();
            }
        }
    }
}
