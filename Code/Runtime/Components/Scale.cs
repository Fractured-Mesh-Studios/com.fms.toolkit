using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Components 
{
    public class Scale : BaseFrameworkComponent
    {
        [Range(0.5f, 2f)]public float scale = 1f;

        private Vector3 m_actualScale;
        private Dictionary<VisualElement, TransformOrigin> m_originalTransformOrigins = new Dictionary<VisualElement, TransformOrigin>();
        private List<VisualElement> m_elements = new List<VisualElement>();
        private IVisualElementScheduledItem m_scalePoller;

        public override void OnEnableSafe()
        { 
            m_elements = root.Children().ToList();
            m_originalTransformOrigins.Clear();
            foreach (var element in m_elements)
            {
                m_originalTransformOrigins[element] = element.style.transformOrigin.value;
            }

            root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            m_scalePoller = root.schedule.Execute(ApplyScale).Every(16);
            ApplyScale();
        }

        public override void OnDisableSafe()
        {
            root.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            m_scalePoller?.Pause();
            m_scalePoller = null;
        }

        private void OnGeometryChanged(GeometryChangedEvent evt)
        {
            ApplyScale();
        }

        private void ApplyScale()
        {
            if (m_actualScale == Vector3.one * scale)
                return;

            if (root.panel == null)
                return;

            Vector2 panelCenter = root.panel.visualTree.worldBound.center;

            foreach (var element in m_elements)
            {
                Rect worldBound = element.worldBound;
                Vector2 elementSize = worldBound.size;

                Vector2 localOrigin = element.WorldToLocal(panelCenter);

                float originX = Mathf.Clamp(localOrigin.x, 0, elementSize.x);
                float originY = Mathf.Clamp(localOrigin.y, 0, elementSize.y);

                element.style.transformOrigin = new StyleTransformOrigin(new TransformOrigin(originX, originY));
                element.style.scale = new StyleScale(Vector3.one * scale);
                m_actualScale = Vector3.one * scale;

                if (m_originalTransformOrigins.TryGetValue(element, out var originalOrigin))
                {
                    element.schedule.Execute(() =>
                    {
                        element.style.transformOrigin = new StyleTransformOrigin(originalOrigin);
                    }).StartingIn(1);
                }
            }
        }
    }
}
