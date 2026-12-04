using CoreEngine;
using LoggerEngine;
using Mirror.BouncyCastle.Asn1.Mozilla;
using System.Collections.Generic;
using UI;
using UnityEngine;
using UnityEngine.UIElements;

#if UNITY_2021_1_OR_NEWER
//[UxmlElement]
#endif
public abstract class FrameworkElement : VisualElement, IFrameworkEnableHandler, IFrameworkDisableHandler, IFrameworkAwakeHandler, IFrameworkStartHandler, IFrameworkUpdateHandler, IFrameworkDestroyHandler
{
#if !UNITY_2021_1_OR_NEWER
    public new class UxmlFactory : UxmlFactory<FrameworkElement> { }
#endif

    private List<object> m_logicList = new List<object>();

    public void AddLogic(object logic)
    {
        m_logicList.Add(logic);
    }

    public void RemoveLogic(object logic) 
    {
        m_logicList.Remove(logic);
    }

    public void Awake()
    {
        DebugClient.Log("Called Awake");

        foreach (var logic in m_logicList)
        {
            if (logic is IFrameworkAwakeHandler awakeHandler)
            {
                awakeHandler.Awake();
            }
        }
    }

    public void Start()
    {
        DebugClient.Log("Called Start");

        foreach (var logic in m_logicList)
        {
            if (logic is IFrameworkStartHandler startHandler)
            {
                startHandler.Start();
            }
        }
    }

    public void Update()
    {
        DebugClient.Log("Called Update");

        foreach (var logic in m_logicList)
        {
            if (logic is IFrameworkUpdateHandler updateHandler)
            {
                updateHandler.Update();
            }
        }
    }

    public void Destroy()
    {
        DebugClient.Log("Called Destroy");

        foreach (var logic in m_logicList)
        {
            if (logic is IFrameworkDestroyHandler destroyHandler)
            {
                destroyHandler.Destroy();
            }
        }
    }

    public void Enable()
    {
        DebugClient.Log("Called Enable");

        foreach (var logic in m_logicList)
        {
            if (logic is IFrameworkEnableHandler enableHandler)
            {
                enableHandler.Enable();
            }
        }
    }

    public void Disable()
    {
        DebugClient.Log("Called Disble");

        foreach (var logic in m_logicList)
        {
            if (logic is IFrameworkDisableHandler disableHandler)
            {
                disableHandler.Disable();
            }
        }
    }
}

public class IEnableClass : IFrameworkEnableHandler, IFrameworkDisableHandler
{
    public void Disable()
    {
        DebugClient.Log("# Disable".Color(Color.green));
    }

    public void Enable()
    {
        DebugClient.Log("# Enable".Color(Color.green));
    }
}