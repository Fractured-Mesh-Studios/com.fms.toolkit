using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public static class UIAnimation
    {
        public static IEnumerator Show(VisualElement root, params (VisualElement element, string hiddenClass)[] targets)
        {
            // 1. Aseguramos que sea visible primero
            root.style.display = DisplayStyle.Flex;

            // 2. Esperamos a que Unity calcule el layout/estilos iniciales
            yield return null;
            yield return null;

            // 3. Quitamos las clases ocultas para que empiece la animación
            foreach (var target in targets)
                RemoveClass(target.element, target.hiddenClass);
        }

        public static IEnumerator Hide(VisualElement root, float duration, Action onHidden, params (VisualElement element, string hiddenClass)[] targets)
        {
            // 1. Añadimos las clases de animación de salida
            foreach (var target in targets)
                AddClass(target.element, target.hiddenClass);

            // 2. Esperamos a que la animación termine
            yield return new WaitForSeconds(duration);

            // 3. Finalmente lo ocultamos del flujo de UI
            root.style.display = DisplayStyle.None;

            onHidden?.Invoke();
        }

        public static void AddClass(VisualElement element, string className)
        {
            if (element != null && !string.IsNullOrEmpty(className))
                element.AddToClassList(className);
        }

        public static void RemoveClass(VisualElement element, string className)
        {
            if (element != null && !string.IsNullOrEmpty(className))
                element.RemoveFromClassList(className);
        }
    }
}
