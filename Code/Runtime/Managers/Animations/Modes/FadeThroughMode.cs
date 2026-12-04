using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class FadeThroughMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.FadeThrough;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            exit = ViewTrack.Create(Id, Id.Fade(0f), 0f, 0.35f, EasingMode.EaseIn);
            enter = ViewTrack.Create(Id.Fade(0f).Scale(0.92f), Id, 0.35f, 0.65f, EasingMode.EaseOut);
        }
    }
}
