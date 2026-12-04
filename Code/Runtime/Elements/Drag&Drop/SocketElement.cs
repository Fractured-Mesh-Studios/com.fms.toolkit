using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Elements.DragOperation
{
#if UNITY_2021_1_OR_NEWER
    [UxmlElement]
#endif
    public partial class SocketElement : VisualElement
    {
#if !UNITY_2021_1_OR_NEWER
        public new class UxmlFactory : UxmlFactory<SocketElement, UxmlTraits> { }

        public new class UxmlTraits : VisualElement.UxmlTraits
        {
            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(ve, bag, cc);
            }
        }
#endif

        private int m_id;

        public int id { set => m_id = value; get => m_id; }

        public bool isEmpty 
        { 
            get 
            {
                return this.Q<DragElement>() == null;    
            }
        }

        public bool isSwitchable 
        {
            get { return true; }
        }

        public bool IsCompatibleWith(DragElement draggable)
        {
            return true;
        }

        public SocketElement()
        {

        }

        public DragElement source 
        {           
            get
            {
                return this.Q<DragElement>();
            }
        }

        public void Setup() 
        {
            DragElement drag = source;

            source.style.top = 0;
            source.style.left = 0;
            source.style.width = resolvedStyle.width;
            source.style.height = resolvedStyle.height;

            source.socket = this;
        }
    }

}