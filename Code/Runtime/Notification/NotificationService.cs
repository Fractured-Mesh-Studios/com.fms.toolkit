using CoreEngine;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public class NotificationService : RegisteredService, IServiceRegister
    {
        public VisualTreeAsset template; // Arrastra el UXML aquí
        private VisualElement container;

        public float duration = 1f;

        protected override void OnEnable()
        {
            base.OnEnable();

            var root = GetComponent<UIDocument>().rootVisualElement;

            // Creamos o buscamos el contenedor de notificaciones
            container = root.Q<VisualElement>("NotificationContainer");
            //if (container == null)
            //{
            //    container = new VisualElement();
            //    container.name = "NotificationContainer";
            //    container.AddToClassList("notification-container");
            //    root.Add(container);
            //}
            //else 
            //{
            //    container.AddToClassList("notification-container");
            //}
        }

        // Método principal para llamar desde cualquier lado
        public void ShowNotification(string title, string message, float duration = 3f)
        {
            StartCoroutine(NotificationRoutine(title, message, duration));
        }

        private IEnumerator NotificationRoutine(string title, string message, float duration)
        {
            // 1. Instanciar
            VisualElement toast = template.Instantiate();
            VisualElement item = toast.Q<VisualElement>(null, "notification-item");

            item.Q<Label>("Title").text = title.ToUpper();
            item.Q<Label>("Message").text = message;

            container.Add(item);

            // 2. Esperar un frame y mostrar (para que la animación CSS se active)
            yield return new WaitForEndOfFrame();
            item.RemoveFromClassList("item-hidden");

            // 3. Esperar el tiempo de vida
            yield return new WaitForSeconds(this.duration + duration);

            // 4. Animación de salida
            item.AddToClassList("item-hidden");

            // 5. Esperar a que termine la animación antes de destruir
            yield return new WaitForSeconds(0.5f);
            container.Remove(item);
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