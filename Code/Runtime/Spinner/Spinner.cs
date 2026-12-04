using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public class Spinner : BaseFrameworkComponent, ISwitch
    {
        private VisualElement _spinnerElement;
        private VisualElement _backgroundElement;

        private IVisualElementScheduledItem _rotationTask;
        private float _currentAngle = 0f;

        [Header("Infinite Loop Settings")]
        [Tooltip("How many degrees to rotate per second")]
        public float rotationSpeed = 100f;

        [Tooltip("True for Clockwise, False for Counter-Clockwise")]
        public bool isClockwise = true;

        [Header("Appearance")]
        [Tooltip("Opacity of the background element (0 = transparent, 1 = opaque)")]
        [Range(0f, 1f)]
        public float backgroundOpacity = 0.25f;

        public bool isEnabled => gameObject.activeInHierarchy;

        public override void OnEnableSafe()
        {
            _spinnerElement = GetElement<VisualElement>("Spinner");
            _backgroundElement = GetElement<VisualElement>("Background");

            SetupSpinner();

            SetupBackground();

            Disable();
        }

        public override void OnDisableSafe()
        {
            // Stop the loop when the element is hidden or destroyed
            if (_rotationTask != null)
            {
                _rotationTask.Pause();
            }
        }

        public void Enable()
        {
            root.schedule.Execute(() => root.AddToClassList("spinner-container--visible")).ExecuteLater(10);
            StartCoroutine(SetActive(true, 0.01f));
        }

        public void Disable()
        {
            root.AddToClassList("spinner-container");
            StartCoroutine(SetActive(false, 0.01f));
        }

        private IEnumerator SetActive(bool newActive, float seconds) 
        {
            yield return new WaitForSecondsRealtime(seconds);
            gameObject.SetActive(newActive);
        }

        private void SetupSpinner() 
        {
            if (_spinnerElement == null) return;

            // Ensure the pivot is in the center so it spins in place
            _spinnerElement.style.transformOrigin = new StyleTransformOrigin(
                new TransformOrigin(Length.Percent(50), Length.Percent(50))
            );

            // This creates an infinite loop that runs every frame
            _rotationTask = _spinnerElement.schedule.Execute((TimerState timer) =>
            {
                // Calculate time since last frame in seconds
                float deltaTime = timer.deltaTime / 1000f;

                // Set direction: 1 is clockwise, -1 is counter-clockwise
                float direction = isClockwise ? 1f : -1f;

                // Increment the angle
                _currentAngle += (rotationSpeed * direction) * deltaTime;

                // INFINITE LOOP LOGIC: 
                // The modulo (%) operator keeps the value between 0 and 360
                // preventing float overflow errors after long play sessions.
                _currentAngle %= 360f;

                // Apply the style property
                _spinnerElement.style.rotate = new StyleRotate(new Rotate(Angle.Degrees(_currentAngle)));
            });

            // Tells the scheduler to repeat this task indefinitely
            _rotationTask.Every(1);
        }

        private void SetupBackground() 
        {
            if (_backgroundElement != null)
            {
                _backgroundElement.style.opacity = new StyleFloat(backgroundOpacity);
            }
        }
    }
}