using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    [RequireComponent(typeof(UIDocument))]
    public abstract class BaseView : BaseFrameworkServices, ISwitch
    {
        private ViewManager m_controller;
        protected ViewManager controller
        {
            get
            {
                if (m_controller == null)
                {
                    m_controller = GetComponentInParent<ViewManager>();
                }
                return m_controller;
            }
        }

        private ModalManager m_modalController;
        protected ModalManager modalController 
        {
            get
            {
                if (m_modalController == null)
                {
                    m_modalController = GetComponentInParent<ModalManager>();
                }
                return m_modalController;
            }
        }

        #region Switch
        bool ISwitch.isEnabled => gameObject.activeInHierarchy;

        public void Enable()
        {
            gameObject.SetActive(true);
        }

        public void Disable()
        {
            gameObject.SetActive(false);
        }
        #endregion
    }
}
