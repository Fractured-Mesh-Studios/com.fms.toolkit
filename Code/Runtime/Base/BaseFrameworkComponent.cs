using System;
using UnityEngine;
using UnityEngine.UIElements;
using LoggerEngine;

namespace UI
{
    [RequireComponent(typeof(FrameworkEvent))]
    public abstract class BaseFrameworkComponent : MonoBehaviour, IFrameworkEvent
    {
        private UIDocument m_document;
        protected virtual UIDocument document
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

        protected VisualElement root => document.rootVisualElement;

        protected VisualElement.Hierarchy hierarchy => root.hierarchy;

        public abstract void OnDisableSafe();
        public abstract void OnEnableSafe();

        protected T GetElement<T>() where T : VisualElement
        {
            try
            {
                return root.Q<T>();
            }
            catch (Exception e)
            {
                DebugClient.LogException(e, this);
                throw e;
            }
        }
        
        protected T GetElement<T>(string name) where T : VisualElement
        {
            try
            { 
                return root.Q<T>(name);
            }
            catch(Exception e) 
            {
                DebugClient.LogException(e, this);
                throw e;
            }
        }
    }
}
