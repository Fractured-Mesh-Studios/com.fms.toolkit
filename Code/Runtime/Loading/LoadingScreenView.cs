using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace UI
{
    public class LoadingScreenView : MonoBehaviour
    {
        [SerializeField] private string sceneToLoad = "GameScene"; // Nombre de la escena a cargar
        [SerializeField] private string endLoadingText = "[PRESS ANY KEY TO CONTINUE]";

        private VisualElement root;
        private Label statusText;
        private VisualElement progressBarFill;
        private Label percentageText;
        private VisualElement continueText;

        private VisualElement rootLoading;
        private VisualElement content;


        private float currentProgress = 0f;
        private bool loadComplete = false;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;

            statusText = root.Q<Label>("LoadingStatusText");
            progressBarFill = root.Q<VisualElement>("ProgressBarFill");
            percentageText = root.Q<Label>("LoadingPercentage");
            continueText = root.Q<VisualElement>("ContinueText");

            rootLoading = root.Q<VisualElement>("LoadingRoot");
            content = root.Q<VisualElement>("Content");

            // Ocultar el texto de continuar al inicio
            continueText.AddToClassList("hidden");

            StartCoroutine(LoadAsyncScene());
        }

        private IEnumerator LoadAsyncScene()
        {
            yield return new WaitForSecondsRealtime(0.1f); // Pequeña pausa inicial para que la UI cargue

            string sceneName = Path.GetFileNameWithoutExtension(sceneToLoad);

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            operation.allowSceneActivation = false; // Mantenemos la escena sin activar

            while (!operation.isDone)
            {
                // Simular un progreso más lento o más dinámico para que se vea la animación
                currentProgress = Mathf.Clamp01(operation.progress / 0.9f);
                UpdateLoadingUI(currentProgress);

                if (operation.progress >= 0.9f) // Cuando casi termina
                {
                    statusText.text = endLoadingText;
                    continueText.RemoveFromClassList("hidden");
                    loadComplete = true;



                    if (Input.anyKeyDown)
                    {
                        operation.allowSceneActivation = true; // Activar la escena
                    }
                }
                yield return null;
            }

            content.AddToClassList("fade-out");
            rootLoading.AddToClassList("fade-out");
            yield return new WaitForSecondsRealtime(1.1f);
            gameObject.SetActive(false);
        }

        private void UpdateLoadingUI(float progress)
        {
            // Actualizar barra de progreso
            progressBarFill.style.width = Length.Percent(progress * 100);

            // Actualizar porcentaje
            percentageText.text = $"{Mathf.FloorToInt(progress * 100)}%";
        }
    }
}
