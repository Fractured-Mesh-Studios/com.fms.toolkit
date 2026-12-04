using LoggerEngine;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public struct FakeLoadingMessage 
    {
        public string title;
        public string message;
        public float duration;
    }

    public class FakeLoadingScreen : MonoBehaviour
    {
        private VisualElement progressBarFill;
        private Label percentageText;
        private Label statusText;
        private VisualElement continueText;
        private float loadingDuration;

        [Header("Start Loading")]
        public FakeLoadingMessage[] messages;

        [Header("End Loading")]
        private string endMessage = "[PRESS ANY KEY TO CONTINUE]";
        private Color endMessageColor = Color.white;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;

            // Referencias del UXML anterior
            progressBarFill = root.Q<VisualElement>("ProgressBarFill");
            percentageText = root.Q<Label>("LoadingPercentage");
            statusText = root.Q<Label>("LoadingStatusText");
            continueText = root.Q<Label>("ContinueText");

            StartCoroutine(StartFakeLoading());
        }

        private IEnumerator StartFakeLoading()
        {
            float timer = 0;
            float nextMessageTime = 0;

            loadingDuration = 0;
            foreach (var message in messages) 
            {
                loadingDuration += message.duration;
            }

            while (timer < loadingDuration)
            {
                // 1. Simular carga orgánica con ruido (tirones)
                // Usamos Mathf.SmoothStep para que empiece lento y termine rápido
                timer += Time.deltaTime * Random.Range(0.5f, 1.5f);
                float progress = Mathf.Clamp01(timer / loadingDuration);

                // 2. Actualizar visuales
                UpdateUI(progress);

                // 3. Cambiar mensajes aleatorios cada cierto tiempo
                if (timer >= nextMessageTime)
                {
                    FakeLoadingMessage flm;
                    flm = messages[Random.Range(0, messages.Length)];
                    statusText.text = flm.message;
                    nextMessageTime = timer + flm.duration;
                }

                yield return null;
            }

            // Carga completada
            CompleteLoading();
        }

        private void UpdateUI(float progress)
        {
            // Actualizamos el ancho de la barra
            progressBarFill.style.width = Length.Percent(progress * 100);

            // Actualizamos el texto del porcentaje
            percentageText.text = $"{(int)(progress * 100)}%";

            // Efecto opcional: Cambiamos la intensidad del brillo según el progreso
            progressBarFill.style.opacity = 0.8f + (progress * 0.2f);
        }

        private void CompleteLoading()
        {
            UpdateUI(1f);
            statusText.text = endMessage;
            statusText.style.color = new StyleColor(endMessageColor);

            // Mostramos el "Press any key"
            if (continueText != null)
            {
                continueText.RemoveFromClassList("hidden");
                continueText.style.opacity = 1f;
            }

            DebugClient.Log("Fake loading completed.");
        }
    }
}
