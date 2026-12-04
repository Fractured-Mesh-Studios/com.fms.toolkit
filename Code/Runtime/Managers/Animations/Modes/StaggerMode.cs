using UnityEngine.UIElements;
using UnityEngine;


namespace UI
{

    [System.Serializable]
    public sealed class StaggerMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.Stagger;

        [Tooltip("Delay between children (normalized over duration)")]
        [SerializeField, Range(0f, 1f)] private float m_staggerStep = 0.06f;

        public override float StaggerStep => m_staggerStep;

        //The root only fades, children are animated individually by the manager
        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            exit = ViewTrack.Create(Id, Id.Fade(0f), 0f, 0.4f);
            enter = ViewTrack.Static;
        }

        public override bool TryGetStaggerTrack(bool forward, out ViewTrack track)
        {
            track = ViewTrack.Create(Id.Move(0f, forward ? 15f : -15f).Fade(0f), Id, 0.2f, 0.5f, EasingMode.EaseOutCubic);
            return true;
        }
    }
}
