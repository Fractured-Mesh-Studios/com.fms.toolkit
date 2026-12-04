using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

namespace UI
{
    public interface ISwitch
    {
        bool isEnabled { get; }

        void Enable();
        void Disable();
    }

    public class ViewManager : BaseManager
    {
        private const char Separator = '|';

        private ISwitch current;
        private readonly Stack<ISwitch> history = new Stack<ISwitch>();

        private ISwitch[] siwtchers;

        [Header("Settings")]
        [Tooltip("Set default active object  (Scene Object Requiered)")]    
        [SerializeField] private GameObject m_defaultActive;

        [Tooltip("Save the last opened view on quit and restore it on start")]
        [SerializeField] private bool m_saveLastView = false;
        [SerializeField] private string m_saveKey = "UI.ViewManager.LastView";

        private ViewManagerEvent m_viewManagerEvent;
        private IViewTransition m_transition;

        private void Awake()
        {
            m_viewManagerEvent = GetComponent<ViewManagerEvent>();
            m_transition = GetComponent<IViewTransition>();
        }

        private void Switch(ISwitch from, ISwitch to, bool forward)
        {
            to.Enable();

            if (from == null) return;

            if (m_transition != null && m_transition.isActive)
                m_transition.Play(from, to, forward);
            else
                from.Disable();
        }

        private void Start()
        {
            var inactive = FindObjectsInactive.Include;
            var sortMode = FindObjectsSortMode.None;

            var container = FindObjectsByType<BaseView>(inactive, sortMode);
            siwtchers = container.OfType<ISwitch>().ToArray();
            foreach ( var s in siwtchers)
            {
                if( s.isEnabled )
                    s.Disable();
            }

            history.Clear();

            //Restore Last Navigation (only the top view is enabled, the rest stay in history)
            if (m_saveLastView && TryRestoreHistory())
                return;

            //Set Default Active
            var active = this.m_defaultActive ? this.m_defaultActive.GetComponent<ISwitch>() : null;
            current = active ?? siwtchers.FirstOrDefault();
            current?.Enable();
        }

        private bool TryRestoreHistory()
        {
            if (!PlayerPrefs.HasKey(m_saveKey)) return false;

            var names = PlayerPrefs.GetString(m_saveKey)
                .Split(Separator)
                .Where(n => !string.IsNullOrEmpty(n));

            var path = new List<ISwitch>();
            foreach (var n in names)
            {
                var view = FindByName(n);
                if (view == null) continue;
                if (path.Count > 0 && path[path.Count - 1] == view) continue;
                path.Add(view);
            }

            if (path.Count == 0) return false;

            //Rebuild the stack as if the user had navigated through every view
            for (int i = 0; i < path.Count - 1; i++)
                history.Push(path[i]);

            current = path[path.Count - 1];
            current.Enable();
            return true;
        }

        private ISwitch FindByName(string name)
        {
            return siwtchers.OfType<BaseView>().FirstOrDefault(v => v && v.name == name);
        }

        public void Next(ISwitch switcher)
        {
            if (switcher == null || switcher == current) return;

            var from = current;
            if (from != null) history.Push(from);

            current = switcher;

            Switch(from, switcher, true);

            if (m_viewManagerEvent) m_viewManagerEvent.OnNext.Invoke();
        }

        public void Next(string name)
        {
            foreach (var swticher in siwtchers)
            {
                BaseView behaviour = swticher as BaseView;

                if(!behaviour) continue;

                if (behaviour.name == name)
                {
                    Next(behaviour);
                    return;
                }
            }
        }

        public void Next<Type>() where Type : BaseView
        {
            ISwitch switcher = null;
            Type selected = siwtchers.OfType<Type>().FirstOrDefault();
            if (selected != null) 
            {
                switcher = selected as ISwitch;

                switcher = (switcher != null) ? 
                    switcher : 
                    selected.GetComponent<ISwitch>();
            }

            if (switcher != null)
            {
                Next(switcher);
            }
        }

        private void OnApplicationQuit()
        {
            if (!m_saveLastView) return;

            //Stack enumerates top-first, reverse to store from root to current
            var path = history.Reverse().Append(current)
                .OfType<BaseView>()
                .Where(v => v)
                .Select(v => v.name);

            PlayerPrefs.SetString(m_saveKey, string.Join(Separator.ToString(), path));
            PlayerPrefs.Save();
        }

        public void Prev() 
        {
            if (history.Count == 0) return;

            var previus = history.Pop();

            var from = current;

            current = previus;

            Switch(from, previus, false);

            if (m_viewManagerEvent) m_viewManagerEvent.OnPrev.Invoke();
        }
    }
}
