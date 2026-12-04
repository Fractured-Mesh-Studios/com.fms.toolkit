using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace UI
{
    [DisallowMultipleComponent]
    public class SafeArea : MonoBehaviour
    {
        [SerializeField, HideInInspector] private List<UIDocument> m_excluded = new List<UIDocument>();

        private readonly List<UIDocument> m_documents = new List<UIDocument>();
        private HashSet<VisualElement> m_applied = new HashSet<VisualElement>();
        private HashSet<VisualElement> m_current = new HashSet<VisualElement>();

        public bool IsExcluded(UIDocument document) => m_excluded.Contains(document);

        public void SetExcluded(UIDocument document, bool excluded)
        {
            m_excluded.RemoveAll(d => d == null);
            if (excluded) { if (!m_excluded.Contains(document)) m_excluded.Add(document); }
            else m_excluded.Remove(document);
        }

        //Documents nested in another UIDocument are skipped: they already live inside the margins of their parent
        public static bool IsCandidate(UIDocument document) => document != null && document.parentUI == null;

        //Editor: runs when the component is added
        private void Reset()
        {
            ValidateSingle();
        }

        private void Awake()
        {
            ValidateSingle();
        }

        //Only one SafeArea per scene: the new one logs where the original is and removes itself
        private void ValidateSingle()
        {
            SafeArea original = FindOriginal();
            if (original == null) return;

            Debug.LogError($"There is already a SafeArea in the scene '{gameObject.scene.name}' at '{GetPath(original.transform)}'. The SafeArea in '{GetPath(transform)}' was removed.", original);

            if (Application.isPlaying)
            {
                enabled = false;
                Destroy(this);
                return;
            }

#if UNITY_EDITOR
            //Components can not be destroyed inside Reset
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null) DestroyImmediate(this);
            };
#endif
        }

        private SafeArea FindOriginal()
        {
            foreach (SafeArea other in FindObjectsByType<SafeArea>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (other != this && other.gameObject.scene == gameObject.scene) return other;
            }
            return null;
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

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;

            foreach (VisualElement root in m_applied)
            {
                ClearMargins(root);
            }
            m_applied.Clear();
        }

        private void Start()
        {
            Refresh();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Refresh();
        }

        //Call it after creating a UIDocument at runtime
        public void Refresh()
        {
            m_documents.Clear();
            foreach (UIDocument document in FindObjectsByType<UIDocument>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (IsCandidate(document)) m_documents.Add(document);
            }
        }

        private void LateUpdate()
        {
            m_current.Clear();

            foreach (UIDocument document in m_documents)
            {
                if (document == null || m_excluded.Contains(document))
                {
                    continue;
                }

                VisualElement root = document.rootVisualElement;
                if (root?.panel == null)
                {
                    continue;
                }

                Apply(root);
                m_current.Add(root);
            }

            foreach (VisualElement root in m_applied)
            {
                if (!m_current.Contains(root))
                {
                    ClearMargins(root);
                }
            }

            (m_applied, m_current) = (m_current, m_applied);
        }

        private static void Apply(VisualElement root)
        {
            Rect safeArea = Screen.safeArea;

            Vector2 leftTop = RuntimePanelUtils.ScreenToPanel(root.panel,
                new Vector2(safeArea.xMin, Screen.height - safeArea.yMax));
            Vector2 rightBottom = RuntimePanelUtils.ScreenToPanel(root.panel,
                new Vector2(Screen.width - safeArea.xMax, safeArea.yMin));

            SetMargins(root, leftTop.x, leftTop.y, rightBottom.x, rightBottom.y);
        }

        private static void ClearMargins(VisualElement root)
        {
            SetMargins(root, StyleKeyword.Null, StyleKeyword.Null, StyleKeyword.Null, StyleKeyword.Null);
        }

        private static void SetMargins(VisualElement element, StyleLength left, StyleLength top, StyleLength right, StyleLength bottom)
        {
            element.style.marginLeft = left;
            element.style.marginTop = top;
            element.style.marginRight = right;
            element.style.marginBottom = bottom;
        }
    }
}
