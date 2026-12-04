namespace UI
{
    [System.Serializable]
    public sealed class NoneMode : ViewAnimationModeBase
    {
        public override ViewAnimationMode Mode => ViewAnimationMode.None;

        //Never played, ViewManagerAnimation reports itself inactive so views switch instantly
        public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
        {
            exit = ViewTrack.Static;
            enter = ViewTrack.Static;
        }
    }
}
