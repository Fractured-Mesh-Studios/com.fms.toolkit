using LoggerEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Components 
{
    public class Dropdown : BaseFrameworkComponent
    {
        private List<DropdownField> _dropdownField = new List<DropdownField>();

        private VisualElement _template;

        public override void OnEnableSafe()
        {
            _dropdownField = root.Query<DropdownField>().ToList();

            foreach (var dropdown in _dropdownField)
            {
                var input = dropdown.Query<VisualElement>(className: "unity-base-field__input").First();
                var arrow = dropdown.Query<VisualElement>(className: "unity-base-popup-field__arrow").First();
                
                if (input != null)
                {
                    input.RegisterCallback<ClickEvent>(OnClick);
                }
                if (arrow != null)
                {
                    arrow.RegisterCallback<ClickEvent>(OnClick);
                }
            }
        }

        public override void OnDisableSafe()
        {
            foreach (var dropdown in _dropdownField)
            {
                var input = dropdown.Query<VisualElement>(className: "unity-base-field__input").First();
                var arrow = dropdown.Query<VisualElement>(className: "unity-base-popup-field__arrow").First();
                
                if (input != null)
                {
                    input.UnregisterCallback<ClickEvent>(OnClick);
                }
                if (arrow != null)
                {
                    arrow.UnregisterCallback<ClickEvent>(OnClick);
                }
            }
        }

        private void OnClick(ClickEvent evt)
        {
            DebugClient.Log("Dropdown clicked");
        }

    }
}
