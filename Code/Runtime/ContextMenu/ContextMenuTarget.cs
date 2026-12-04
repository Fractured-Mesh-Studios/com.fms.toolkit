using CoreEngine;
using LoggerEngine;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.ContextMenu
{
    public class ContextMenuTarget : VisualElement
    {
        #region Service
        private ContextMenuService m_service;

        protected ContextMenuService service
        {
            get
            {
                if (m_service == null)
                {
                    m_service = ServiceLocator.GetService<ContextMenuService>();
                }
                return m_service;
            }
        }
        #endregion

        #region Factory
        public new class UxmlFactory : UxmlFactory<ContextMenuTarget, UxmlTraits>
        {
        }

        public new class UxmlTraits : VisualElement.UxmlTraits
        {
            private readonly UxmlEnumAttributeDescription<MouseButton> m_filter = new UxmlEnumAttributeDescription<MouseButton>
            {
                name = "filter",
                defaultValue = MouseButton.RightMouse
            };

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(ve, bag, cc);

                if (ve is ContextMenuTarget target)
                {
                    target.filter = m_filter.GetValueFromBag(bag, cc);
                }
            }
        }
        #endregion

        public MouseButton filter = MouseButton.RightMouse;

        public List<IContextManipulator> context = new List<IContextManipulator>();

        public ContextMenuTarget()
        {
            this.RegisterCallback<MouseDownEvent>(OnMouseDown);
        }

        ~ContextMenuTarget()
        {
            this.UnregisterCallback<MouseDownEvent>(OnMouseDown);
        }

        private void OnMouseDown(MouseDownEvent evt)
        {
            if (evt.button == (int)filter)
            {
                //service.Toggle(evt);

                evt.StopPropagation();
            }
        }

    }
}