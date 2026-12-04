using UI.Components;
using UI.Elements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public class Child : MonoBehaviour
    {
        private UIDocument m_uiDocument;
        protected UIDocument UIDocument
        {
            get
            {
                if (m_uiDocument == null)
                {
                    m_uiDocument = GetComponentInParent<UIDocument>();
                }
                return m_uiDocument;
            }
        }

        public VisualElement root => UIDocument.rootVisualElement;

        [SerializeField]
        [VisualSelector]
        private string parentName;

        [SerializeField]
        private VisualTreeAsset sourceAsset;

        private VisualElement m_parent;

        private VisualElement m_element;
        public VisualElement element => m_element;

        private void OnEnable()
        {
            AddVisualElement();
        }

        private void OnDisable()
        {
            RemoveVisualElement();
        }

        private void AddVisualElement() 
        {
            m_parent = root.Query<VisualElement>(parentName);
            if (m_parent == null) 
            {
                m_parent = new Viewport();

                root.Add(m_parent);
                m_parent.name = parentName;

                //m_parent.style.position = Position.Absolute;
                //m_parent.style.flexGrow = 1;
                //m_parent.style.top = 0;
                //m_parent.style.left = 0;
                //m_parent.style.right = 0;
                //m_parent.style.bottom = 0;
                //m_parent.pickingMode = PickingMode.Ignore;
            }

            m_element = sourceAsset.Instantiate();
            m_element.style.flexGrow = 1;
            m_element.name = sourceAsset.name;

            m_parent.Add(m_element);
        }

        private void RemoveVisualElement()
        {
            if (m_element == null) 
                return;

            m_parent.Remove(m_element);
        }
    }
}
