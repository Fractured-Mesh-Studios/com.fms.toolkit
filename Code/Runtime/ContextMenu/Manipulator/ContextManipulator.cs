using LoggerEngine;
using UI.ContextMenu;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public class ContextManipulator : IContextManipulator
    {
        public ContextManipulator(string title, string category)
        {
            m_title = title;
            m_category = category;
            m_priority = 0;
        }

        public ContextManipulator(string title, string category, int priority)
        {
            m_title = title;
            m_category = category;
            m_priority = priority;
        }

        [SerializeField] private string m_title, m_category;
        [SerializeField] private int m_priority;

        private VisualElement m_target;

        public string title => m_title;

        public string category => m_category;

        public int priority => m_priority;

        public VisualElement target { set => m_target = value; get => m_target; }

        public UnityEvent<ClickEvent> OnClick = new UnityEvent<ClickEvent>();

        public void OnGeometryChangedFromTarget(GeometryChangedEvent evt)
        {
            
        }

        public void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<ClickEvent>(OnClick_Internal);
        }

        public void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<ClickEvent>(OnClick_Internal);
        }

        private void OnClick_Internal(ClickEvent evt)
        {
            OnClick.Invoke(evt);
            
            evt.StopPropagation();
        }


    }
}
