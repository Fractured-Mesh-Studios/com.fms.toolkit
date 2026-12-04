using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class CardStackMode : ViewAnimationModeBase
    {
        [Tooltip("Scale of the view that stays behind in the stack")]
        [SerializeField, Range(0.5f, 1f)] private float m_backScale = 0.9f;

        [Tooltip("Vertical offset (percent of the view size) of the view behind")]
        [SerializeField, Range(0f, 50f)] private float m_backOffset = 5f;

        [Tooltip("Opacity of the view behind")]
        [SerializeField, Range(0f, 1f)] private float m_backOpacity = 0.5f;

        public override ViewAnimationMode Mode => ViewAnimationMode.CardStack;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            var back = Id.Move(0f, -m_backOffset).Scale(m_backScale).Fade(m_backOpacity);
            var below = Id.Move(0f, 100f);

            if (forward)
            {
                //Current card goes to the back of the stack, new card rises on top
                exit = ViewTrack.Create(Id, back, 0f, 1f, EasingMode.EaseOutCubic);
                enter = ViewTrack.Create(below, Id, 0f, 1f, EasingMode.EaseOutCubic);
            }
            else
            {
                //Top card drops away, previous card comes forward from the stack
                exit = ViewTrack.Create(Id, below, 0f, 1f, EasingMode.EaseInCubic);
                enter = ViewTrack.Create(back, Id, 0f, 1f, EasingMode.EaseOutCubic);
            }
        }
    }
}
