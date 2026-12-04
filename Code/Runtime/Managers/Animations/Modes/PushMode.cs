using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class PushMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.Push;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            float dir = Direction(forward);
            exit = ViewTrack.Create(Id, Id.Move(-k_parallax * dir, 0f).Fade(0.4f));
            enter = ViewTrack.Create(Id.Move(100f * dir, 0f), Id);
        }
    }
}
