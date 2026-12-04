using System;
using System.Collections.Generic;
using CoreEngine;
using LoggerEngine;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public class ThemeService : RegisteredService
    {
        private const string PREFS_KEY = "UI.Theme";

        [SerializeField] private List<ThemeStyleSheet> m_themes = new List<ThemeStyleSheet>();
        [SerializeField] private List<PanelSettings> m_panelSettings = new List<PanelSettings>();
        [SerializeField] private int m_defaultThemeIndex = 0;
        [SerializeField] private bool m_saveSelection = true;

        public event Action<ThemeStyleSheet> OnThemeChanged;

        public IReadOnlyList<ThemeStyleSheet> Themes => m_themes;
        public int Count => m_themes.Count;
        public int CurrentIndex { get; private set; } = -1;
        public ThemeStyleSheet CurrentTheme => CurrentIndex >= 0 && CurrentIndex < m_themes.Count ? m_themes[CurrentIndex] : null;

        public override void Register()
        {
            ServiceLocator.Register(this);
        }

        public override void Unregister()
        {
            ServiceLocator.Unregister(this);
        }

        private void Start()
        {
            int index = m_saveSelection ? PlayerPrefs.GetInt(PREFS_KEY, m_defaultThemeIndex) : m_defaultThemeIndex;
            SetTheme(index);
        }

        public List<string> GetThemeNames()
        {
            List<string> names = new List<string>(m_themes.Count);
            foreach (ThemeStyleSheet theme in m_themes)
            {
                names.Add(theme != null ? theme.name : string.Empty);
            }
            return names;
        }

        public bool SetTheme(int index)
        {
            if (index < 0 || index >= m_themes.Count || m_themes[index] == null)
            {
                DebugClient.LogError($"Theme index {index} is not valid.");
                return false;
            }

            CurrentIndex = index;
            ThemeStyleSheet theme = m_themes[index];

            foreach (PanelSettings panel in GetTargetPanels())
            {
                if (panel != null)
                {
                    panel.themeStyleSheet = theme;
                }
            }

            if (m_saveSelection)
            {
                PlayerPrefs.SetInt(PREFS_KEY, index);
                PlayerPrefs.Save();
            }

            OnThemeChanged?.Invoke(theme);
            return true;
        }

        public bool SetTheme(string themeName)
        {
            int index = m_themes.FindIndex(t => t != null && string.Equals(t.name, themeName, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                DebugClient.LogError($"Theme '{themeName}' not found.");
                return false;
            }
            return SetTheme(index);
        }

        public void NextTheme()
        {
            if (m_themes.Count == 0) return;
            SetTheme((CurrentIndex + 1) % m_themes.Count);
        }

        public void PreviousTheme()
        {
            if (m_themes.Count == 0) return;
            SetTheme((CurrentIndex - 1 + m_themes.Count) % m_themes.Count);
        }

        private IEnumerable<PanelSettings> GetTargetPanels()
        {
            if (m_panelSettings.Count > 0)
            {
                return m_panelSettings;
            }

            HashSet<PanelSettings> panels = new HashSet<PanelSettings>();
            foreach (UIDocument document in FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                if (document.panelSettings != null)
                {
                    panels.Add(document.panelSettings);
                }
            }
            return panels;
        }
    }
}
