using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class CoverMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.Cover;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            exit = ViewTrack.Static;
            enter = ViewTrack.Create(Id.Move(0f, 100f), Id, 0f, 1f, EasingMode.EaseOutCubic);
        }
    }
}
