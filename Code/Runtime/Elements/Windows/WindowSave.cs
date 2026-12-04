using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using DataEngine;
using DataEngine.Data;

public class WindowSave : MonoBehaviour
{
    [System.Serializable]
    private struct WindowSaveData
    {
        public string Name;
        public Vector2 Position;
        public Vector2 Size;
        public bool isVisible;
    }

    private List<BaseWindow> m_windows = new List<BaseWindow>();

    private InstanceLoader m_loader = null;

    private void OnEnable()
    {
        m_windows = GetComponent<UIDocument>().rootVisualElement.Query<BaseWindow>().ToList();

        if(m_loader == null) 
        {
            m_loader = new InstanceLoader("ws");
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        m_loader.Load();
        foreach (var win in m_windows) {
            Load(win);
        }
    }

    private void OnDisable()
    {
        foreach (var win in m_windows) {
            Save(win);
        }
        m_loader.Save();
        
    }

    private void Load(BaseWindow window) 
    {
        var data = m_loader[window.name].ToObject<WindowSaveData>();

        window.style.left = data.Position.x;
        window.style.top = data.Position.y;
        window.style.width = data.Size.x;
        window.style.height = data.Size.y;
    }

    private void Save(BaseWindow window) 
    {
        if(window.resolvedStyle.width <= 200 || window.resolvedStyle.height <= 200) 
        {
            return;
        }

        var data = new WindowSaveData()
        {
            Name = window.name,
            Position = new Vector2(window.resolvedStyle.left, window.resolvedStyle.top),
            Size = new Vector2(window.resolvedStyle.width, window.resolvedStyle.height),
            isVisible = window.visible
        };

        if (!m_loader.ContainsKey(window.name))
        {
            m_loader.AddKey(window.name, data);
        }
        else
        {
            m_loader[window.name] = data;
        }

    }
}
