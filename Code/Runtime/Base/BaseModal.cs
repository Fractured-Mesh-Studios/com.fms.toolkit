using UnityEngine;
using System.Collections;
using System.Linq;
using UnityEngine.UIElements;

namespace UI
{
    public abstract class BaseModal : BaseFrameworkServices, ISwitch
    {
        #region Overrides
        private UIDocument m_modalDocument;

        protected override UIDocument document
        {
            get
            {
                if (!m_modalDocument)
                    m_modalDocument = GetComponentInParent<UIDocument>();
                return m_modalDocument;
            }
        }

        #endregion

        [Header("Animation")]
        [SerializeField, USSClassSelector] private string m_windowAnimClass = "modal-anim";
        [SerializeField, USSClassSelector] private string m_windowHiddenClass = "modal-anim--hidden";
        [SerializeField, USSClassSelector] private string m_backdropAnimClass = "backdrop-fade";
        [SerializeField, USSClassSelector] private string m_backdropHiddenClass = "backdrop-fade--hidden";
        [SerializeField, Min(0f)] private float m_hideDuration = 0.3f;

        public void Enable()
        {
            gameObject.SetActive(true);

            var backdrop = GetBackdrop();
            var window = GetWindow();

            UIAnimation.AddClass(backdrop, m_backdropAnimClass);
            UIAnimation.AddClass(backdrop, m_backdropHiddenClass);
            UIAnimation.AddClass(window, m_windowAnimClass);
            UIAnimation.AddClass(window, m_windowHiddenClass);
            window.style.opacity = StyleKeyword.Null;
            window.style.scale = StyleKeyword.Null;

            StartCoroutine(UIAnimation.Show(backdrop, (backdrop, m_backdropHiddenClass), (window, m_windowHiddenClass)));
        }

        public void Disable()
        {
            var backdrop = GetBackdrop();
            StartCoroutine(UIAnimation.Hide(backdrop, m_hideDuration, () => gameObject.SetActive(false), (backdrop, m_backdropHiddenClass), (GetWindow(), m_windowHiddenClass)));
        }

        private VisualElement GetBackdrop() =>
            root.Q(className: "modal-backdrop") ?? root;

        private VisualElement GetWindow() =>
            root.Q(className: "modal-window") ?? root.Children().FirstOrDefault();

        public bool isEnabled => gameObject.activeInHierarchy;
    }
}
