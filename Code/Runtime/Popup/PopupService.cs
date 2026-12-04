using UnityEngine;
using UnityEngine.UIElements;
using System;
using CoreEngine; // Para Action

namespace UI
{
    public class PopupService : RegisteredService, IServiceRegister
    {
        private VisualElement popupRoot;
        private Label popupTitle;
        private Label popupMessage;
        private Button confirmButton;
        private Button cancelButton;

        // Acciones a ejecutar al confirmar o cancelar
        private Action onConfirmAction;
        private Action onCancelAction;
        private bool m_isEnabled;

        [SerializeField, Min(0f)] private float m_hideDuration = 0.3f;
        private Coroutine m_animation;
        private const string HiddenClass = "hidden";

        protected override void OnEnable()
        {
            base.OnEnable();

            var uiDocument = GetComponent<UIDocument>();
            if (uiDocument == null) return;

            popupRoot = uiDocument.rootVisualElement.Q<VisualElement>("PopupRoot");
            popupTitle = popupRoot.Q<Label>("PopupTitle");
            popupMessage = popupRoot.Q<Label>("PopupMessage");
            confirmButton = popupRoot.Q<Button>("ConfirmButton");
            cancelButton = popupRoot.Q<Button>("CancelButton");

            // Ocultar por defecto
            popupRoot.AddToClassList(HiddenClass);
            popupRoot.style.display = DisplayStyle.None;
            m_isEnabled = false;
        }

        public void Show(string title, string message, Action onConfirm, Action onCancel = null)
        {
            popupTitle.text = title.ToUpper();
            popupMessage.text = message;

            onConfirmAction = onConfirm;
            onCancelAction = onCancel;

            confirmButton.clicked -= OnConfirmClicked; // Limpiar listeners viejos
            cancelButton.clicked -= OnCancelClicked;   // Limpiar listeners viejos

            confirmButton.clicked += OnConfirmClicked;
            cancelButton.clicked += OnCancelClicked;

            m_isEnabled = true;

            // Mostrar el pop-up animado
            PlayAnimation(UIAnimation.Show(popupRoot, (popupRoot, HiddenClass)));
        }

        public void Show(string title, string message, Action onConfirm)
        {
            popupTitle.text = title.ToUpper();
            popupMessage.text = message;

            onConfirmAction = onConfirm;

            confirmButton.clicked -= OnConfirmClicked; // Limpiar listeners viejos
            cancelButton.clicked -= OnCancelClicked;   // Limpiar listeners viejos

            confirmButton.clicked += OnConfirmClicked;
            cancelButton.clicked += OnCancelClicked;

            m_isEnabled = true;

            // Mostrar el pop-up animado
            PlayAnimation(UIAnimation.Show(popupRoot, (popupRoot, HiddenClass)));
        }

        public void Hide()
        {
            if (!m_isEnabled)
                return;

            m_isEnabled = false;

            // Ocultar el pop-up animado
            PlayAnimation(UIAnimation.Hide(popupRoot, m_hideDuration, null, (popupRoot, HiddenClass)));
        }

        private void PlayAnimation(System.Collections.IEnumerator routine)
        {
            if (m_animation != null)
                StopCoroutine(m_animation);

            m_animation = StartCoroutine(routine);
        }

        private void OnConfirmClicked()
        {
            if (!m_isEnabled) return;
            onConfirmAction?.Invoke(); // Ejecutar la acci�n si existe
            Hide();
        }

        private void OnCancelClicked()
        {
            if (!m_isEnabled) return;
            onCancelAction?.Invoke(); // Ejecutar la acci�n si existe
            Hide();
        }

        public override void Register()
        {
            ServiceLocator.Register(this);
        }

        public override void Unregister()
        {
            ServiceLocator.Unregister(this);
        }
    }
}
