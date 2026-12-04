using CoreEngine;
using LoggerEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace UI
{
    public interface IFrameworkEvent
    {
        public void OnEnableSafe();
        public void OnDisableSafe();
    }

    public interface IFrameworkEnableHandler
    {
        public void Enable();
    }

    public interface IFrameworkDisableHandler
    {
        public void Disable();
    }

    public interface IFrameworkAwakeHandler
    {
        public void Awake();
    }

    public interface IFrameworkStartHandler
    {
        public void Start();
    }

    public interface IFrameworkUpdateHandler
    {
        public void Update();

    }

    public interface IFrameworkDestroyHandler
    {
        public void Destroy();
    }


    public class FrameworkEvent : MonoBehaviour
    {
        private UIDocument m_document;
        protected UIDocument document 
        {
            get
            {
                if (m_document == null)
                    m_document = GetComponent<UIDocument>();
                if (m_document == null)
                    m_document = GetComponentInParent<UIDocument>();
                return m_document; 
            }
        }

        private Child m_child;

        protected VisualElement root => document.rootVisualElement;
        
        private IFrameworkEvent[] m_cached;

        //Events Handlers
        private IFrameworkAwakeHandler[] m_awakeHandler;
        private IFrameworkStartHandler[] m_startHandler;
        private IFrameworkUpdateHandler[] m_updateHandler;
        private IFrameworkDestroyHandler[] m_destroyHandler;
        private IFrameworkEnableHandler[] m_enableHandler;
        private IFrameworkDisableHandler[] m_disableHandler;

        private FrameworkElement[] m_frameworkElement;

        [Header("Events")]
        public UnityEvent OnEnableSafe = new UnityEvent();
        public UnityEvent OnDisableSafe = new UnityEvent();


        private void Awake()
        {
            //Get all the handlers for the events and cache them for later use
            m_awakeHandler = GetHandler<IFrameworkAwakeHandler>();
            m_startHandler = GetHandler<IFrameworkStartHandler>();
            m_updateHandler = GetHandler<IFrameworkUpdateHandler>();
            m_destroyHandler = GetHandler<IFrameworkDestroyHandler>();
            m_enableHandler = GetHandler<IFrameworkEnableHandler>();
            m_disableHandler = GetHandler<IFrameworkDisableHandler>();

            m_frameworkElement = GetHandler<FrameworkElement>();

            foreach (var element in m_awakeHandler) { element.Awake(); }

            foreach (var element in m_frameworkElement) { element.Awake(); }
        }

        private void OnEnable()
        {
            m_cached = GetComponents<Behaviour>().OfType<IFrameworkEvent>().ToArray();
            m_child = GetComponent<Child>();

            VisualElement selected = m_child ? m_child.element : null;

            StartCoroutine(OnEnable_Internal(selected));

            
            foreach (var element in m_enableHandler) { element.Enable(); }

            foreach (var element in m_frameworkElement) { element.Enable(); }
        }

        private void OnDisable()
        {
            foreach (var element in m_disableHandler) { element.Disable(); }

            foreach (var element in m_frameworkElement) { element.Disable(); }

            m_cached = null;
            m_child = null;
        }

        private void Start()
        {
            foreach (var element in m_startHandler) { element.Start(); }

            foreach (var element in m_frameworkElement) { element.Start(); }
        }

        private void Update()
        {
            foreach (var element in m_updateHandler) { element.Update(); }

            foreach (var element in m_frameworkElement) { element.Update(); }
        }

        private void OnDestroy()
        {
            foreach (var element in m_destroyHandler) { element.Destroy(); }

            foreach (var element in m_frameworkElement) { element.Destroy(); }
        }

        private IEnumerator OnEnable_Internal(VisualElement element)
        {
            yield return WaitUntilRoot();

            if (element != null)
            {
                yield return WaitUntilElement(element);
            }

            root.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            root.RegisterCallback<DetachFromPanelEvent>(OnDetach);

            foreach (var e in m_cached)
            {
                e.OnEnableSafe();
            }

            OnEnableSafe.Invoke();
        }

        //private IEnumerator OnEnableChild_Internal() 
        //{
        //    yield return WaitUntilRoot();

        //    if (m_child)
        //        yield return WaitUntilElement(m_child.element);

        //    root.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
        //    root.RegisterCallback<DetachFromPanelEvent>(OnDetach);

        //    foreach (var e in m_cached)
        //    {
        //        e.OnEnableSafe();
        //    }

        //    OnEnableSafe.Invoke();
        //}

        private IEnumerator WaitUntilRoot()
        {
            yield return new WaitUntil(() => root != null);
        }

        private IEnumerator WaitUntilElement(VisualElement element)
        {
            yield return new WaitUntil(() => element != null);
        }

        private void OnDetach(DetachFromPanelEvent evt)
        {
            if(m_cached.IsNullOrEmpty()) return;

            foreach (var e in m_cached)
            {
                e.OnDisableSafe();
            }

            OnDisableSafe.Invoke();
        }

        private T[] GetHandler<T>() 
        {
            //Take all the UIDocuments in the object and cache them for later use
            var documents = GetComponents<UIDocument>().ToArray();

            if (documents.IsNullOrEmpty()) 
            {
                DebugClient.LogWarning($"No UIDocument found in {gameObject.name} or its parents. Please add a UIDocument component to this GameObject or one of its parents.");
                return Array.Empty<T>();
            }

            List<T> m_cache = new List<T>();

            VisualElement root;
            foreach (var document in documents)
            {
                root = document.rootVisualElement;

                if (root == null) continue;

                var elements = root.Query<VisualElement>().ToList();

                if (elements.Count == 0) continue;

                foreach (var element in elements)
                {
                    if (element is T)
                    {
                        m_cache.Add((T)(object)element);
                    }
                }
            }

            return m_cache.ToArray();
        }
    }
}