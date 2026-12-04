using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class FadeMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.Fade;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            exit = ViewTrack.Create(Id, Id.Fade(0f));
            enter = ViewTrack.Create(Id.Fade(0f), Id);
        }
    }
}
