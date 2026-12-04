using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class SlideDownMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.SlideDown;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            float dir = Direction(forward);
            exit = ViewTrack.Create(Id, Id.Move(0f, 100f * dir));
            enter = ViewTrack.Create(Id.Move(0f, -100f * dir), Id);
        }
    }
}
