namespace UI
{
    //Base class for every transition mode. Create a new file inheriting from it and add a value to ViewAnimationMode
    //The library discovers it automatically, no registration needed
    public abstract class ViewAnimationModeBase
    {
        protected const float k_axisOffset = 8f;
        protected const float k_parallax = 30f;

        protected static ViewPose Id => ViewPose.Identity;

        public abstract ViewAnimationMode Mode { get; }

        //Builds the exit (current view) and enter (next view) tracks
        public abstract void Build(bool forward, out ViewTrack exit, out ViewTrack enter);

        //Override to animate the content of the incoming view one child after another
        public virtual bool TryGetStaggerTrack(bool forward, out ViewTrack track)
        {
            track = default;
            return false;
        }

        //Delay between children when TryGetStaggerTrack returns true (normalized over duration)
        public virtual float StaggerStep => 0f;

        protected static float Direction(bool forward) => forward ? 1f : -1f;
    }
}
