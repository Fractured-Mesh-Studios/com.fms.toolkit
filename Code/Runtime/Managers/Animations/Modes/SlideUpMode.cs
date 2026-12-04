using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class SlideUpMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.SlideUp;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            float dir = Direction(forward);
            exit = ViewTrack.Create(Id, Id.Move(0f, -100f * dir));
            enter = ViewTrack.Create(Id.Move(0f, 100f * dir), Id);
        }
    }
}
