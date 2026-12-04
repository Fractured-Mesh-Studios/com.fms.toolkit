using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class SlideAutoMode : ViewAnimationModeBase
    {
        public enum Axis { Horizontal, Vertical }

        [Tooltip("Horizontal: Next slides left, Prev slides right. Vertical: Next slides up, Prev slides down")]
        [SerializeField] private Axis m_axis = Axis.Horizontal;

        public override ViewAnimationMode Mode => ViewAnimationMode.SlideAuto;

        //Next behaves like SlideLeft (or SlideUp) and Prev like SlideRight (or SlideDown)
        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            float dir = Direction(forward);
            exit = ViewTrack.Create(Id, Offset(-100f * dir));
            enter = ViewTrack.Create(Offset(100f * dir), Id);
        }

        private ViewPose Offset(float value) => m_axis == Axis.Horizontal ? Id.Move(value, 0f) : Id.Move(0f, value);
    }
}
