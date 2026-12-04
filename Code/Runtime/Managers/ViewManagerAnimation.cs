using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI 
{
    public interface IViewTransition
    {
        bool isActive { get; }

        //The transition is responsible of disabling "from" when it finishes
        void Play(ISwitch from, ISwitch to, bool forward);
    }

    public enum ViewAnimationMode
    {
        SlideAuto,
        SlideLeft,
        SlideRight,
        SlideUp,
        SlideDown,
        Fade,
        FadeThrough,
        SharedAxisX,
        SharedAxisY,
        SharedAxisZ,
        ZoomIn,
        ZoomOut,
        Push,
        Cover,
        Reveal,
        FlipX,
        FlipY,
        Pop,
        Stagger,
        Parallax,
        CardStack,
        ZoomThrough,
        None,
    }

    //Visual state of a view. Translate is expressed in percent of the view size
    public struct ViewPose
    {
        public Vector2 translate;
        public Vector2 scale;
        public float opacity;

        public static ViewPose Identity => new ViewPose { translate = Vector2.zero, scale = Vector2.one, opacity = 1f };

        //Builder methods return a modified copy and never mutate the original pose
        public readonly ViewPose Move(float x, float y) { var p = this; p.translate = new Vector2(x, y); return p; }
        public readonly ViewPose Scale(float s) { var p = this; p.scale = new Vector2(s, s); return p; }
        public readonly ViewPose Scale(float x, float y) { var p = this; p.scale = new Vector2(x, y); return p; }
        public readonly ViewPose Fade(float a) { var p = this; p.opacity = a; return p; }
    }

    //Describes how a single view animates. Delay and duration are normalized (0-1) over the total duration
    public struct ViewTrack
    {
        public ViewPose from;
        public ViewPose to;
        public float delay;
        public float length;
        public EasingMode? easing;

        public static ViewTrack Create(ViewPose from, ViewPose to, float delay = 0f, float length = 1f, EasingMode? easing = null)
            => new ViewTrack { from = from, to = to, delay = delay, length = length, easing = easing };

        public static ViewTrack Static => Create(ViewPose.Identity, ViewPose.Identity);
    }

    public class ViewManagerAnimation : MonoBehaviour, IViewTransition
    {
        [Header("Animation")]
        [SerializeField] private ViewAnimationMode m_mode = ViewAnimationMode.SlideLeft;
        
        [SerializeField, Range(0f,5f)] private float m_duration = 0.35f;
        
        [SerializeField] private EasingMode m_easing = EasingMode.EaseInOut;
        
        [Tooltip("Use unscaled time (works while the game is paused)")]
        [SerializeField] private bool m_unscaledTime = true;
        
        [Tooltip("Settings of the selected mode. Recreated automatically when the mode changes")]
        [SerializeReference] private ViewAnimationModeBase m_settings = new SlideLeftMode();

        [Header("USS")]
        [Tooltip("Class injected in the root of every view while it is animating")]
        [SerializeField] private string m_animatingClass = "view-transition";
        [SerializeField] private string m_enterClass = "view-transition--enter";
        [SerializeField] private string m_exitClass = "view-transition--exit";

        [Header("Debug")]
        [Tooltip("Logs layout/style of both roots on every frame of the transition and a few frames after it")]
        [SerializeField] private bool m_debugLogs = false;
        [SerializeField, Min(0)] private int m_debugFramesAfter = 5;

        private Coroutine m_routine;
        private ISwitch m_pendingFrom;
        private readonly List<VisualElement> m_animated = new List<VisualElement>();
        private readonly List<VisualElement> m_animatedChildren = new List<VisualElement>();

        bool IViewTransition.isActive => isActiveAndEnabled && m_duration > 0f && m_mode != ViewAnimationMode.None;

        private static Dictionary<ViewAnimationMode, System.Type> s_modes;

        //Keeps the serialized settings in sync with the selected mode, only the selected one is serialized
        private ViewAnimationModeBase GetMode()
        {
            if (m_settings == null || m_settings.Mode != m_mode)
                m_settings = CreateMode(m_mode);
            return m_settings;
        }

        private void OnValidate()
        {
            GetMode();
        }

        //Every ViewAnimationModeBase implementation is discovered once by reflection
        private static ViewAnimationModeBase CreateMode(ViewAnimationMode mode)
        {
            if (s_modes == null) DiscoverModes();
            return s_modes.TryGetValue(mode, out var type)
                ? (ViewAnimationModeBase)System.Activator.CreateInstance(type)
                : new SlideLeftMode();
        }

        private static void DiscoverModes()
        {
            s_modes = new Dictionary<ViewAnimationMode, System.Type>();

            foreach (var type in typeof(ViewAnimationModeBase).Assembly.GetTypes())
            {
                if (type.IsAbstract || !typeof(ViewAnimationModeBase).IsAssignableFrom(type)) continue;

                var instance = (ViewAnimationModeBase)System.Activator.CreateInstance(type);
                if (s_modes.ContainsKey(instance.Mode))
                {
                    Debug.LogWarning($"[ViewManagerAnimation] Duplicated mode {instance.Mode} in {type.Name}, ignored");
                    continue;
                }
                s_modes.Add(instance.Mode, type);
            }
        }

        private void OnDisable()
        {
            Complete();
        }

        public void Play(ISwitch from, ISwitch to, bool forward)
        {
            //Finish any running transition instantly so states never overlap
            Complete();

            var fromRoot = GetRoot(from);
            var toRoot = GetRoot(to);

            if (fromRoot == null || toRoot == null)
            {
                from?.Disable();
                return;
            }

            m_pendingFrom = from;
            m_routine = StartCoroutine(Animate(fromRoot, toRoot, forward));
        }

        private IEnumerator Animate(VisualElement fromRoot, VisualElement toRoot, bool forward)
        {
            var mode = GetMode();
            mode.Build(forward, out var exit, out var enter);

            var tracks = new List<(VisualElement element, ViewTrack track)>
            {
                (fromRoot, exit),
                (toRoot, enter),
            };

            if (mode.TryGetStaggerTrack(forward, out var childTrack))
            {
                var container = GetContentContainer(toRoot);
                for (int i = 0; i < container.childCount; i++)
                {
                    var track = childTrack;
                    track.delay += i * mode.StaggerStep;
                    track.length = Mathf.Max(0.01f, Mathf.Min(track.length, 1f - track.delay));
                    track.delay = Mathf.Min(track.delay, 0.99f);
                    tracks.Add((container[i], track));
                }
            }

            Prepare(fromRoot, m_exitClass);
            Prepare(toRoot, m_enterClass);

            if (m_debugLogs)
            {
                Write($"START mode={m_mode} forward={forward} duration={m_duration} samePanel={fromRoot.panel == toRoot.panel} sameParent={fromRoot.parent == toRoot.parent}");
                LogHierarchy("from", fromRoot);
                LogHierarchy("to", toRoot);
            }

            foreach (var (element, track) in tracks)
            {
                if (element != fromRoot && element != toRoot)
                {
                    //Disable USS transitions so they never fight the manual interpolation
                    element.style.transitionDuration = new List<TimeValue> { new TimeValue(0f) };
                    m_animatedChildren.Add(element);
                }
                ApplyPose(element, track.from);
            }

            //Poses are interpolated by hand every frame so the last frame is always exactly the final pose
            float elapsed = 0f;
            while (elapsed < m_duration)
            {
                yield return null;
                elapsed += m_unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

                float progress = Mathf.Clamp01(elapsed / m_duration);
                foreach (var (element, track) in tracks)
                    ApplyPose(element, Evaluate(track, progress));

                if (m_debugLogs)
                {
                    LogState($"f{Time.frameCount} p={progress:F3} from", fromRoot);
                    LogState($"f{Time.frameCount} p={progress:F3} to", toRoot);
                }
            }

            m_routine = null;
            Complete();

            if (m_debugLogs)
                StartCoroutine(LogAfter(toRoot));
        }

        private IEnumerator LogAfter(VisualElement root)
        {
            LogState($"f{Time.frameCount} AFTER CLEANUP (same frame) to", root);
            for (int i = 0; i < m_debugFramesAfter; i++)
            {
                yield return null;
                LogState($"f{Time.frameCount} AFTER +{i + 1} to", root);
            }
            LogHierarchy("to (final)", root);
        }

        //Logs with this as context so LogToFile can intercept them
        private void Write(string line)
        {
            Debug.Log(line, this);
        }

        private void LogState(string tag, VisualElement e)
        {
            var rs = e.resolvedStyle;
            Write($"{tag}: layout={e.layout} worldBound={e.worldBound} " +
                      $"pos={rs.position} w={rs.width} h={rs.height} flexGrow={rs.flexGrow} " +
                      $"scale={rs.scale.value} translate={rs.translate} opacity={rs.opacity:F2} " +
                      $"panelSize={(e.panel != null ? e.panel.visualTree.layout.size.ToString() : "null")} " +
                      $"parentChildren={(e.parent != null ? e.parent.childCount : -1)} display={rs.display}");
        }

        private void LogHierarchy(string tag, VisualElement e)
        {
            var sb = new System.Text.StringBuilder($"{tag} hierarchy (root -> up):\n");
            for (var cur = e; cur != null; cur = cur.parent)
            {
                var rs = cur.resolvedStyle;
                sb.AppendLine($"  {cur.GetType().Name} name='{cur.name}' classes='{string.Join(" ", cur.GetClasses())}' " +
                              $"layout={cur.layout} pos={rs.position} flexGrow={rs.flexGrow} scale={rs.scale.value} children={cur.childCount}");
            }
            if (e.parent != null)
            {
                sb.AppendLine("  siblings:");
                foreach (var s in e.parent.Children())
                    sb.AppendLine($"    {s.GetType().Name} name='{s.name}' layout={s.layout} pos={s.resolvedStyle.position} display={s.resolvedStyle.display}");
            }
            Write(sb.ToString());
        }

        private ViewPose Evaluate(ViewTrack track, float progress)
        {
            float t = track.length > 0f ? Mathf.Clamp01((progress - track.delay) / track.length) : 1f;
            t = ViewEasing.Evaluate(track.easing ?? m_easing, t);

            return new ViewPose
            {
                translate = Vector2.LerpUnclamped(track.from.translate, track.to.translate, t),
                scale = Vector2.LerpUnclamped(track.from.scale, track.to.scale, t),
                opacity = Mathf.LerpUnclamped(track.from.opacity, track.to.opacity, t),
            };
        }

        //Skips single-child wrappers
        private static VisualElement GetContentContainer(VisualElement root)
        {
            var current = root;
            while (current.childCount == 1)
                current = current[0];
            return current;
        }

        private void Complete()
        {
            if (m_routine != null)
            {
                StopCoroutine(m_routine);
                m_routine = null;
            }

            foreach (var element in m_animated)
                Cleanup(element);
            m_animated.Clear();

            foreach (var element in m_animatedChildren)
                ClearStyle(element);
            m_animatedChildren.Clear();

            m_pendingFrom?.Disable();
            m_pendingFrom = null;
        }

        private void Prepare(VisualElement element, string stateClass)
        {
            element.style.transitionDuration = new List<TimeValue> { new TimeValue(0f) };

            //Both documents share the panel layout. Overlap them so they don't split the space while animating
            //(otherwise the incoming view grows suddenly when the outgoing one is disabled)
            element.style.position = Position.Absolute;
            element.style.left = 0f;
            element.style.top = 0f;
            element.style.right = 0f;
            element.style.bottom = 0f;

            AddClass(element, m_animatingClass);
            AddClass(element, stateClass);

            element.pickingMode = PickingMode.Ignore;

            m_animated.Add(element);
        }

        private static void ApplyPose(VisualElement element, ViewPose pose)
        {
            element.style.translate = new Translate(new Length(pose.translate.x, LengthUnit.Percent), new Length(pose.translate.y, LengthUnit.Percent));
            element.style.scale = new Scale(new Vector3(pose.scale.x, pose.scale.y, 1f));
            element.style.opacity = pose.opacity;
        }

        private void Cleanup(VisualElement element)
        {
            if (element == null) return;

            ClearStyle(element);

            element.style.position = StyleKeyword.Null;
            element.style.left = StyleKeyword.Null;
            element.style.top = StyleKeyword.Null;
            element.style.right = StyleKeyword.Null;
            element.style.bottom = StyleKeyword.Null;

            RemoveClass(element, m_animatingClass);
            RemoveClass(element, m_enterClass);
            RemoveClass(element, m_exitClass);

            element.pickingMode = PickingMode.Position;
        }

        private static void ClearStyle(VisualElement element)
        {
            if (element == null) return;

            element.style.transitionProperty = StyleKeyword.Null;
            element.style.transitionDuration = StyleKeyword.Null;
            element.style.transitionTimingFunction = StyleKeyword.Null;
            element.style.transitionDelay = StyleKeyword.Null;
            element.style.translate = StyleKeyword.Null;
            element.style.scale = StyleKeyword.Null;
            element.style.opacity = StyleKeyword.Null;
        }

        private static void AddClass(VisualElement element, string className)
        {
            if (!string.IsNullOrEmpty(className)) element.AddToClassList(className);
        }

        private static void RemoveClass(VisualElement element, string className)
        {
            if (!string.IsNullOrEmpty(className)) element.RemoveFromClassList(className);
        }

        private static VisualElement GetRoot(ISwitch view)
        {
            var behaviour = view as Component;
            if (!behaviour) return null;

            var document = behaviour.GetComponent<UIDocument>();
            return document ? document.rootVisualElement : null;
        }
    }
}
