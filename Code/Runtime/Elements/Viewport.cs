using UnityEngine.UIElements;

namespace UI.Elements
{
#if UNITY_2021_1_OR_NEWER
    [UxmlElement]
#endif
    public partial class Viewport : VisualElement
    {
#if !UNITY_2021_1_OR_NEWER
        public new class UxmlFactory : UxmlFactory<Viewport, UxmlTraits> { }

        public new class UxmlTraits : VisualElement.UxmlTraits
        {
            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(ve, bag, cc);
                
                var viewport = ve as Viewport;
                if (viewport != null)
                {
                    viewport.ApplyDefaultProperties();
                }
            }
        }
#endif

        public Viewport()
        {
            ApplyDefaultProperties();
        }

        private void ApplyDefaultProperties()
        {
            // Position Mode: Absolute
            style.position = Position.Absolute;

            // Anchors: Top, Left, Right, Bottom = 0
            style.top = 0;
            style.left = 0;
            style.right = 0;
            style.bottom = 0;

            // Flex: Grow = 1, Shrink = 1, Basis = auto
            style.flexGrow = 1;
            style.flexShrink = 1;
            style.flexBasis = StyleKeyword.Auto;

            // Picking Mode: Ignore (permite que los raycast del mouse pasen a través)
            pickingMode = PickingMode.Ignore;

            // Name
            name = "Viewport";
        }
    }
}

