using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class PopMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.Pop;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            exit = ViewTrack.Create(Id, Id.Scale(0.9f).Fade(0f), 0f, 0.4f);
            enter = ViewTrack.Create(Id.Scale(0.6f).Fade(0f), Id, 0.2f, 0.8f, EasingMode.EaseOutBack);
        }
    }
}
