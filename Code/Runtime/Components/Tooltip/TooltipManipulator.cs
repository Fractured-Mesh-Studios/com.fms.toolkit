using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public class TooltipManipulator : Manipulator
    {
        // Tooltip data
        private readonly VisualTreeAsset m_asset;
        private readonly Vector2 m_offset;
        private readonly string m_text;

        // Tooltip instance
        private VisualElement m_tooltipInstance;
        private Label m_tooltipLabel;
        private float m_w, m_h;

        // Control de visualización
        private IVisualElementScheduledItem m_scheduledShow;
        private bool m_isMouseOver;
        private Vector2 m_currentMousePosition;
        
        public float delay = 0.3f;

        public TooltipManipulator(string text, VisualTreeAsset asset, Vector2 offset)
        {
            m_text = text;
            m_asset = asset;
            m_offset = offset;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<MouseEnterEvent>(OnMouseEnter);
            target.RegisterCallback<MouseLeaveEvent>(OnMouseLeave);
            target.RegisterCallback<MouseMoveEvent>(OnMouseMove);
            target.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<MouseEnterEvent>(OnMouseEnter);
            target.UnregisterCallback<MouseLeaveEvent>(OnMouseLeave);
            target.UnregisterCallback<MouseMoveEvent>(OnMouseMove);
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);

            CancelAndHide();
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            CancelAndHide();
        }

        private void OnDetachFromPanel(DetachFromPanelEvent evt)
        {
            CancelAndHide();
        }

        private void CancelAndHide()
        {
            m_isMouseOver = false;
            m_scheduledShow?.Pause();
            m_scheduledShow = null;
            HideTooltip();
        }

        private void OnMouseEnter(MouseEnterEvent evt)
        {
            if (string.IsNullOrEmpty(m_text) || m_asset == null || target == null || target.panel == null)
                return;

            m_isMouseOver = true;
            m_currentMousePosition = evt.mousePosition;

            if (m_tooltipInstance != null)
            {
                UpdateTooltipPosition(m_currentMousePosition);
                return;
            }

            m_scheduledShow?.Pause();
            m_scheduledShow = target.schedule.Execute(() =>
            {
                m_scheduledShow = null;

                if (!m_isMouseOver || m_tooltipInstance != null || !IsMouseOverTarget(m_currentMousePosition))
                {
                    return;
                }

                ShowTooltip(m_currentMousePosition);
            }).StartingIn((long)(delay * 1000f));
        }

        private bool IsMouseOverTarget(Vector2 mousePosition)
        {
            if (target == null || target.panel == null)
                return false;

            for (VisualElement e = target; e != null; e = e.parent)
            {
                if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden)
                    return false;
            }

            return target.worldBound.Contains(mousePosition);
        }

        private void ShowTooltip(Vector2 mousePosition)
        {
            if (target?.panel?.visualTree == null)
                return;

            HideTooltip();

            m_tooltipInstance = m_asset.Instantiate();
            m_tooltipInstance.pickingMode = PickingMode.Ignore;
            m_tooltipInstance.style.position = Position.Absolute;
            m_tooltipInstance.name = "Tooltip";
            m_tooltipInstance.style.display = DisplayStyle.Flex;
            m_tooltipInstance.style.visibility = Visibility.Hidden;
            m_tooltipInstance.style.opacity = 0f;
            m_w = 0f;
            m_h = 0f;

            m_tooltipInstance.Query<VisualElement>().ForEach(e =>
            {
                e.pickingMode = PickingMode.Ignore;
                e.tooltip = string.Empty;
            });

            m_tooltipLabel = m_tooltipInstance.Q<Label>();
            if (m_tooltipLabel != null)
            {
                m_tooltipLabel.text = m_text;
            }

            target.panel.visualTree.Add(m_tooltipInstance);
            m_tooltipInstance.RegisterCallback<GeometryChangedEvent>(OnTooltipGeometryChanged);

            m_tooltipInstance.schedule.Execute(() =>
            {
                UpdateTooltipPosition(mousePosition);
            });
        }

        private void OnMouseMove(MouseMoveEvent evt)
        {
            m_currentMousePosition = evt.mousePosition;

            if (m_tooltipInstance != null)
            {
                UpdateTooltipPosition(m_currentMousePosition);
            }
        }

        private void UpdateTooltipPosition(Vector2 mousePosition)
        {
            if (m_tooltipInstance == null || m_tooltipLabel == null || target?.panel?.visualTree == null)
                return;

            float tooltipWidth = m_tooltipLabel.layout.width;
            float tooltipHeight = m_tooltipLabel.layout.height;

            if (!float.IsNaN(tooltipWidth) && tooltipWidth > 0)
            {
                m_w = tooltipWidth;
            }
            if (!float.IsNaN(tooltipHeight) && tooltipHeight > 0)
            {
                m_h = tooltipHeight;
            }

            if (m_w <= 0 || m_h <= 0)
            {
                m_tooltipInstance.style.visibility = Visibility.Hidden;
                m_tooltipInstance.style.opacity = 0f;
                return;
            }

            m_tooltipInstance.style.visibility = Visibility.Visible;
            m_tooltipInstance.style.opacity = 1f;

            float x = mousePosition.x - (m_w / 2) + m_offset.x;
            float y = mousePosition.y - m_h + m_offset.y;

            float panelWidth = target.panel.visualTree.layout.width;
            float panelHeight = target.panel.visualTree.layout.height;

            const float margin = 5f;

            if (x + m_w > panelWidth - margin)
            {
                x = panelWidth - m_w - margin;
            }
            if (x < margin)
            {
                x = margin;
            }

            if (y + m_h > panelHeight - margin)
            {
                y = panelHeight - m_h - margin;
            }
            if (y < margin)
            {
                y = margin;
            }

            m_tooltipInstance.style.left = x;
            m_tooltipInstance.style.top = y;
        }

        private void OnMouseLeave(MouseLeaveEvent evt)
        {
            m_isMouseOver = false;
            m_scheduledShow?.Pause();
            m_scheduledShow = null;

            HideTooltip();
        }

        private void HideTooltip()
        {
            if (m_tooltipInstance == null)
                return;

            m_tooltipInstance.UnregisterCallback<GeometryChangedEvent>(OnTooltipGeometryChanged);
            m_tooltipInstance.style.visibility = Visibility.Hidden;
            m_tooltipInstance.style.opacity = 0f;

            m_tooltipInstance.RemoveFromHierarchy();
            m_tooltipInstance = null;
            m_tooltipLabel = null;
            m_w = 0f;
            m_h = 0f;
        }

        private void OnTooltipGeometryChanged(GeometryChangedEvent evt)
        {
            if (m_tooltipInstance == null || evt.target != m_tooltipInstance)
                return;

            UpdateTooltipPosition(m_currentMousePosition);

            if (m_w > 0f && m_h > 0f)
            {
                m_tooltipInstance.UnregisterCallback<GeometryChangedEvent>(OnTooltipGeometryChanged);
            }
        }
    }
}
