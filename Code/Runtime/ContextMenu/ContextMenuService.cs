using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;
using CoreEngine;
using LoggerEngine;
using UI.Components;
using UI.Elements;

namespace UI.ContextMenu
{

    [RequireComponent(typeof(UIDocument))]
    public class ContextMenuService : RegisteredService, ISwitch
    {
        [Header("Service Settings")]
        public VisualTreeAsset asset;
        [SerializeField]
        private bool isDebug = true;

        private ContextMenu m_instance;
        private VisualElement m_container;
        private VisualElement m_lastClicked;
        private readonly Dictionary<UIDocument, VisualElement> m_registeredDocuments = new Dictionary<UIDocument, VisualElement>();
        private readonly HashSet<UIDocument> m_pendingDocuments = new HashSet<UIDocument>();

        private UIDocument m_document;
        protected UIDocument document
        {
            get
            {
                if (m_document == null)
                {
                    m_document = GetComponent<UIDocument>();
                }
                return m_document;
            }
        }

        protected VisualElement root
        {
            get
            {
                return document.rootVisualElement;
            }
        }

        #region Unity
        protected override void OnEnable()
        {
            base.OnEnable();

            SceneManager.sceneLoaded += HandleSceneLoaded;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;

            var hierarchy = root.hierarchy;
            m_container = new Viewport();
            hierarchy.Add(m_container);

            if (asset == null)
            {
                LogWarning("ContextMenu asset is not assigned.");
                return;
            }

            if (m_instance == null)
            {
                var m_instance = asset.Instantiate();

                this.m_instance = m_instance.Q<ContextMenu>();

                m_container.Add(m_instance);

                Disable();
            }


            //VisualElement selected;
            //foreach (ContextMenuItem item in items)
            //{
            //    selected = root.Q<VisualElement>(item.name);
            //    selected.userData = item;

            //}

            RegisterRuntimeDocuments();

        }

        protected override void OnDisable()
        {
            base.OnDisable();

            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;

            //foreach (ContextMenuItem item in items)
            //{
            //    VisualElement selected = root.Q<VisualElement>(item.name);
            //}

            UnregisterAllDocuments();

            Disable();
        }
        #endregion

        #region Events
        private void OnGlobalMouseDown(MouseDownEvent evt)
        {
            Log("Global Mouse Pressed");

            if (m_instance == null)
            {
                return;
            }

            VisualElement target = evt.target as VisualElement;
            if (IsWithinMenu(target))
            {
                return;
            }

            if (IsContextTrigger(target, (MouseButton)evt.button, out m_lastClicked))
            {
                Log($"Pressed {m_lastClicked.name}");

                evt.StopPropagation();
                PositionContextMenu(evt.mousePosition);
                Enable();
                return;
            }

            Disable();
        }
        #endregion

        #region Scenes Events
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RegisterRuntimeDocuments();
        }

        private void HandleSceneUnloaded(Scene scene)
        {
            foreach (var document in m_registeredDocuments.Keys.Where(doc => doc == null || doc.gameObject.scene == scene).ToArray())
            {
                if (!m_registeredDocuments.TryGetValue(document, out var root) || root == null)
                {
                    m_registeredDocuments.Remove(document);
                    m_pendingDocuments.Remove(document);
                    continue;
                }

                if (document == null || document.rootVisualElement == null)
                {
                    m_registeredDocuments.Remove(document);
                    m_pendingDocuments.Remove(document);
                    continue;
                }

                root.UnregisterCallback<MouseDownEvent>(OnGlobalMouseDown, TrickleDown.TrickleDown);
                m_registeredDocuments.Remove(document);
                m_pendingDocuments.Remove(document);
            }
        }
        #endregion

        #region Helpers
        private void PositionContextMenu(Vector2 mousePosition)
        {
            if (m_instance == null)
            {
                return;
            }

            m_instance.style.left = mousePosition.x;
            m_instance.style.top = mousePosition.y;

            ClampToViewport(mousePosition);
        }

        private bool IsContextTrigger(VisualElement element, MouseButton button, out VisualElement selected)
        {
            while (element != null)
            {
                if (element is ContextMenuTarget target && target.filter == button)
                {
                    selected = element;
                    return true;
                }
                element = element.parent;
            }

            selected = null;
            return false;
        }

        private bool IsWithinMenu(VisualElement element)
        {
            while (element != null)
            {
                if (element == m_instance)
                {
                    return true;
                }
                element = element.parent;
            }

            return false;
        }

        private void ClampToViewport(Vector2 desiredPosition)
        {
            if (m_instance == null || m_container == null)
            {
                return;
            }

            VisualElement panelRoot = m_container.panel?.visualTree as VisualElement;
            if (panelRoot == null)
            {
                return;
            }

            float menuWidth = m_instance.resolvedStyle.width;
            float menuHeight = m_instance.resolvedStyle.height;

            float panelWidth = panelRoot.resolvedStyle.width;
            float panelHeight = panelRoot.resolvedStyle.height;

            bool invalidMenuSize = float.IsNaN(menuWidth) || float.IsNaN(menuHeight) || menuWidth <= 0f || menuHeight <= 0f;
            bool invalidPanelSize = float.IsNaN(panelWidth) || float.IsNaN(panelHeight) || panelWidth <= 0f || panelHeight <= 0f;

            if (invalidMenuSize || invalidPanelSize)
            {
                // Wait for layout to resolve before clamping position
                m_instance.schedule.Execute(() => ClampToViewport(desiredPosition)).StartingIn(0);
                return;
            }

            float clampedX = desiredPosition.x;
            float clampedY = desiredPosition.y;

            if (clampedX + menuWidth > panelWidth)
            {
                clampedX = panelWidth - menuWidth;
            }
            if (clampedY + menuHeight > panelHeight)
            {
                clampedY = panelHeight - menuHeight;
            }

            clampedX = Mathf.Max(0f, clampedX);
            clampedY = Mathf.Max(0f, clampedY);

            m_instance.style.left = clampedX;
            m_instance.style.top = clampedY;
        }
        #endregion

        #region Registration of Documents
        private void RegisterRuntimeDocuments()
        {
            CleanupStaleDocuments();

            var documents = Resources.FindObjectsOfTypeAll<UIDocument>();
            foreach (var document in documents)
            {
                TryRegisterDocument(document);
            }
        }

        private void TryRegisterDocument(UIDocument document)
        {
            if (!IsRuntimeDocument(document) || document.rootVisualElement == null)
            {
                return;
            }

            if (m_registeredDocuments.ContainsKey(document))
            {
                return;
            }

            if (document.rootVisualElement.panel == null)
            {
                void OnAttachedToPanel(AttachToPanelEvent evt)
                {
                    var target = evt.target as VisualElement;
                    target?.UnregisterCallback<AttachToPanelEvent>(OnAttachedToPanel);
                    m_pendingDocuments.Remove(document);
                    RegisterDocumentPanel(document);
                }

                if (!m_pendingDocuments.Add(document))
                {
                    return;
                }

                document.rootVisualElement.RegisterCallback<AttachToPanelEvent>(OnAttachedToPanel);
                return;
            }

            RegisterDocumentPanel(document);
        }

        private void RegisterDocumentPanel(UIDocument document)
        {
            if (document == null || document.rootVisualElement == null)
            {
                return;
            }

            var panelRoot = document.rootVisualElement.panel?.visualTree;
            if (panelRoot == null)
            {
                return;
            }

            if (m_registeredDocuments.ContainsKey(document))
            {
                return;
            }

            Log("Registering ContextMenuService to UIDocument: " + document.name);
            panelRoot.RegisterCallback<MouseDownEvent>(OnGlobalMouseDown, TrickleDown.TrickleDown);
            m_registeredDocuments.Add(document, panelRoot);
            m_pendingDocuments.Remove(document);
        }

        private void UnregisterAllDocuments()
        {
            foreach (var kvp in m_registeredDocuments)
            {
                var document = kvp.Key;
                var root = kvp.Value;
                if (document == null || document.rootVisualElement == null)
                {
                    continue;
                }

                root?.UnregisterCallback<MouseDownEvent>(OnGlobalMouseDown, TrickleDown.TrickleDown);
            }

            m_registeredDocuments.Clear();
            m_pendingDocuments.Clear();
        }

        private void CleanupStaleDocuments()
        {
            foreach (var doc in m_registeredDocuments.Where(kvp => kvp.Key == null || kvp.Value == null).Select(kvp => kvp.Key).ToArray())
            {
                m_registeredDocuments.Remove(doc);
            }

            m_pendingDocuments.RemoveWhere(doc => doc == null);
        }

        private static bool IsRuntimeDocument(UIDocument document)
        {
            if (document == null)
            {
                return false;
            }

            var scene = document.gameObject.scene;
            if (scene.IsValid())
            {
                return scene.isLoaded;
            }

            return document.gameObject.hideFlags == HideFlags.DontSave || document.gameObject.hideFlags == HideFlags.HideAndDontSave;
        }
        #endregion

        #region Debug Logging
        private void Log(string message)
        {
            if (!isDebug)
            {
                return;
            }

            DebugClient.Log(message);
        }

        private void LogWarning(string message)
        {
            if (!isDebug)
            {
                return;
            }

            DebugClient.LogWarning(message);
        }

        private void LogError(string message)
        {
            if (!isDebug)
            {
                return;
            }

            DebugClient.LogError(message);
        }
        #endregion

        #region Switch Implementation
        public bool isEnabled
        {
            get
            {
                if (m_instance == null)
                    return false;

                return m_instance.style.display == DisplayStyle.Flex;
            }
        }

        public void Enable()
        {
            if (m_instance == null)
            {
                return;
            }

            if (isEnabled)
            {
                m_instance.ClearContextUnsafe();
            }

            ContextMenuTarget target = m_lastClicked as ContextMenuTarget;
            if (target != null) 
            {
                foreach(IContextManipulator context in target.context)
                {
                    m_instance.AddContextUnsafe(context);
                }
            }
            else
            {
                LogError("No ContextMenuTarget found on last clicked element.");
            }
            

            m_instance.name = "ContextMenu";
            m_instance.style.display = DisplayStyle.Flex;
            m_instance.AddToClassList("context-menu--visible");
        }

        public void Disable()
        {
            if (m_instance == null)
            {
                return;
            }

            m_instance.ClearContextUnsafe();

            m_instance.RemoveFromClassList("context-menu--visible");
            m_instance.schedule.Execute(() =>
            {
                m_instance.style.display = DisplayStyle.None;
            }).StartingIn(200);
        }

        #endregion

        #region Service Registration
        public override void Register()
        {
            ServiceLocator.Register(this);
        }

        public override void Unregister()
        {
            ServiceLocator.Unregister(this);
        }

        #endregion
    }
}