using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class FlipXMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.FlipX;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            exit = ViewTrack.Create(Id, Id.Scale(0f, 1f), 0f, 0.5f, EasingMode.EaseIn);
            enter = ViewTrack.Create(Id.Scale(0f, 1f), Id, 0.5f, 0.5f, EasingMode.EaseOut);
        }
    }
}
