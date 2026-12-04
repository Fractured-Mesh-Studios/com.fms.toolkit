using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class ZoomThroughMode : ViewAnimationModeBase
    {
        [Tooltip("Scale the outgoing view grows to while fading (going forward)")]
        [SerializeField, Range(1f, 2f)] private float m_outScale = 1.15f;

        [Tooltip("Scale the incoming view starts from (going forward)")]
        [SerializeField, Range(0.5f, 1f)] private float m_inScale = 0.9f;

        public override ViewAnimationMode Mode => ViewAnimationMode.ZoomThrough;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            //Going back reverses the depth so the user feels moving out of the screen
            float outScale = forward ? m_outScale : m_inScale;
            float inScale = forward ? m_inScale : m_outScale;

            exit = ViewTrack.Create(Id, Id.Scale(outScale).Fade(0f), 0f, 0.6f, EasingMode.EaseInCubic);
            enter = ViewTrack.Create(Id.Scale(inScale).Fade(0f), Id, 0.3f, 0.7f, EasingMode.EaseOutCubic);
        }
    }
}
