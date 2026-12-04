using UnityEngine;
using UnityEngine.UIElements;
using LoggerEngine;

#if UNITY_2021_1_OR_NEWER
[UxmlElement]
#endif
public partial class BaseWindow : FrameworkElement
{
    private const string CONTENT_CONTAINER = "Content-Area";

#if UNITY_2021_1_OR_NEWER
    [UxmlAttribute("title")]
#endif
    private string m_Title = "Window";
    
#if UNITY_2021_1_OR_NEWER
    [UxmlAttribute("toggle-hotkey")]
#endif
    private KeyCode m_ToggleHotkey = KeyCode.Tab;
    
#if UNITY_2021_1_OR_NEWER
    [UxmlAttribute("resizable")]
#endif
    private bool m_Resizable = true;
    
#if UNITY_2021_1_OR_NEWER
    [UxmlAttribute("width")]
#endif
    private float m_DefaultWidth = 320f;
    
#if UNITY_2021_1_OR_NEWER
    [UxmlAttribute("height")]
#endif
    private float m_DefaultHeight = 240f;
    
#if UNITY_2021_1_OR_NEWER
    [UxmlAttribute("left")]
#endif
    private float m_DefaultLeft = 50f;
    
#if UNITY_2021_1_OR_NEWER
    [UxmlAttribute("top")]
#endif
    private float m_DefaultTop = 50f;

    private Vector2 m_DefaultSize = new Vector2(320, 240);
    private Vector2 m_DefaultPosition = new Vector2(50, 50);
    
#if UNITY_2021_1_OR_NEWER
    [UxmlAttribute("window-icon")]
#endif
    private Texture2D m_IconTexture = null;
    
#if UNITY_2021_1_OR_NEWER
    [UxmlAttribute("snap-to-grid")]
#endif
    private bool m_SnapToGrid = false;
    
#if UNITY_2021_1_OR_NEWER
    [UxmlAttribute("gid-size")]
#endif
    private float m_GridSize = 10f;
    
#if UNITY_2021_1_OR_NEWER
    [UxmlAttribute("close-button-text")]
#endif
    private string m_CloseButtonLabel = "x";

    private VisualElement m_TitleBar;
    private Label m_TitleLabel;
    private VisualElement m_Content;
    private VisualElement m_ResizeHandle;
    private VisualElement m_WindowIcon;
    private bool m_IsClosed;
    private bool m_IsBuilt;

#if !UNITY_2021_1_OR_NEWER
    public new class UxmlFactory : UxmlFactory<BaseWindow, UxmlTraits> { }

    public new class UxmlTraits : VisualElement.UxmlTraits
    {
        private UxmlStringAttributeDescription m_Title = new UxmlStringAttributeDescription { name = "title", defaultValue = "Window" };
        private UxmlBoolAttributeDescription m_Resizable = new UxmlBoolAttributeDescription { name = "resizable", defaultValue = true };
        private UxmlFloatAttributeDescription m_Width = new UxmlFloatAttributeDescription { name = "width", defaultValue = 320f };
        private UxmlFloatAttributeDescription m_Height = new UxmlFloatAttributeDescription { name = "height", defaultValue = 240f };
        private UxmlFloatAttributeDescription m_Left = new UxmlFloatAttributeDescription { name = "left", defaultValue = 50f };
        private UxmlFloatAttributeDescription m_Top = new UxmlFloatAttributeDescription { name = "top", defaultValue = 50f };
        private UxmlEnumAttributeDescription<KeyCode> m_ToggleHotkey = new UxmlEnumAttributeDescription<KeyCode> { name = "toggle-hotkey", defaultValue = KeyCode.Tab };
        private UxmlAssetAttributeDescription<Texture2D> m_WindowIcon = new UxmlAssetAttributeDescription<Texture2D> { name = "window-icon" };
        private UxmlBoolAttributeDescription m_SnapToGrid = new UxmlBoolAttributeDescription { name = "snap-to-grid", defaultValue = false };
        private UxmlFloatAttributeDescription m_GridSize = new UxmlFloatAttributeDescription { name = "grid-size", defaultValue = 10f };
        private UxmlStringAttributeDescription m_CloseButtonLabel = new UxmlStringAttributeDescription { name = "closeButtonText", defaultValue = "X" };

        public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
        {
            base.Init(ve, bag, cc);
            var window = (BaseWindow)ve;
            window.title = m_Title.GetValueFromBag(bag, cc);
            window.resizable = m_Resizable.GetValueFromBag(bag, cc);
            window.defaultSize = new Vector2(m_Width.GetValueFromBag(bag, cc), m_Height.GetValueFromBag(bag, cc));
            window.defaultPosition = new Vector2(m_Left.GetValueFromBag(bag, cc), m_Top.GetValueFromBag(bag, cc));
            window.toggleHotkey = m_ToggleHotkey.GetValueFromBag(bag, cc);
            window.windowIcon = m_WindowIcon.GetValueFromBag(bag, cc);
            window.snapToGrid = m_SnapToGrid.GetValueFromBag(bag, cc);
            window.gridSize = m_GridSize.GetValueFromBag(bag, cc);
            window.closeBtnLabel = m_CloseButtonLabel.GetValueFromBag(bag, cc);
        }
    }
#endif

    public BaseWindow()
    {
        DebugClient.Log("BaseWindow: Constructor called");
        focusable = true;
        
        // Build basic structure immediately so contentContainer is available for UXML
        m_Content = new VisualElement();
        m_Content.style.flexGrow = 1;
        m_Content.name = CONTENT_CONTAINER;
        hierarchy.Add(m_Content);
        
        RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
        RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
        
        AddLogic(new IEnableClass());

#if UNITY_2021_1_OR_NEWER
        SyncAttributesToProperties();
#endif
    }

#if UNITY_2021_1_OR_NEWER
    private void SyncAttributesToProperties()
    {
        m_DefaultSize = new Vector2(m_DefaultWidth, m_DefaultHeight);
        m_DefaultPosition = new Vector2(m_DefaultLeft, m_DefaultTop);
    }
#endif

    ~BaseWindow()
    {
        UnregisterCallback<AttachToPanelEvent>(OnAttachToPanel);
        UnregisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);

        //this.RemoveManipulator(m_save);

        DebugClient.Log("BaseWindow: Destructor called");
    }

    public override VisualElement contentContainer => m_Content;

    public string title
    {
        get => m_Title;
        set
        {
            DebugClient.Log($"BaseWindow: Setting title to '{value}'");
            m_Title = value;
            if (m_TitleLabel != null)
            {
                m_TitleLabel.text = m_Title;
            }
        }
    }

    public bool resizable
    {
        get => m_Resizable;
        set
        {
            DebugClient.Log($"BaseWindow: Setting resizable to {value}");
            m_Resizable = value;
            if (m_ResizeHandle != null)
            {
                m_ResizeHandle.style.display = m_Resizable ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }

    public Vector2 defaultSize
    {
        get => m_DefaultSize;
        set
        {
            DebugClient.Log($"BaseWindow: Setting defaultSize to {value}, m_IsBuilt={m_IsBuilt}");
            m_DefaultSize = value;
            if (m_IsBuilt)
            {
                style.width = m_DefaultSize.x;
                style.height = m_DefaultSize.y;
            }
        }
    }

    public Vector2 defaultPosition
    {
        get => m_DefaultPosition;
        set
        {
            DebugClient.Log($"BaseWindow: Setting defaultPosition to {value}, m_IsBuilt={m_IsBuilt}");
            m_DefaultPosition = value;
            if (m_IsBuilt)
            {
                style.left = m_DefaultPosition.x;
                style.top = m_DefaultPosition.y;
            }
        }
    }

    public KeyCode toggleHotkey
    {
        get => m_ToggleHotkey;
        set
        {
            DebugClient.Log($"BaseWindow: Setting toggleHotkey to {value}");
            m_ToggleHotkey = value;
        }
    }

    public Texture2D windowIcon
    {
        get => m_IconTexture;
        set
        {
            DebugClient.Log($"BaseWindow: Setting windowIcon to {value}");
            m_IconTexture = value;
            if (m_IsBuilt)
            {
                m_WindowIcon = this.Q<VisualElement>("Window-Icon");
                if (m_WindowIcon == null && m_IconTexture != null) 
                {
                    CreateWindowIcon();
                }
                else if (m_WindowIcon != null && m_IconTexture != null)
                {
                    UpdateWindowIcon();
                }
            }
        }
    }

    public bool snapToGrid
    {
        get => m_SnapToGrid;
        set
        {
            DebugClient.Log($"BaseWindow: Setting snapToGrid to {value}");
            m_SnapToGrid = value;
        }
    }

    public float gridSize
    {
        get => m_GridSize;
        set
        {
            DebugClient.Log($"BaseWindow: Setting gridSize to {value}");
            m_GridSize = Mathf.Max(1f, value);
        }
    }

    public string closeBtnLabel
    {
        set
        {
            m_CloseButtonLabel = value;
        }
        get
        {
            return m_CloseButtonLabel;
        }
    }

    public void Toggle()
    {
        DebugClient.Log($"BaseWindow: Toggle called, m_IsClosed={m_IsClosed}");
        if (m_IsClosed)
        {
            Open();
        }
        else
        {
            Close();
        }
    }

    public void Open()
    {
        DebugClient.Log("BaseWindow: Open called");
        m_IsClosed = false;
        style.display = DisplayStyle.Flex;
    }

    public void Close()
    {
        DebugClient.Log("BaseWindow: Close called");
        m_IsClosed = true;
        style.display = DisplayStyle.None;
    }

    private void BuildWindow()
    {
        DebugClient.Log($"BaseWindow: BuildWindow called, m_IsBuilt={m_IsBuilt}");
        
        if (m_IsBuilt)
        {
            DebugClient.Log("BaseWindow: Already built, skipping");
            return;
        }

        m_IsBuilt = true;

        DebugClient.Log($"BaseWindow: Applying styles - position={m_DefaultPosition}, size={m_DefaultSize}");
        style.position = Position.Absolute;
        style.left = m_DefaultPosition.x;
        style.top = m_DefaultPosition.y;
        style.width = m_DefaultSize.x;
        style.height = m_DefaultSize.y;

        AddToClassList("window");

        

        m_TitleBar = this.Q<VisualElement>("Title-Bar");
        m_TitleLabel = this.Q<Label>("Title-Label");

        DebugClient.Log($"BaseWindow: Query results - TitleBar:{m_TitleBar != null}, TitleLabel:{m_TitleLabel != null}, Content:{m_Content != null}");

        if (m_TitleBar == null)
        {
            DebugClient.Log("BaseWindow: Creating TitleBar");
            m_TitleBar = new VisualElement();
            m_TitleBar.name = "Title-Bar";
            hierarchy.Insert(0, m_TitleBar);

            m_TitleBar.AddToClassList("window-titlebar");
        }

        if (m_IconTexture != null)
        {
            m_WindowIcon = this.Q<VisualElement>("Window-Icon");
            if (m_WindowIcon == null)
            {
                CreateWindowIcon();
            }
        }

        if (m_TitleLabel == null)
        {
            DebugClient.Log($"BaseWindow: Creating TitleLabel with text '{m_Title}'");
            m_TitleLabel = new Label(m_Title);
            m_TitleLabel.name = "Title-Label";
            m_TitleBar.Add(m_TitleLabel);

            m_TitleLabel.AddToClassList("window-label__title");
        }
        else
        {
            DebugClient.Log($"BaseWindow: Updating existing TitleLabel to '{m_Title}'");
            m_TitleLabel.text = m_Title;
        }

        var buttons = m_TitleBar.Q<VisualElement>("Buttons-Container");
        if (buttons == null)
        {
            DebugClient.Log("BaseWindow: Creating buttons container");
            buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.name = "Buttons-Container";

            var closeButton = new Button(Close);
            closeButton.name = "CloseButton";
            closeButton.text = m_CloseButtonLabel;
            buttons.Add(closeButton);

            closeButton.AddToClassList("window-button__close");

            m_TitleBar.Add(buttons);
        }

        m_ResizeHandle = this.Q<VisualElement>("Resize-Handle");
        if (m_ResizeHandle == null)
        {
            DebugClient.Log("BaseWindow: Creating ResizeHandle");
            m_ResizeHandle = new VisualElement();
            m_ResizeHandle.style.position = Position.Absolute;
            m_ResizeHandle.style.right = 0;
            m_ResizeHandle.style.bottom = 0;
            //m_ResizeHandle.style.width = 12;
            //m_ResizeHandle.style.height = 12;
            //m_ResizeHandle.style.backgroundColor = new Color(1f, 1f, 1f, 0.1f);
            m_ResizeHandle.style.display = m_Resizable ? DisplayStyle.Flex : DisplayStyle.None;
            m_ResizeHandle.name = "Resize-Handle";
            hierarchy.Add(m_ResizeHandle);

            m_ResizeHandle.AddToClassList("window-resize-handle");
        }
        else
        {
            m_ResizeHandle.style.display = m_Resizable ? DisplayStyle.Flex : DisplayStyle.None;
        }

        m_TitleBar.AddManipulator(new DragWindowManipulator(this, m_SnapToGrid, m_GridSize, ClampToViewport));
        if (m_Resizable)
        {
            m_ResizeHandle.AddManipulator(new ResizeWindowManipulator(this, ClampToViewport));
        }

        RegisterCallback<GeometryChangedEvent>(_ => ClampToViewport());
        DebugClient.Log("BaseWindow: BuildWindow complete");
    }

    private void OnAttachToPanel(AttachToPanelEvent evt)
    {
        DebugClient.Log($"BaseWindow: OnAttachToPanel called, m_IsBuilt={m_IsBuilt}");
        
        if (!m_IsBuilt)
        {
            BuildWindow();
        }

        if (panel?.visualTree != null)
        {
            panel.visualTree.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
        }

        ClampToViewport();
    }

    private void OnDetachFromPanel(DetachFromPanelEvent evt)
    {
        DebugClient.Log("BaseWindow: OnDetachFromPanel called");
        
        if (panel?.visualTree != null)
        {
            panel.visualTree.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
        }
    }

    private void OnKeyDown(KeyDownEvent evt)
    {
        if (m_ToggleHotkey == KeyCode.None)
            return;

        if (evt.keyCode == m_ToggleHotkey)
        {
            DebugClient.Log($"BaseWindow: Hotkey {m_ToggleHotkey} pressed");
            Toggle();
            evt.StopPropagation();
        }
    }

    private void ClampToViewport()
    {
        if (parent == null)
            return;

        float viewportWidth = parent.resolvedStyle.width;
        float viewportHeight = parent.resolvedStyle.height;

        if (viewportWidth <= 0 || viewportHeight <= 0)
            return;

        float width = resolvedStyle.width;
        float height = resolvedStyle.height;

        float left = resolvedStyle.left;
        float top = resolvedStyle.top;

        float clampedLeft = Mathf.Clamp(left, 0, Mathf.Max(0, viewportWidth - width));
        float clampedTop = Mathf.Clamp(top, 0, Mathf.Max(0, viewportHeight - height));

        if (clampedLeft != left || clampedTop != top)
        {
            DebugClient.Log($"BaseWindow: Clamping position from ({left},{top}) to ({clampedLeft},{clampedTop})");
            style.left = clampedLeft;
            style.top = clampedTop;
        }
    }

    private void CreateWindowIcon()
    {
        if (m_WindowIcon != null || m_IconTexture == null)
            return;

        m_WindowIcon = new VisualElement();
        m_WindowIcon.name = "Window-Icon";
        
        m_WindowIcon.AddToClassList("window-icon");

#if UNITY_2023_1_OR_NEWER
        m_WindowIcon.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
#else
        m_WindowIcon.style.unityBackgroundScaleMode = ScaleMode.ScaleToFit;
#endif

        if (m_IconTexture != null)
        {
            m_WindowIcon.style.backgroundImage = new StyleBackground(m_IconTexture);
        }

        if (m_TitleBar != null)
        {
            m_TitleBar.Insert(0, m_WindowIcon);
        }
    }

    private void UpdateWindowIcon()
    {
        if (m_WindowIcon != null && m_IconTexture != null)
        {
            m_WindowIcon.style.backgroundImage = new StyleBackground(m_IconTexture);
        }
    }

    private class DragWindowManipulator : PointerManipulator
    {
        private readonly VisualElement m_TargetWindow;
        private readonly System.Action m_OnRelease;
        private Vector2 m_StartPointer;
        private Vector2 m_StartPosition;
        private bool m_Active;
        private bool m_SnapToGrid;
        private float m_GridSize;

        public DragWindowManipulator(VisualElement targetWindow, System.Action onRelease)
        {
            m_TargetWindow = targetWindow;
            m_OnRelease = onRelease;
            m_SnapToGrid = false;
            m_GridSize = 10f;
        }

        public DragWindowManipulator(VisualElement targetWindow, bool snapToGrid, float gridSize, System.Action onRelease)
        {
            m_TargetWindow = targetWindow;
            m_OnRelease = onRelease;
            m_SnapToGrid = snapToGrid;
            m_GridSize = Mathf.Max(1f, gridSize);
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnPointerDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0)
                return;

            DebugClient.Log("BaseWindow: Drag started");
            m_Active = true;
            m_StartPointer = new Vector2(evt.position.x, evt.position.y);
            m_StartPosition = new Vector2(m_TargetWindow.resolvedStyle.left, m_TargetWindow.resolvedStyle.top);
            target.CapturePointer(evt.pointerId);
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (!m_Active)
                return;

            Vector2 pointer = new Vector2(evt.position.x, evt.position.y);
            Vector2 delta = pointer - m_StartPointer;
            float newLeft = m_StartPosition.x + delta.x;
            float newTop = m_StartPosition.y + delta.y;

            if (m_SnapToGrid)
            {
                newLeft = Mathf.Round(newLeft / m_GridSize) * m_GridSize;
                newTop = Mathf.Round(newTop / m_GridSize) * m_GridSize;
            }

            m_TargetWindow.style.left = newLeft;
            m_TargetWindow.style.top = newTop;
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (!m_Active)
                return;

            DebugClient.Log($"BaseWindow: Drag ended at ({m_TargetWindow.resolvedStyle.left}, {m_TargetWindow.resolvedStyle.top})");
            m_Active = false;
            target.ReleasePointer(evt.pointerId);
            m_OnRelease?.Invoke();
        }
    }

    private class ResizeWindowManipulator : PointerManipulator
    {
        private readonly VisualElement m_TargetWindow;
        private readonly System.Action m_OnRelease;
        private Vector2 m_StartPointer;
        private Vector2 m_StartSize;
        private bool m_Active;

        public ResizeWindowManipulator(VisualElement targetWindow, System.Action onRelease)
        {
            m_TargetWindow = targetWindow;
            m_OnRelease = onRelease;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnPointerDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0)
                return;

            DebugClient.Log("BaseWindow: Resize started");
            m_Active = true;
            m_StartPointer = new Vector2(evt.position.x, evt.position.y);
            m_StartSize = new Vector2(m_TargetWindow.resolvedStyle.width, m_TargetWindow.resolvedStyle.height);
            target.CapturePointer(evt.pointerId);
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (!m_Active)
                return;

            Vector2 currentPointer = new Vector2(evt.position.x, evt.position.y);
            Vector2 deltaWorld = currentPointer - m_StartPointer;

            Scale scale = m_TargetWindow.resolvedStyle.scale;
            float scaleX = Mathf.Max(0.0001f, scale.value.x);
            float scaleY = Mathf.Max(0.0001f, scale.value.y);

            DebugClient.Log($"{scale}");

            float newWidth = Mathf.Max(120, m_StartSize.x + (deltaWorld.x / scaleX));
            float newHeight = Mathf.Max(80, m_StartSize.y + (deltaWorld.y / scaleY));
            m_TargetWindow.style.width = newWidth;
            m_TargetWindow.style.height = newHeight;
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (!m_Active)
                return;

            DebugClient.Log($"BaseWindow: Resize ended at ({m_TargetWindow.resolvedStyle.width}, {m_TargetWindow.resolvedStyle.height})");
            m_Active = false;
            target.ReleasePointer(evt.pointerId);
            m_OnRelease?.Invoke();
        }
    }
}
