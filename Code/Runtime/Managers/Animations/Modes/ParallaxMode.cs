using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class ParallaxMode : ViewAnimationModeBase
    {
        public enum Axis { Horizontal, Vertical }

        [SerializeField] private Axis m_axis = Axis.Horizontal;

        [Tooltip("Percent of the view size the background view travels while the front view travels 100%")]
        [SerializeField, Range(0f, 100f)] private float m_parallax = 30f;

        [Tooltip("Opacity of the background view at the end of the transition")]
        [SerializeField, Range(0f, 1f)] private float m_dim = 0.6f;

        [Tooltip("Scale of the background view, adds depth (1 = disabled)")]
        [SerializeField, Range(0.5f, 1f)] private float m_depthScale = 0.95f;

        public override ViewAnimationMode Mode => ViewAnimationMode.Parallax;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            float dir = Direction(forward);
            var back = Offset(-m_parallax * dir).Scale(m_depthScale).Fade(m_dim);

            if (forward)
            {
                //New view slides in on top, current view moves slower to the back
                exit = ViewTrack.Create(Id, back, 0f, 1f, EasingMode.EaseOutCubic);
                enter = ViewTrack.Create(Offset(100f), Id, 0f, 1f, EasingMode.EaseOutCubic);
            }
            else
            {
                //Current view slides out on top, previous view comes back from the background
                exit = ViewTrack.Create(Id, Offset(100f), 0f, 1f, EasingMode.EaseOutCubic);
                enter = ViewTrack.Create(Offset(-m_parallax).Scale(m_depthScale).Fade(m_dim), Id, 0f, 1f, EasingMode.EaseOutCubic);
            }
        }

        private ViewPose Offset(float value) => m_axis == Axis.Horizontal ? Id.Move(value, 0f) : Id.Move(0f, value);
    }
}
