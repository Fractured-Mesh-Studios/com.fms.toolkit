using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class RevealMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.Reveal;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            exit = ViewTrack.Create(Id, Id.Move(0f, 100f), 0f, 1f, EasingMode.EaseInCubic);
            enter = ViewTrack.Static;
        }
    }
}
