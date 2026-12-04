using UnityEngine;
using UnityEngine.UIElements;
using UI.Components;
using LoggerEngine;
using UnityEngine.Events;
using UI.Elements;



#if UNITY_EDITOR
using UnityEditor;
#endif

namespace UI.Components
{
    [DefaultExecutionOrder(-100)]
    public class ChildViewport : MonoBehaviour
    {
        [Header("Events")]
        public UnityEvent onViewportCreated = new UnityEvent();

        public UnityEvent onViewportDeleted = new UnityEvent();
        
        private Viewport viewport;

        private UIDocument m_document;

        private VisualElement root => m_document.rootVisualElement;

        private void Start()
        {
            CreateViewportIfNeeded();
        }

        /// <summary>
        /// Creates the Viewport element dynamically if it doesn't exist
        /// </summary>
        public bool CreateViewportIfNeeded()
        {
            if (viewport == null)
            {
                viewport = new Viewport();
            
                // Get the UIToolkit root panel from the document
                m_document = GetComponent<UIDocument>();
                if(!m_document)
                    m_document = GetComponentInParent<UIDocument>();

                if (m_document && root != null)
                {
                    root.Add(viewport);

                    DebugClient.Log("Viewport Created Successfully", gameObject);

                    onViewportCreated.Invoke();

                    return true;
                }
                else
                {
                    DebugClient.LogWarning("UIDocument not found on this GameObject. Make sure you have a UIDocument component attached." ,gameObject);
                    return false;
                }
            }

            return false;
        }

        /// <summary>
        /// Removes the Viewport from the hierarchy
        /// </summary>
        public void RemoveViewport()
        {
            if (viewport != null)
            {
                viewport.RemoveFromHierarchy();
                viewport = null;
            }
        }

        /// <summary>
        /// Recreates the Viewport by removing the previous one and creating a new one
        /// </summary>
        public void RecreateViewport()
        {
            RemoveViewport();
            CreateViewportIfNeeded();
        }

        public Viewport GetViewport()
        {
            return viewport;
        }
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(ChildViewport))]
public class ChildViewportEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // Draw default properties
        DrawDefaultInspector();

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Viewport Management", EditorStyles.boldLabel);
        EditorGUILayout.Space(5);

        ChildViewport childViewport = (ChildViewport)target;

        // Button to create the Viewport
        if (GUILayout.Button("Create Viewport", GUILayout.Height(35)))
        {
            childViewport.CreateViewportIfNeeded();
            EditorUtility.SetDirty(childViewport);
        }

        // Button to remove the Viewport
        if (GUILayout.Button("Remove Viewport", GUILayout.Height(35)))
        {
            childViewport.RemoveViewport();
            EditorUtility.SetDirty(childViewport);
        }

        // Button to recreate the Viewport
        if (GUILayout.Button("Recreate Viewport", GUILayout.Height(35)))
        {
            childViewport.RecreateViewport();
            EditorUtility.SetDirty(childViewport);
        }

        EditorGUILayout.Space(5);

        // Display current Viewport information
        var viewport = childViewport.GetViewport();
        if (viewport != null)
        {
            EditorGUILayout.HelpBox("✓ Viewport exists in the hierarchy", MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox("✗ Viewport has not been created yet", MessageType.Warning);
        }
    }
}
#endif
