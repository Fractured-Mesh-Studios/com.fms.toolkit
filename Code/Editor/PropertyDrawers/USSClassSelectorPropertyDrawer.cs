using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace UI.Editor
{
    [CustomPropertyDrawer(typeof(USSClassSelectorAttribute))]
    public class USSClassSelectorPropertyDrawer : PropertyDrawer
    {
        private const string NoneOption = "<None>";
        private const string CustomOption = "<Custom...>";
        private const float ButtonWidth = 22f;

        private static readonly Regex ClassRegex = new Regex(@"\.(-?[_a-zA-Z][_a-zA-Z0-9-]*)", RegexOptions.Compiled);
        private static readonly Regex CommentRegex = new Regex(@"/\*.*?\*/", RegexOptions.Singleline | RegexOptions.Compiled);

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.LabelField(position, label.text, "Use USSClassSelector only on string fields");
                return;
            }

            var classes = GetClasses(property.serializedObject.targetObject);

            EditorGUI.BeginProperty(position, label, property);

            var fieldRect = new Rect(position.x, position.y, position.width - ButtonWidth - 2f, position.height);
            var buttonRect = new Rect(position.xMax - ButtonWidth, position.y, ButtonWidth, position.height);

            var options = new List<string> { NoneOption };
            options.AddRange(classes);
            options.Add(CustomOption);

            var value = property.stringValue;
            int index = string.IsNullOrEmpty(value) ? 0 : options.IndexOf(value);

            if (index < 0)
            {
                // Valor que no existe en ningún USS: se edita como texto libre
                var textRect = new Rect(fieldRect.x, fieldRect.y, fieldRect.width - 70f, fieldRect.height);
                var popupRect = new Rect(textRect.xMax + 2f, fieldRect.y, 68f, fieldRect.height);

                property.stringValue = EditorGUI.TextField(textRect, label, value);
                int picked = EditorGUI.Popup(popupRect, options.Count - 1, options.ToArray());
                if (picked != options.Count - 1)
                    property.stringValue = picked == 0 ? string.Empty : options[picked];
            }
            else
            {
                int picked = EditorGUI.Popup(fieldRect, label.text, index, options.ToArray());
                if (picked != index)
                {
                    if (picked == 0) property.stringValue = string.Empty;
                    else if (picked == options.Count - 1) property.stringValue = "custom-class";
                    else property.stringValue = options[picked];
                }
            }

            if (GUI.Button(buttonRect, EditorGUIUtility.IconContent("Refresh"), EditorStyles.iconButton))
                s_cache.Clear();

            EditorGUI.EndProperty();
        }

        private static readonly Dictionary<string, string[]> s_cache = new Dictionary<string, string[]>();

        private static string[] GetClasses(Object target)
        {
            var uxmlPath = target is Component component ? FindUxmlPath(component.transform) : string.Empty;

            if (s_cache.TryGetValue(uxmlPath, out var cached)) return cached;

            IEnumerable<string> ussPaths = string.IsNullOrEmpty(uxmlPath)
                // Sin UIDocument enlazado: todos los USS del proyecto
                ? AssetDatabase.FindAssets("t:StyleSheet", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)
                // Con UIDocument: solo los USS que usa su UXML (incluye templates anidados)
                : AssetDatabase.GetDependencies(uxmlPath, true);

            var result = ParseClasses(ussPaths.Where(p => p.EndsWith(".uss")));
            s_cache[uxmlPath] = result;
            return result;
        }

        /// <summary>
        /// Recorre la jerarquía de Unity hacia arriba y devuelve el primer UXML (VisualTreeAsset)
        /// referenciado por algún componente (Child, UIDocument, etc.).
        /// </summary>
        private static string FindUxmlPath(Transform transform)
        {
            for (var t = transform; t != null; t = t.parent)
            {
                foreach (var c in t.GetComponents<Component>())
                {
                    if (c == null) continue;
                    var it = new SerializedObject(c).GetIterator();
                    while (it.Next(true))
                    {
                        if (it.propertyType == SerializedPropertyType.ObjectReference &&
                            it.objectReferenceValue is UnityEngine.UIElements.VisualTreeAsset vta)
                            return AssetDatabase.GetAssetPath(vta);
                    }
                }
            }
            return string.Empty;
        }

        private static string[] ParseClasses(IEnumerable<string> paths)
        {
            var set = new HashSet<string>();
            foreach (var path in paths)
            {
                if (!File.Exists(path)) continue;

                var text = CommentRegex.Replace(File.ReadAllText(path), string.Empty);
                // Solo analizamos los selectores (lo que va antes de cada '{')
                foreach (var block in text.Split('}'))
                {
                    int brace = block.IndexOf('{');
                    if (brace < 0) continue;
                    foreach (Match m in ClassRegex.Matches(block.Substring(0, brace)))
                        set.Add(m.Groups[1].Value);
                }
            }
            return set.OrderBy(c => c).ToArray();
        }
    }
}
