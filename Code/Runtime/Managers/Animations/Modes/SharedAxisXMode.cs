using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class SharedAxisXMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.SharedAxisX;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            float dir = Direction(forward);
            exit = ViewTrack.Create(Id, Id.Move(-k_axisOffset * dir, 0f).Fade(0f), 0f, 0.4f);
            enter = ViewTrack.Create(Id.Move(k_axisOffset * dir, 0f).Fade(0f), Id, 0.3f, 0.7f);
        }
    }
}
