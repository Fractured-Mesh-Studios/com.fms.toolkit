using LoggerEngine;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace UI.Elements.DragOperation 
{
    /// <summary>
    /// DragElement is a custom VisualElement that implements drag-and-drop functionality.
    /// It can be dragged across the UI and dropped onto SocketElement targets.
    /// </summary>
#if UNITY_2021_1_OR_NEWER
    [UxmlElement]
#endif
    public partial class DragElement : VisualElement
    {
        //Current socket target if dropped on one, null if dropped elsewhere
        private SocketElement m_socket;

        public SocketElement socket 
        { 
            get => m_socket; 
            set => m_socket = value;
        }

#if !UNITY_2021_1_OR_NEWER
        // UXML factory for deserialization support
        public new class UxmlFactory : UxmlFactory<DragElement, UxmlTraits> { }

        // UXML traits for custom attributes
        public new class UxmlTraits : VisualElement.UxmlTraits
        {
            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(ve, bag, cc);
            }
        }
#endif

        // Reference to the drag manipulator that handles input events
        private DragManipulator m_drag;
        
        // Optional sprite icon for the drag element
        private Sprite m_icon;

        /// <summary>
        /// Property to get/set the icon sprite of this drag element
        /// </summary>
        public Sprite icon
        {
            set { m_icon = value; }
            get { return m_icon; }
        }


        /// <summary>
        /// Fired when the drag starts (user presses mouse button)
        /// </summary>
        public Action onPressed;

        /// <summary>
        /// Fired when the drag ends. Passes the SocketElement if dropped on one, null if dropped elsewhere
        /// </summary>
        public Action<SocketElement> onReleased;

        /// <summary>
        /// Constructor without icon. Creates the drag manipulator and wires up events
        /// </summary>
        public DragElement()
        {
            m_drag = new DragManipulator(this);

            m_drag.onPressed += OnPressed;
            m_drag.onReleased += OnReleased;

            this.AddManipulator(m_drag);
        }

        /// <summary>
        /// Constructor with icon sprite. Creates the drag manipulator and wires up events
        /// </summary>
        public DragElement(Sprite icon)
        {
            m_drag = new DragManipulator(this);

            m_drag.onPressed += OnPressed;
            m_drag.onReleased += OnReleased;

            m_icon = icon;

            this.AddManipulator(m_drag);
        }

        /// <summary>
        /// Destructor. Unsubscribes from events and removes the manipulator
        /// </summary>
        ~DragElement()
        {
            m_drag.onPressed -= OnPressed;
            m_drag.onReleased -= OnReleased;

            this.RemoveManipulator(m_drag);
        }

        #region Events
        /// <summary>
        /// Invoked when drag starts
        /// </summary>
        private void OnPressed()
        {
            onPressed?.Invoke();
        }

        /// <summary>
        /// Invoked when drag ends
        /// </summary>
        private void OnReleased(SocketElement element)
        {
            onReleased?.Invoke(element);
        }
        #endregion

        /// <summary>
        /// DragManipulator handles all pointer input and drag logic.
        /// It manages the movement of the element and detects drop targets.
        /// </summary>
        private class DragManipulator : PointerManipulator
        {
            // Static counter to track how many drag operations are active simultaneously
            private static int s_activeDrags = 0;

            // Reference to the element being dragged
            private readonly VisualElement m_element;

            // The pointer position when drag started
            private Vector2 m_StartPointer;

            // The world position of the element when drag started (used for calculating delta movement)
            private Vector2 m_DragStartPosition;

            // The parent of the element before drag started (to restore if drag is cancelled)
            private VisualElement m_DragStartParent;

            // Width and height of the element at drag start (to restore if drag is cancelled)
            private float m_DragStartWidth, m_DragStartHeight;

            // Flag to track if a drag operation is currently active
            private bool m_Active;

            // Whether dragging should snap to a grid
            private bool m_SnapToGrid;

            // Size of the grid for snapping (in pixels)
            private float m_GridSize;

            /// <summary>
            /// Fired when drag starts (user presses mouse button down)
            /// </summary>
            public Action onPressed;

            /// <summary>
            /// Fired during drag movement. Passes the current position
            /// </summary>
            public Action<Vector2> onMove;

            /// <summary>
            /// Fired when drag ends. Passes the SocketElement if successful, null if cancelled
            /// </summary>
            public Action<SocketElement> onReleased;

            // Reference to the original parent before reparenting to root
            private VisualElement m_originalParent;

            /// <summary>
            /// Constructor with default grid settings (no snapping)
            /// </summary>
            public DragManipulator(VisualElement target)
            {
                m_element = target;
                m_SnapToGrid = false;
                m_GridSize = 10f;
            }

            /// <summary>
            /// Constructor with custom grid snapping settings
            /// </summary>
            public DragManipulator(VisualElement target, bool snapToGrid, float gridSize)
            {
                m_element = target;
                m_SnapToGrid = snapToGrid;
                m_GridSize = Mathf.Max(1f, gridSize);
            }

            /// <summary>
            /// Register pointer event callbacks on the target element
            /// </summary>
            protected override void RegisterCallbacksOnTarget()
            {
                target.RegisterCallback<PointerDownEvent>(OnPointerDown);
                target.RegisterCallback<PointerMoveEvent>(OnPointerMove);
                target.RegisterCallback<PointerUpEvent>(OnPointerUp);
            }

            /// <summary>
            /// Unregister pointer event callbacks from the target element
            /// </summary>
            protected override void UnregisterCallbacksFromTarget()
            {
                target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
                target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
                target.UnregisterCallback<PointerUpEvent>(OnPointerUp);
            }

            #region Pointer Events
            /// <summary>
            /// Called when the user presses the mouse button down on the element.
            /// Initiates drag operation by capturing the pointer and storing initial state.
            /// </summary>
            private void OnPointerDown(PointerDownEvent evt)
            {
                // Only respond to left mouse button
                if (evt.button != 0)
                    return;

                DebugClient.Log("BaseWindow: Drag started");
                m_Active = true;
                s_activeDrags++;

                if(m_element.resolvedStyle.width <= 0 || m_element.resolvedStyle.height <= 0) 
                {
                    m_element.style.width = m_element.worldBound.width;
                    m_element.style.height = m_element.worldBound.height;

                    DebugClient.LogWarning("DragElement tiene dimensiones no válidas. Asegúrate de que el elemento tenga un tamaño definido.");
                }

                // Store the pointer position at drag start
                m_StartPointer = new Vector2(evt.position.x, evt.position.y);
                
                // Store the world position of the element (used as reference for movement calculation)
                m_DragStartPosition = new Vector2(
                    Mathf.Round(m_element.worldBound.x),
                    Mathf.Round(m_element.worldBound.y)
                );

                // Store the current parent to restore it if drag is cancelled
                m_DragStartParent = m_element.parent;
                
                // Store original dimensions to restore them later
                m_DragStartWidth = m_element.resolvedStyle.width;
                m_DragStartHeight = m_element.resolvedStyle.height;

                // Keep reference to original parent
                m_originalParent = m_element.parent;

                // Reparent to root so element is above everything
                VisualElement root = m_element.panel.visualTree;
                root.Add(m_element);

                // Switch to absolute positioning for world coordinate tracking
                m_element.style.position = Position.Absolute;

                // Bring element to front within its new parent (root)
                m_element.BringToFront();

                // Capture the pointer so we receive all subsequent mouse events
                target.CapturePointer(evt.pointerId);

                // Make element invisible to picking so we can detect what's beneath it
                SetPickingModeRecursive(m_element, PickingMode.Ignore);

                // Fire the pressed event
                onPressed?.Invoke();

                // Initially hide the element (will be shown on first move)
                m_element.style.visibility = Visibility.Hidden;

                // Position the element at the cursor location
                SetToPosition(evt.position);
            }

            /// <summary>
            /// Called when the mouse moves while dragging.
            /// Updates the element position based on the mouse delta.
            /// </summary>
            private void OnPointerMove(PointerMoveEvent evt)
            {
                if (!m_Active)
                    return;

                if(m_element.resolvedStyle.width <= 0 || m_element.resolvedStyle.height <= 0) 
                {
                    m_element.style.width = m_DragStartWidth;
                    m_element.style.height = m_DragStartHeight;
                    DebugClient.LogWarning("DragElement tiene dimensiones no válidas. Asegúrate de que el elemento tenga un tamaño definido.");
                }

                // Calculate new position and fire move event
                var pos = SetToPosition(evt.position);

                onMove?.Invoke(pos);
            }

            /// <summary>
            /// Called when the user releases the mouse button.
            /// Detects if the element was dropped on a valid target and handles reparenting or restoration.
            /// </summary>
            private void OnPointerUp(PointerUpEvent evt)
            {
                if (!m_Active)
                    return;

                // Decrement active drag counter
                s_activeDrags--;

                // Check if there are other drag operations in progress
                bool hasOtherActiveDrag = s_activeDrags > 0;

                // If another drag is active, cancel this one to prevent conflicts
                if (hasOtherActiveDrag)
                {
                    RestoreToDragStart();

                    DebugClient.Log("Drag cancelado: hay otro drag en progreso");

                    SetPickingModeRecursive(m_element, PickingMode.Position);
                    m_Active = false;
                    target.ReleasePointer(evt.pointerId);
                    onReleased?.Invoke(null);
                    return;
                }

                // Use panel.Pick to detect what element is beneath the cursor
                VisualElement socket = m_element.panel.Pick(evt.position);

                // Walk up the hierarchy to find a SocketElement
                while (socket != null)
                {
                    if (socket is SocketElement)
                        break;

                    socket = socket.parent;
                }

                // Ignore if we picked the dragged element itself
                if (socket == m_element)
                {
                    socket = null;
                }

                // Check if we found a valid socket target
                if (socket != null)
                {
                    SocketElement socketElement = socket as SocketElement;
                    DragElement dragElement = m_element as DragElement;
                    SocketElement sourceSocket = dragElement.m_socket;


                    if (!socketElement.IsCompatibleWith(dragElement)) 
                    {
                        DebugClient.Log($"El socket {socketElement.name} isnot compatible whit drag {dragElement.name}");
                        return;
                    }

                    // Check if this socket already contains a DragElement (its Empty)
                    if (!socketElement.isEmpty)
                    {
                        // If the socket is not empty

                        // Check if it's switchable or if the source socket is switchable
                        if (socketElement.isSwitchable || sourceSocket.isSwitchable)
                        {
                            // If the socket is switchable, we can swap the existing element back to the source socket
                            sourceSocket.Add(socketElement.source);

                            // Call Setup to ensure the switched element fills the socket correctly
                            sourceSocket.Setup();

                            // Remove from root and add to socket
                            var originalParent = dragElement.parent;
                            originalParent?.Remove(dragElement);
                            socketElement.Add(dragElement);

                            // Reset position and size to fill the socket
                            socketElement.Setup();

                            DebugClient.Log("Drag Switcher: ");
                            onReleased?.Invoke(socketElement);
                        }
                        else 
                        {
                            // Reject drop if socket is already occupied
                            RestoreToDragStart();

                            DebugClient.Log("Drag cancelado: El socket ya contiene un elemento");
                            DebugClient.Log("El socket ya contiene un elemento. No se puede soltar aquí.");
                            onReleased?.Invoke(null);
                        }
                    }
                    else
                    {
                        // Accept drop and reparent to socket
                        VisualElement originalParent = m_element.parent;
                        
                        // Remove from root and add to socket
                        originalParent?.Remove(m_element);
                        
                        socketElement.Add(m_element);
                        
                        // Reset position and size to fill the socket
                        //m_element.style.left = 0;
                        //m_element.style.top = 0;
                        //m_element.style.width = socket.resolvedStyle.width;
                        //m_element.style.height = socket.resolvedStyle.height;
                        //dragElement.m_socket = socketElement;

                        socketElement.Setup();

                        // Fire release event with the target socket
                        onReleased?.Invoke(socket as SocketElement);
                    }
                }
                else
                {
                    // No valid socket found, restore to original position
                    RestoreToDragStart();

                    onReleased?.Invoke(null);
                }

                // Restore picking mode to normal
                SetPickingModeRecursive(m_element, PickingMode.Position);

                // Clean up drag state
                m_Active = false;
                target.ReleasePointer(evt.pointerId);
            }
            #endregion

            #region Private Helpers
            /// <summary>
            /// Restores the element to its original position and parent.
            /// Called when drag is cancelled or fails validation.
            /// </summary>
            private void RestoreToDragStart()
            {
                // Reparent back to original parent if necessary
                if (m_element.parent != m_DragStartParent)
                {
                    VisualElement currentParent = m_element.parent;
                    currentParent?.Remove(m_element);
                    m_DragStartParent?.Add(m_element);
                }
                else 
                {
                    if (m_originalParent != null) 
                    {
                        // Placeholder for future logic if needed
                    }
                }

                // Reset position and dimensions to original state
                m_element.style.left = 0;
                m_element.style.top = 0;
                m_element.style.width = m_DragStartWidth;
                m_element.style.height = m_DragStartHeight;
            }
            
            /// <summary>
            /// Helper method to set the element position based on a pointer position.
            /// Handles grid snapping if enabled.
            /// </summary>
            private Vector2 SetToPosition(Vector3 pointerPosition)
            {
                // Show element on first move
                m_element.style.visibility = Visibility.Visible;

                // Calculate the delta from the initial pointer position
                Vector2 pointer = new Vector2(pointerPosition.x, pointerPosition.y);
                Vector2 delta = pointer - m_StartPointer;
                
                // Calculate new position by adding delta to start position
                float newLeft = m_DragStartPosition.x + delta.x;
                float newTop = m_DragStartPosition.y + delta.y;

                // Apply grid snapping if enabled
                if (m_SnapToGrid)
                {
                    newLeft = Mathf.Round(newLeft / m_GridSize) * m_GridSize;
                    newTop = Mathf.Round(newTop / m_GridSize) * m_GridSize;
                }

                // Create the final drag position
                Vector2 dragPosition = new Vector2(newLeft, newTop);

                // Apply the new position to the element
                m_element.style.left = newLeft;
                m_element.style.top = newTop;

                return dragPosition;
            }

            /// <summary>
            /// Recursively sets the picking mode for an element and all its children.
            /// Used to make the dragged element invisible to picking so we can detect what's beneath it.
            /// </summary>
            private void SetPickingModeRecursive(VisualElement element, PickingMode mode)
            {
                element.pickingMode = mode;
                foreach (var child in element.Children())
                {
                    SetPickingModeRecursive(child, mode);
                }
            }
            #endregion
        }
    }
}
