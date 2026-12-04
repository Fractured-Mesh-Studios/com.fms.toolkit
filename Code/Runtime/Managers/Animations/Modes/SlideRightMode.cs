using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class SlideRightMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.SlideRight;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            exit = ViewTrack.Create(Id, Id.Move(100f, 0f));
            enter = ViewTrack.Create(Id.Move(-100f, 0f), Id);
        }
    }
}
