using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class ZoomOutMode : ViewAnimationModeBase
    {
        [Tooltip("Scale the outgoing view shrinks to")]
        [SerializeField, Range(0f, 1f)] private float m_exitScale = 0.5f;

        [Tooltip("Scale the incoming view starts from")]
        [SerializeField, Range(1f, 3f)] private float m_enterScale = 1.5f;

        [Tooltip("Fade the views while zooming")]
        [SerializeField] private bool m_fade = true;

        [Tooltip("Normalized time the incoming view waits before starting (0 = both at once)")]
        [SerializeField, Range(0f, 0.9f)] private float m_enterDelay = 0f;

        [Tooltip("Plays ZoomIn when navigating back so the movement feels reversible")]
        [SerializeField] private bool m_reverseOnBack = false;

        public override ViewAnimationMode Mode => ViewAnimationMode.ZoomOut;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            bool zoomOut = forward || !m_reverseOnBack;
            float exitScale = zoomOut ? m_exitScale : m_enterScale;
            float enterScale = zoomOut ? m_enterScale : m_exitScale;
            float opacity = m_fade ? 0f : 1f;

            exit = ViewTrack.Create(Id, Id.Scale(exitScale).Fade(opacity));
            enter = ViewTrack.Create(Id.Scale(enterScale).Fade(opacity), Id, m_enterDelay, 1f - m_enterDelay);
        }
    }
}
