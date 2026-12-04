# Toolkit Extended (`com.fms.toolkit`)

UI framework for Unity built on top of **UI Toolkit**. It provides view navigation with transitions, modals, global services (popup, notifications, spinner, themes, context menu), custom UXML elements (windows, drag & drop, remote icons) and support components (audio, tooltips, safe area, scale).

- **Package:** `com.fms.toolkit` v1.0.0 (Fractured Mesh Studios)
- **Root namespace:** `UI`
- **Assemblies:** `ToolkitExtended` (runtime) and `ToolkitExtendedEditor` (editor)

---

## Table of contents

1. [Requirements and dependencies](#1-requirements-and-dependencies)
2. [Package structure](#2-package-structure)
3. [Core concepts](#3-core-concepts)
4. [Minimal scene setup](#4-minimal-scene-setup)
5. [View navigation (`ViewManager`)](#5-view-navigation-viewmanager)
6. [View transitions (`ViewManagerAnimation`)](#6-view-transitions-viewmanageranimation)
7. [Modals (`ModalManager` / `BaseModal`)](#7-modals-modalmanager--basemodal)
8. [Services](#8-services)
   - [PopupService](#81-popupservice)
   - [NotificationService](#82-notificationservice)
   - [SpinnerService](#83-spinnerservice--spinner)
   - [ThemeService](#84-themeservice)
9. [Context menu](#9-context-menu)
10. [Custom UXML elements](#10-custom-uxml-elements)
11. [Components](#11-components)
12. [Loading screens](#12-loading-screens)
13. [Safe Area](#13-safe-area)
14. [Attributes and editor tools](#14-attributes-and-editor-tools)
15. [Styles and theme variables](#15-styles-and-theme-variables)
16. [Known limitations](#16-known-limitations)

---

## 1. Requirements and dependencies

| Requirement | Details |
|---|---|
| Unity | `2023.1` or newer (per `package.json`) |
| `com.fms.core` | Provides `CoreEngine.ServiceLocator`, `CoreEngine.RegisteredService` and `LoggerEngine.DebugClient` |
| `com.fms.data` | Provides `DataEngine.InstanceLoader`, used by `WindowSave` |
| UI Toolkit | `UIDocument`, `PanelSettings`, `ThemeStyleSheet` |

Some files also contain `using` directives for `Unity.VisualScripting` (`ViewManager`, `AudioBase`) and `Mirror.BouncyCastle` (`FrameworkElement`); the host project must have those packages available.

Keyboard input (`LoadingScreenView`, `GameController`) uses the `UnityEngine.Input` class (legacy Input Manager).

---

## 2. Package structure

```
com.fms.toolkit/
├─ Code/
│  ├─ Editor/
│  │  ├─ Inspectors/         SafeAreaEditor, ViewManagerAnimationEditor
│  │  └─ PropertyDrawers/    USSClassSelector, VisualSelector
│  └─ Runtime/
│     ├─ Attributes/         USSClassSelectorAttribute, VisualSelectorAttribute
│     ├─ Base/               BaseFrameworkComponent, BaseFrameworkServices, BaseView, BaseModal, UIAnimation, Base.uss
│     ├─ Components/         FrameworkEvent, Child, ChildViewport, Scale, Audio, Tooltip, Dropdown + control USS
│     ├─ ContextMenu/        ContextMenuService, ContextMenuTarget, ContextMenu, ContextManipulator
│     ├─ Elements/           Viewport, FrameworkElement, BaseWindow, WindowSave, DragElement, SocketElement, Icon
│     ├─ Loading/            LoadingScreenView, FakeLoadingScreen, LoadingScreenRotation
│     ├─ Managers/           ViewManager, ViewManagerAnimation, ViewManagerEvent, ModalManager, Animations/
│     ├─ Notification/       NotificationService + UXML/USS
│     ├─ Popup/              PopupService + UXML/USS
│     ├─ SafeArea/           SafeArea
│     ├─ Spinner/            Spinner, SpinnerService + UXML/USS
│     └─ Theme/              ThemeService
└─ Presets/                  FakeLoadingScreen.preset
```

### Namespaces

| Namespace | Contents |
|---|---|
| `UI` | Base classes, managers, services, audio, tooltip, safe area, loading |
| `UI.Components` | `Scale`, `Dropdown`, `ChildViewport` |
| `UI.Elements` | `Viewport` |
| `UI.Elements.DragOperation` | `DragElement`, `SocketElement` |
| `UI.Elements.Icon` | `Icon` |
| `UI.ContextMenu` | `ContextMenuService`, `ContextMenuTarget`, `ContextMenu`, `IContextManipulator` |
| `UI.Editor` | Property drawers |
| *(global)* | `FrameworkElement`, `BaseWindow`, `WindowSave`, `FrameworkLogic` |

---

## 3. Core concepts

### 3.1 `FrameworkEvent` and the "safe" lifecycle

In UI Toolkit, `rootVisualElement` may not be ready during `OnEnable`. `FrameworkEvent` solves this:

- In `OnEnable` it starts a coroutine that waits until `root` exists (and, if there is a `Child` component, until its element exists) and then calls `OnEnableSafe()` on every `IFrameworkEvent` component on the same GameObject.
- It registers `DetachFromPanelEvent` on the root and, when it fires, calls `OnDisableSafe()`.
- It exposes the `OnEnableSafe` and `OnDisableSafe` `UnityEvent`s in the inspector.

In addition, in `Awake` it walks the `UIDocument`s on the GameObject and forwards the Unity lifecycle to any **VisualElement** implementing these interfaces:

| Interface | Method |
|---|---|
| `IFrameworkAwakeHandler` | `Awake()` |
| `IFrameworkStartHandler` | `Start()` |
| `IFrameworkUpdateHandler` | `Update()` |
| `IFrameworkEnableHandler` | `Enable()` |
| `IFrameworkDisableHandler` | `Disable()` |
| `IFrameworkDestroyHandler` | `Destroy()` |

### 3.2 `BaseFrameworkComponent`

Abstract class (`MonoBehaviour`, `IFrameworkEvent`) that almost every component inherits from. It carries `[RequireComponent(typeof(FrameworkEvent))]`.

| Member | Description |
|---|---|
| `document` | `UIDocument` on the same GameObject (virtual, can be overridden) |
| `root` | `document.rootVisualElement` |
| `hierarchy` | `root.hierarchy` |
| `GetElement<T>()` / `GetElement<T>(string name)` | Shortcuts for `root.Q<T>()` with exception logging |
| `OnEnableSafe()` / `OnDisableSafe()` | Abstract. Query elements and register/unregister callbacks here |

### 3.3 `BaseFrameworkServices`

Extends `BaseFrameworkComponent` and gives lazy access to the services through `ServiceLocator`:

- `notification` → `NotificationService`
- `popup` → `PopupService`
- `spinner` → `SpinnerService`

### 3.4 `ISwitch`

Contract for anything that can be shown or hidden:

```csharp
public interface ISwitch
{
	bool isEnabled { get; }
	void Enable();
	void Disable();
}
```

Implemented by `BaseView`, `BaseModal`, `Spinner` and `ContextMenuService`.

### 3.5 `UIAnimation`

Static helper for animating with USS classes:

- `Show(root, params (element, hiddenClass)[])` — sets `display: flex`, waits two frames and removes the "hidden" classes so the transition starts.
- `Hide(root, duration, onHidden, params (element, hiddenClass)[])` — adds the "hidden" classes, waits `duration`, sets `display: none` and invokes `onHidden`.
- `AddClass` / `RemoveClass` — null-tolerant versions.

Both methods are coroutines (`IEnumerator`) and must be started with `StartCoroutine`.

### 3.6 Services and `ServiceLocator`

Services inherit from `CoreEngine.RegisteredService`: they register in `OnEnable` and unregister in `OnDisable`. They are retrieved with:

```csharp
var popup = ServiceLocator.GetService<PopupService>();
```

`GetService` throws `InvalidOperationException` if the service is not registered (for example, if its GameObject is inactive).

---

## 4. Minimal scene setup

Recommended hierarchy:

```
UI                          (ViewManager, ModalManager, [ViewManagerAnimation], [ViewManagerEvent], [SafeArea])
├─ MainMenuView             (UIDocument, FrameworkEvent, MainMenuView : BaseView)
├─ SettingsView             (UIDocument, FrameworkEvent, SettingsView : BaseView)
│  └─ ConfirmModal          (FrameworkEvent, ConfirmModal : BaseModal)
└─ Services
   ├─ Popup                 (UIDocument → Popup.uxml, PopupService)
   ├─ Notifications         (UIDocument → NotificationPanel.uxml, NotificationService)
   ├─ Spinner               (UIDocument → Spinner.uxml, FrameworkEvent, Spinner, SpinnerService)
   ├─ ContextMenu           (UIDocument, ContextMenuService)
   └─ Theme                 (ThemeService)
```

Steps:

1. Create a `PanelSettings` asset and assign a `ThemeStyleSheet` (`.tss`) that defines the [theme variables](#15-styles-and-theme-variables).
2. Create the root GameObject with `ViewManager` (and `ModalManager` if you use modals).
3. For each screen, create a child with a `UIDocument` and a script inheriting from `BaseView`. `FrameworkEvent` is added automatically.
4. Assign the initial view in `ViewManager > Default Active`. If left empty, the first view found is enabled.
5. Add the services you need, each with its own `UIDocument` and UXML.

Views must be **children** of the GameObject holding `ViewManager`/`ModalManager`, because `BaseView` locates them with `GetComponentInParent`.

---

## 5. View navigation (`ViewManager`)

### How it works

- In `Start` it finds every `BaseView` in the scene (including inactive ones), disables them and enables the default view.
- It keeps track of the current view and a history stack.
- `Next(...)` pushes the current view and enables the new one; `Prev()` pops and returns to the previous one.
- If an active `IViewTransition` component (e.g. `ViewManagerAnimation`) is on the same GameObject, disabling the outgoing view is delegated to it; otherwise the view is disabled immediately.

### Inspector

| Field | Description |
|---|---|
| `Default Active` | Scene GameObject holding the initial view |
| `Save Last View` | Saves the navigation path on quit and restores it on start |
| `Save Key` | `PlayerPrefs` key (default `UI.ViewManager.LastView`) |

With `Save Last View`, the list of GameObject names is stored separated by `|`; on restore only the last view is enabled and the rest stay in the history.

### API

| Method | Description |
|---|---|
| `Next<T>() where T : BaseView` | Navigates to the first view of the given type |
| `Next(string name)` | Navigates to the view whose GameObject has that name |
| `Next(ISwitch switcher)` | Navigates to a specific instance |
| `Prev()` | Returns to the previous view (does nothing if the history is empty) |

### Events

Adding `ViewManagerEvent` to the same GameObject exposes the `OnNext` and `OnPrev` `UnityEvent`s.

### View example

```csharp
using UI;
using UnityEngine.UIElements;

public class MainMenuView : BaseView
{
	private Button m_settings;
	private Button m_quit;

	public override void OnEnableSafe()
	{
		m_settings = GetElement<Button>("SettingsButton");
		m_quit = GetElement<Button>("QuitButton");

		m_settings.clicked += OnSettings;
		m_quit.clicked += OnQuit;
	}

	public override void OnDisableSafe()
	{
		m_settings.clicked -= OnSettings;
		m_quit.clicked -= OnQuit;
	}

	private void OnSettings() => controller.Next<SettingsView>();

	private void OnQuit()
	{
		popup.Show("Quit", "Are you sure you want to quit?", UnityEngine.Application.Quit, null);
	}
}
```

`BaseView` provides `controller` (`ViewManager`), `modalController` (`ModalManager`) and the `popup`, `notification` and `spinner` services.

---

## 6. View transitions (`ViewManagerAnimation`)

Optional component placed on the same GameObject as `ViewManager`. It animates the outgoing and incoming views by manually interpolating `translate`, `scale` and `opacity` every frame.

Each view must have its own `UIDocument` on the same GameObject as the `BaseView`; if either root cannot be found, the outgoing view is disabled without animation.

### Inspector

| Field | Default | Description |
|---|---|---|
| `Mode` | `SlideLeft` | Transition type |
| `Duration` | `0.35` | Duration in seconds (0–5). `0` disables the transition |
| `Easing` | `EaseInOut` | Default curve (each mode may enforce its own) |
| `Unscaled Time` | `true` | Works while the game is paused |
| `Settings` | — | Settings of the selected mode, drawn below `Mode` |
| `Animating Class` | `view-transition` | Class added to both roots while animating |
| `Enter Class` / `Exit Class` | `view-transition--enter` / `--exit` | Class of the incoming / outgoing view |
| `Debug Logs` | `false` | Dumps layout and styles every frame |

During the transition both roots are switched to `position: absolute` filling the panel, with `pickingMode = Ignore`; styles are restored when it ends. If a transition is started while another is running, the previous one is completed instantly.

### Available modes

| Mode | Effect | Settings |
|---|---|---|
| `SlideAuto` | Slides according to direction: forward ≠ back | `Axis` (Horizontal / Vertical) |
| `SlideLeft` / `SlideRight` | Fixed horizontal slide | — |
| `SlideUp` / `SlideDown` | Vertical slide, reversed when going back | — |
| `Fade` | Cross-fade | — |
| `FadeThrough` | The outgoing view fades out, then the new one fades in with a slight scale | — |
| `SharedAxisX` / `SharedAxisY` | Short offset (8 %) with fade | — |
| `SharedAxisZ` | Scale with fade | — |
| `ZoomIn` / `ZoomOut` | Zoom on both views | `Exit Scale`, `Enter Scale`, `Fade`, `Enter Delay`, `Reverse On Back` |
| `Push` | The new view pushes the previous one, which moves 30 % and dims | — |
| `Cover` | The new view rises and covers the previous one | — |
| `Reveal` | The current view drops and reveals the next one | — |
| `FlipX` / `FlipY` | Simulated flip by scaling one axis | — |
| `Pop` | The new view appears with a bounce (`EaseOutBack`) | — |
| `Stagger` | Children of the incoming view appear one after another | `Stagger Step` |
| `Parallax` | The background view moves slower | `Axis`, `Parallax`, `Dim`, `Depth Scale` |
| `CardStack` | Card stack: the current view stays behind, the new one rises | `Back Scale`, `Back Offset`, `Back Opacity` |
| `ZoomThrough` | Zoom out followed by zoom in | `Out Scale`, `In Scale` |
| `None` | No animation | — |

### Supporting types

- **`ViewPose`**: visual state (`translate` in % of the view size, `scale`, `opacity`). Chainable methods that return a copy: `Move(x, y)`, `Scale(s)`, `Scale(x, y)`, `Fade(a)`.
- **`ViewTrack`**: animation of a single element (`from`, `to`, `delay`, `length`, `easing`). `delay` and `length` are normalized (0–1) over the total duration. Created with `ViewTrack.Create(...)`; `ViewTrack.Static` does not animate.
- **`ViewEasing.Evaluate(EasingMode, t)`**: evaluates the `EasingMode` curves.

### Creating a custom mode

1. Add a value to the `ViewAnimationMode` enum (in `ViewManagerAnimation.cs`).
2. Create a `[System.Serializable]` class inheriting from `ViewAnimationModeBase`.

No registration is needed: it is discovered through reflection.

```csharp
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
	[System.Serializable]
	public sealed class DiagonalMode : ViewAnimationModeBase
	{
		[SerializeField, Range(0f, 100f)] private float m_distance = 100f;

		public override ViewAnimationMode Mode => ViewAnimationMode.Diagonal;

		public override void Build(bool forward, out ViewTrack exit, out ViewTrack enter)
		{
			float dir = Direction(forward);
			exit = ViewTrack.Create(Id, Id.Move(-m_distance * dir, -m_distance * dir).Fade(0f));
			enter = ViewTrack.Create(Id.Move(m_distance * dir, m_distance * dir).Fade(0f), Id, 0f, 1f, EasingMode.EaseOutCubic);
		}
	}
}
```

To animate the children of the incoming view in a staggered way, override `TryGetStaggerTrack` and `StaggerStep` (see `StaggerMode`).

To replace the transition system entirely, implement `IViewTransition` on a component placed on the same GameObject as `ViewManager`. The implementation is responsible for calling `from.Disable()` when it finishes.

---

## 7. Modals (`ModalManager` / `BaseModal`)

### `ModalManager`

- In `Start` it disables every active `BaseModal` in the scene.
- `Open<T>() where T : BaseModal` — finds the modal by type (including inactive ones) and enables it.
- `Close()` — closes the last opened modal.

It only remembers one modal at a time.

### `BaseModal`

Unlike `BaseView`, it uses the `UIDocument` of a **parent** (`GetComponentInParent`), so the modal lives inside the document of the view that contains it.

It looks inside the root for:

- An element with the `modal-backdrop` class (falls back to the root).
- An element with the `modal-window` class (falls back to the first child of the root).

| Field | Default |
|---|---|
| `Window Anim Class` | `modal-anim` |
| `Window Hidden Class` | `modal-anim--hidden` |
| `Backdrop Anim Class` | `backdrop-fade` |
| `Backdrop Hidden Class` | `backdrop-fade--hidden` |
| `Hide Duration` | `0.3` |

The default classes are defined in `Base/BaseModal.uss`. The fields use `[USSClassSelector]`, so the inspector offers a dropdown with the available classes.

### Example

```xml
<ui:VisualElement class="modal-backdrop" style="position: absolute; left: 0; top: 0; right: 0; bottom: 0; align-items: center; justify-content: center;">
	<ui:VisualElement class="modal-window">
		<ui:Label text="Confirm changes" />
		<ui:Button name="AcceptButton" text="Accept" class="btn-flat btn-accent" />
	</ui:VisualElement>
</ui:VisualElement>
```

```csharp
using UI;
using UnityEngine.UIElements;

public class ConfirmModal : BaseModal
{
	private Button m_accept;

	public override void OnEnableSafe()
	{
		m_accept = GetElement<Button>("AcceptButton");
		m_accept.clicked += Disable;
	}

	public override void OnDisableSafe()
	{
		m_accept.clicked -= Disable;
	}
}
```

From a view:

```csharp
modalController.Open<ConfirmModal>();
modalController.Close();
```

---

## 8. Services

### 8.1 `PopupService`

Confirmation dialog with confirm and cancel buttons.

**Setup**

1. GameObject with a `UIDocument` whose Source Asset is `Popup/Popup.uxml`.
2. Add `PopupService`.

The UXML must contain these names:

| Name | Type |
|---|---|
| `PopupRoot` | `VisualElement` |
| `PopupTitle` | `Label` |
| `PopupMessage` | `Label` |
| `ConfirmButton` | `Button` |
| `CancelButton` | `Button` |

Visibility is driven by the `hidden` class on `PopupRoot`. `Hide Duration` (0.3 s) must be equal to or greater than the transition defined in `Popup.uss`.

**API**

```csharp
void Show(string title, string message, Action onConfirm, Action onCancel = null);
void Show(string title, string message, Action onConfirm);
void Hide();
```

The title is displayed in upper case. Clicking either button runs its action and hides the popup.

**Example**

```csharp
popup.Show(
	"Quit game",
	"Unsaved progress will be lost.",
	() => Application.Quit(),
	() => Debug.Log("Cancelled"));
```

### 8.2 `NotificationService`

Stacked *toast* notifications.

**Setup**

1. GameObject with a `UIDocument` whose Source Asset is `Notification/NotificationPanel.uxml` (or any UXML containing an element named `NotificationContainer`).
2. Add `NotificationService` and assign `Template` = `Notification/Notification.uxml`.

The template must have an element with the `notification-item` class and two `Label`s named `Title` and `Message`. Entry and exit are animated with the `item-hidden` class.

**API**

```csharp
void ShowNotification(string title, string message, float duration = 3f);
```

On-screen time is `duration` (parameter) **plus** the component's `Duration` field (1 s by default). After hiding, the notification is removed 0.5 s later.

**Example**

```csharp
notification.ShowNotification("Saved", "The game was saved successfully.", 2f);
```

### 8.3 `SpinnerService` / `Spinner`

Loading indicator with a dimmed background.

**Setup**

On a single GameObject:

1. `UIDocument` with `Spinner/Spinner.uxml` (must contain the `Spinner` and `Background` elements).
2. `Spinner` (adds `FrameworkEvent`).
3. `SpinnerService`.

| `Spinner` field | Default | Description |
|---|---|---|
| `Rotation Speed` | `100` | Degrees per second |
| `Is Clockwise` | `true` | Rotation direction |
| `Background Opacity` | `0.25` | Background opacity |

**API**

```csharp
spinner.Show();
spinner.Hide();
```

`SpinnerService` locates the `ISwitch` on the same GameObject, so both components must live together. See [known limitations](#16-known-limitations).

### 8.4 `ThemeService`

Switches the `ThemeStyleSheet` of the `PanelSettings` at runtime.

| Field | Description |
|---|---|
| `Themes` | List of available `ThemeStyleSheet`s |
| `Panel Settings` | Affected panels. If empty, those of every active `UIDocument` in the scene are used |
| `Default Theme Index` | Initial theme |
| `Save Selection` | Stores the index in `PlayerPrefs` (key `UI.Theme`) |

**API**

| Member | Description |
|---|---|
| `bool SetTheme(int index)` | Applies the theme by index |
| `bool SetTheme(string themeName)` | Applies the theme by name (case-insensitive) |
| `void NextTheme()` / `void PreviousTheme()` | Cycles through the list |
| `List<string> GetThemeNames()` | Theme names |
| `Themes`, `Count`, `CurrentIndex`, `CurrentTheme` | Current state |
| `event Action<ThemeStyleSheet> OnThemeChanged` | Raised when the theme changes |

**Example**

```csharp
var theme = ServiceLocator.GetService<ThemeService>();

var dropdown = GetElement<DropdownField>("ThemeDropdown");
dropdown.choices = theme.GetThemeNames();
dropdown.index = theme.CurrentIndex;
dropdown.RegisterValueChangedCallback(evt => theme.SetTheme(evt.newValue));
```

---

## 9. Context menu

### Parts

| Type | Role |
|---|---|
| `ContextMenuService` | Service. Listens to clicks on every `UIDocument` and shows the menu |
| `ContextMenuTarget` | UXML element that marks an area as having a context menu |
| `ContextMenu` | UXML element that draws the menu (categories and options) |
| `IContextManipulator` | Contract for a menu option |
| `ContextManipulator` | Ready-to-use implementation with an `OnClick` event |

### How it works

1. When enabled, the service creates a `Viewport` in its `UIDocument`, instantiates the menu UXML and hides it.
2. It registers a `MouseDownEvent` (*trickle down* phase) on the panel of every `UIDocument` in the loaded scenes, and does so again when new scenes are loaded.
3. On each click it walks up the hierarchy from the clicked element looking for a `ContextMenuTarget` whose `filter` matches the mouse button.
4. If found, it places the menu at the cursor position (clamped to the panel bounds), fills it with the target's `context` list and shows it.
5. Clicking outside the menu closes it; clicking inside does not.

### Minimal setup

1. Create a GameObject with a `UIDocument` and `ContextMenuService`.
2. Assign `Asset` = `ContextMenu/Menu/ContextMenu.uxml`.
3. Use a `PanelSettings` with a higher *Sort Order* than the rest on that `UIDocument` so the menu is drawn on top.
4. Disable `Is Debug` to silence the logs.

### Step 1: mark the area in UXML

```xml
<ui:UXML xmlns:ui="UnityEngine.UIElements">
	<UI.ContextMenu.ContextMenuTarget name="ItemSlot" filter="RightMouse" style="width: 64px; height: 64px;">
		<ui:Label text="Sword" />
	</UI.ContextMenu.ContextMenuTarget>
</ui:UXML>
```

`filter` accepts the `UnityEngine.UIElements.MouseButton` values: `LeftMouse`, `RightMouse` (default) or `MiddleMouse`.

### Step 2: add the options from code

```csharp
using CoreEngine;
using UI;
using UI.ContextMenu;
using UnityEngine;
using UnityEngine.UIElements;

public class InventoryView : BaseView
{
	private ContextMenuTarget m_slot;
	private ContextManipulator m_use;
	private ContextManipulator m_drop;
	private ContextManipulator m_inspect;

	public override void OnEnableSafe()
	{
		m_slot = GetElement<ContextMenuTarget>("ItemSlot");

		// ContextManipulator(title, category, priority)
		m_use = new ContextManipulator("Use", "Actions", 0);
		m_drop = new ContextManipulator("Drop", "Actions", 1);
		m_inspect = new ContextManipulator("Inspect", "Information", 2);

		m_use.OnClick.AddListener(OnUse);
		m_drop.OnClick.AddListener(OnDrop);
		m_inspect.OnClick.AddListener(OnInspect);

		// Options are shown in list order.
		// Add options of the same category consecutively so they sit under their header.
		m_slot.context.Add(m_use);
		m_slot.context.Add(m_drop);
		m_slot.context.Add(m_inspect);
	}

	public override void OnDisableSafe()
	{
		m_use.OnClick.RemoveListener(OnUse);
		m_drop.OnClick.RemoveListener(OnDrop);
		m_inspect.OnClick.RemoveListener(OnInspect);

		m_slot?.context.Clear();
	}

	private void OnUse(ClickEvent evt)
	{
		Debug.Log("Use item");
		CloseMenu();
	}

	private void OnDrop(ClickEvent evt)
	{
		Debug.Log("Drop item");
		CloseMenu();
	}

	private void OnInspect(ClickEvent evt)
	{
		notification.ShowNotification("Sword", "Damage 12 · Weight 3");
		CloseMenu();
	}

	// The menu does not close by itself when an option is clicked.
	private void CloseMenu() => ServiceLocator.GetService<ContextMenuService>().Disable();
}
```

### Creating the target from code

```csharp
var target = new ContextMenuTarget { filter = MouseButton.RightMouse };
target.Add(new Label("Right-click here"));
target.context.Add(new ContextManipulator("Copy", "Edit"));
root.Add(target);
```

### Custom option

For options with their own behaviour, implement `IContextManipulator`. The menu creates one `Label` per option, assigns it to `target` and calls `RegisterCallbacksOnTarget()`.

```csharp
using UI.ContextMenu;
using UnityEngine.UIElements;

public class DeleteOption : IContextManipulator
{
	public string title => "Delete";
	public string category => "Danger";
	public int priority => 100;
	public VisualElement target { get; set; }

	public void RegisterCallbacksOnTarget()
	{
		target.AddToClassList("context-item--danger");
		target.RegisterCallback<ClickEvent>(OnClick);
	}

	public void UnregisterCallbacksFromTarget()
	{
		target.UnregisterCallback<ClickEvent>(OnClick);
	}

	public void OnGeometryChangedFromTarget(GeometryChangedEvent evt) { }

	private void OnClick(ClickEvent evt)
	{
		// Delete logic
		evt.StopPropagation();
	}
}
```

### Menu USS classes (`ContextMenu.uss`)

| Class | Usage |
|---|---|
| `context-menu` / `context-menu--visible` | Container and visible state (animated opacity and scale) |
| `context-item` | Each option |
| `section-header`, `section-label`, `section-line` | Category header |
| `context-separator` | Separator |

---

## 10. Custom UXML elements

### 10.1 `Viewport` (`UI.Elements`)

Full-screen layer: `position: absolute`, anchors at 0, `flex-grow: 1` and `pickingMode = Ignore`. Used as a container for overlays (context menu, injected children). Its default name is `Viewport`.

### 10.2 `BaseWindow` (global namespace)

Draggable, resizable floating window. When attached to the panel it builds, if missing, the title bar (`Title-Bar`), the label (`Title-Label`), the close button (`CloseButton` inside `Buttons-Container`) and the resize handle (`Resize-Handle`). Content declared in UXML goes into `Content-Area`.

| UXML attribute | C# property | Default | Description |
|---|---|---|---|
| `title` | `title` | `Window` | Title bar text |
| `toggle-hotkey` | `toggleHotkey` | `Tab` | Key that opens/closes. `None` disables it |
| `resizable` | `resizable` | `true` | Shows the resize handle |
| `width` / `height` | `defaultSize` | `320` / `240` | Initial size |
| `left` / `top` | `defaultPosition` | `50` / `50` | Initial position |
| `window-icon` | `windowIcon` | — | Icon `Texture2D` |
| `snap-to-grid` | `snapToGrid` | `false` | Snaps dragging to a grid |
| `gid-size` | `gridSize` | `10` | Grid size (the attribute is spelled this way in the code) |
| `close-button-text` | `closeBtnLabel` | `x` | Close button text |

Methods: `Open()`, `Close()`, `Toggle()`.

The window is kept within the bounds of its parent. The minimum size when resizing is 120 × 80. USS classes (`Window.uss`): `window`, `window-titlebar`, `window-label__title`, `window-button__close`, `window-resize-handle`, `window-icon`.

```xml
<BaseWindow name="InventoryWindow" title="Inventory" toggle-hotkey="I" width="400" height="300">
	<ui:Label text="Content" />
</BaseWindow>
```

#### `WindowSave`

`MonoBehaviour` added next to the `UIDocument`. It saves the position and size of every `BaseWindow` when disabled and restores them in `Start`, using `DataEngine.InstanceLoader` with the `ws` key. Each window is identified by its `name`, which must be unique. Windows smaller than 200 px in width or height are not saved.

### 10.3 `DragElement` and `SocketElement` (`UI.Elements.DragOperation`)

Slot-based drag and drop system.

- **`SocketElement`**: slot that can hold a `DragElement`.
  - `isEmpty`, `source` (the contained `DragElement`), `id`.
  - `Setup()` fits the contained element to the slot size and assigns its `socket`.
  - `IsCompatibleWith(DragElement)` and `isSwitchable` always return `true` in the current version.
- **`DragElement`**: element draggable with the left button.
  - `icon` (`Sprite`), `socket` (current slot).
  - `Action onPressed` — when the drag starts.
  - `Action<SocketElement> onReleased` — on release; receives the target slot or `null` if cancelled.

Drop behaviour:

| Situation | Result |
|---|---|
| Over an empty slot | The element moves to that slot |
| Over an occupied slot | The two elements swap slots |
| Outside any slot | It returns to its original position |

While dragging, the element is moved to the root level of the panel so it stays on top of everything.

```xml
<UI.Elements.DragOperation.SocketElement name="Slot0" style="width: 64px; height: 64px;">
	<UI.Elements.DragOperation.DragElement name="Item" style="flex-grow: 1;" />
</UI.Elements.DragOperation.SocketElement>
<UI.Elements.DragOperation.SocketElement name="Slot1" style="width: 64px; height: 64px;" />
```

```csharp
using UI.Elements.DragOperation;

root.Query<SocketElement>().ForEach(socket =>
{
	if (!socket.isEmpty) socket.Setup();
});

var item = root.Q<DragElement>("Item");
item.onReleased += socket =>
{
	if (socket != null) Debug.Log($"Dropped on {socket.name}");
};
```

Call `Setup()` on occupied slots at startup so each `DragElement` knows its source slot (required for swapping).

### 10.4 `Icon` (`UI.Elements.Icon`)

Element that displays an image loaded from a remote URL or a *data URI* (`data:image/...;base64,...`).

| UXML attribute | C# property | Default | Description |
|---|---|---|---|
| `url` | — | — | Initial URL or data URI |
| `size` | `size` | `64` | Width and height in pixels |
| `filter-mode` | `filterMode` | `Bilinear` | Texture filter |
| `convert-white` | `convertWhite` | `false` | Paints every pixel white while keeping alpha (useful for tinting icons) |

| Method | Description |
|---|---|
| `LoadIconFromUrl(string)` | Loads the image. Ignored if it is the same URL |
| `static ClearCache()` | Clears the in-memory and on-disk cache |

Cache: downloads are shared in memory per URL and stored in `Application.temporaryCachePath/IconCache`. They are revalidated with `ETag` (`If-None-Match`); when offline, the on-disk copy is used. The texture is destroyed when the element is removed from the panel.

```csharp
using UI.Elements.Icon;

var icon = new Icon { size = 48, convertWhite = true };
icon.LoadIconFromUrl("https://example.com/icons/sword.png");
root.Add(icon);
```

### 10.5 `FrameworkElement` (global namespace)

Abstract class for `VisualElement`s with a lifecycle. It implements every `IFramework*Handler` interface, so `FrameworkEvent` forwards `Awake`, `Start`, `Update`, `Enable`, `Disable` and `Destroy` to it. Behaviour can be composed with `AddLogic(object)` / `RemoveLogic(object)`: each logic object receives the calls of the interfaces it implements.

```csharp
public class BlinkLogic : UI.IFrameworkUpdateHandler
{
	public void Update() { /* runs every frame */ }
}

// Inside an element inheriting from FrameworkElement:
AddLogic(new BlinkLogic());
```

The GameObject holding the `UIDocument` must have `FrameworkEvent`.

---

## 11. Components

### 11.1 `Child` (`UI`)

Injects a UXML into an element of a **parent** `UIDocument`, allowing a UI to be composed from several GameObjects.

| Field | Description |
|---|---|
| `Parent Name` | Name of the container element. Uses `[VisualSelector]` (tree picker) |
| `Source Asset` | `VisualTreeAsset` to instantiate |

In `OnEnable` it instantiates the UXML and adds it to the container; in `OnDisable` it removes it. If no element with that name exists, it creates a `Viewport` with that name in the root. The instance is available through `element`.

### 11.2 `ChildViewport` (`UI.Components`)

Creates a `Viewport` in the root of the `UIDocument` (its own or a parent's) in `Start`.

- Methods: `CreateViewportIfNeeded()`, `RemoveViewport()`, `RecreateViewport()`, `GetViewport()`.
- Events: `onViewportCreated`, `onViewportDeleted`.
- The inspector includes buttons to create, remove and recreate.

### 11.3 `Scale` (`UI.Components`)

Scales the direct children of the root using the panel centre as origin. `scale` field (0.5–2). Useful as a UI size setting.

### 11.4 Audio (`UI`)

These use an `AudioSource` on the root object of the hierarchy (`transform.root`); one is created if missing.

**`AudioButton`** — applies to every `Button` in the `UIDocument`:

| Group | Fields |
|---|---|
| Click | `Click`, `Click Pitch` |
| Press / Release | `Press`, `Press Pitch`, `Release`, `Release Pitch` |
| Hover | `Lock Time` (debounce, 0.05 s), `Enter`, `Enter Pitch`, `Exit`, `Exit Pitch` |

**`AudioToggle`** — applies to every `Toggle`: clip, pitch and volume for the on and off states.

Both register the controls that exist in `OnEnableSafe`; controls created later get no sound.

### 11.5 `Tooltip` (`UI`)

Shows a tooltip on every element of the `UIDocument` that has the `tooltip` attribute.

| Field | Default | Description |
|---|---|---|
| `Asset` | — | Tooltip UXML (`Components/Tooltip/Tooltip.uxml`). Must contain a `Label` |
| `Offset` | `(0, -20)` | Offset from the cursor |
| `Delay` | `0.3` | Seconds to wait before showing |

```xml
<ui:Button text="Save" tooltip="Saves the current game" />
```

The tooltip follows the cursor, stays inside the panel with a 5 px margin and hides on press or when leaving the element. To use it on elements created from code:

```csharp
element.AddManipulator(new TooltipManipulator("Text", tooltipAsset, new Vector2(0, -20)));
```

### 11.6 `Dropdown` (`UI.Components`)

Registers clicks on the `DropdownField`s of the document. In the current version it only writes a log; it is an extension point.

### 11.7 Control style sheets

`Components/` contains USS files to style the standard controls: `Dropdown.uss`, `Foldout.uss`, `InputField.uss`, `ProgressBar.uss`, `RadioButton.uss`, `Slider.uss`, `Scroll.uss`, `ToggleBase.uss`, `ToggleBasic.uss`, `ToggleRect.uss`, `ToggleRound.uss`, `Tooltip.uss` and `Background.uss`.

---

## 12. Loading screens

Both use `Loading/LoadingScreen.uxml`, which contains the `LoadingStatusText`, `ProgressBarFill`, `LoadingPercentage`, `ContinueText`, `LoadingRoot` and `Content` elements.

### `LoadingScreenView`

Real asynchronous scene loading.

| Field | Description |
|---|---|
| `Scene To Load` | Scene name or path (the name without extension is used) |
| `End Loading Text` | Text shown when loading finishes |

Flow: loads with `allowSceneActivation = false`, updates the bar and percentage, and on reaching 90 % shows `ContinueText` and waits for any key to activate the scene. It then applies the `fade-out` class and deactivates the GameObject.

### `FakeLoadingScreen`

Simulated loading, for demos or testing. `Messages` field: list of `FakeLoadingMessage` (`title`, `message`, `duration`). The total duration is the sum of the durations; messages are shown in random order. Includes the `Presets/FakeLoadingScreen.preset` preset.

### `LoadingScreenRotation`

Rotates a 3D object on all three axes (`upSpeed`, `rightSpeed`, `forwardSpeed`). Intended for the object rendered into `LoadingObjectRT.renderTexture` and shown on the loading screen.

---

## 13. Safe Area

`SafeArea` applies margins to the root of the `UIDocument`s to respect `Screen.safeArea` (notches, rounded corners).

- Only **one per scene** is allowed; a second component removes itself and logs an error.
- It affects root `UIDocument`s (those nested in another document are skipped).
- It recalculates the margins every `LateUpdate` and clears them when disabled.
- The inspector lists the affected documents, with a search field and a checkbox to exclude each one.

| Method | Description |
|---|---|
| `Refresh()` | Searches for documents again. Call it after creating a `UIDocument` at runtime |
| `SetExcluded(UIDocument, bool)` | Excludes or includes a document |
| `IsExcluded(UIDocument)` | Returns whether it is excluded |

---

## 14. Attributes and editor tools

| Attribute | Usage | Inspector effect |
|---|---|---|
| `[USSClassSelector]` | `string` fields | Dropdown with the USS classes used by the UXML of the nearest `UIDocument` (or all classes in the project if there is none), with a free-text option and a refresh button |
| `[VisualSelector]` | `string` fields | Tree picker with the element names of the parent `UIDocument`; can be toggled to free text |

```csharp
[SerializeField, USSClassSelector] private string m_hiddenClass = "hidden";
[SerializeField, VisualSelector] private string m_containerName;
```

Custom inspectors: `SafeAreaEditor` and `ViewManagerAnimationEditor`.

---

## 15. Styles and theme variables

The package USS files depend on variables that must be defined by the `ThemeStyleSheet` (`.tss`) assigned to the `PanelSettings`:

| Variable | Usage |
|---|---|
| `--color-bg-main` | Main background (popup, notification, context menu) |
| `--color-bg-panel` | Panel background |
| `--color-bg-header` | Header and field background |
| `--color-accent` | Accent colour |
| `--color-accent-hover` | Accent on *hover* |
| `--color-text-main` | Main text |
| `--color-text-dim` | Secondary text |
| `--color-text-dark` | Text on light backgrounds |
| `--border-subtle` | Subtle borders |
| `--border-strong` | Strong borders |

Theme example:

```css
@import url("unity-theme://default");

:root {
	--color-bg-main: rgb(12, 14, 20);
	--color-bg-panel: rgba(255, 255, 255, 0.035);
	--color-bg-header: rgba(255, 255, 255, 0.07);
	--color-accent: rgb(96, 165, 250);
	--color-accent-hover: rgb(167, 210, 255);
	--color-text-main: rgb(245, 247, 255);
	--color-text-dim: rgb(150, 160, 180);
	--color-text-dark: rgb(15, 18, 25);
	--border-subtle: rgba(255, 255, 255, 0.08);
	--border-strong: rgba(96, 165, 250, 0.35);
}
```

Utility classes in `Base/Base.uss`:

| Class | Usage |
|---|---|
| `btn-flat` | Base flat button |
| `btn-accent` | Accent-coloured button |
| `btn-outline` | Button with border and transparent background |
| `btn-text` | Centred text |
| `input-flat` | `TextField` |
| `enum-flat` | `EnumField` |
| `integer-flat` | `IntegerField` |

---

## 16. Known limitations

Observations taken from reading the code, not verified at runtime:

- **Spinner**: `Spinner.Disable()` deactivates its GameObject. Since `SpinnerService` is on the same GameObject, it unregisters from `ServiceLocator` when hidden, and `Spinner.Enable()` tries to start a coroutine on an inactive GameObject. Showing the spinner after it has been hidden may fail.
- **Context menu**: it does not close when an option is clicked; `ContextMenuService.Disable()` must be called from the handler. The `priority` field does not change the visible order, which is given by the order of the `context` list.
- **PopupService**: the `Show(title, message, onConfirm)` overload does not reset the cancel action from a previous call. Passing `null` explicitly as the fourth argument avoids this.
- **BaseWindow**: the grid UXML attribute is `gid-size` (not `grid-size`).
- **ModalManager**: it only remembers the last opened modal; `Open<T>()` fails if no modal of that type exists in the scene.
- **ViewManager**: `Next(string)` and last-view saving identify views by GameObject name, which must be unique.
- **AudioButton / AudioToggle / Tooltip**: they only affect elements that exist when `OnEnableSafe` runs.
- **SocketElement**: `IsCompatibleWith` and `isSwitchable` are not configurable yet.
- **Dropdown**: no functionality beyond the log.
- **GameController**: sample script (Space shows a notification, P opens a popup); not needed in production.
