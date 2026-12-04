using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class SharedAxisZMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.SharedAxisZ;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            exit = ViewTrack.Create(Id, Id.Scale(forward ? 1.1f : 0.8f).Fade(0f), 0f, 0.4f);
            enter = ViewTrack.Create(Id.Scale(forward ? 0.8f : 1.1f).Fade(0f), Id, 0.3f, 0.7f);
        }
    }
}
