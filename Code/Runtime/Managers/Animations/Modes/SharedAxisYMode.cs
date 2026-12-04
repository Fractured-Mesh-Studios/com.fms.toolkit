using UnityEngine.UIElements;

namespace UI
{
    [System.Serializable]
    public sealed class SharedAxisYMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.SharedAxisY;

        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            float dir = Direction(forward);
            exit = ViewTrack.Create(Id, Id.Move(0f, -k_axisOffset * dir).Fade(0f), 0f, 0.4f);
            enter = ViewTrack.Create(Id.Move(0f, k_axisOffset * dir).Fade(0f), Id, 0.3f, 0.7f);
        }
    }
}
