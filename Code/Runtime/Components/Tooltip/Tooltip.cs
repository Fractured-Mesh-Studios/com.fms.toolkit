using LoggerEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public class Tooltip : BaseFrameworkComponent
    {
        public VisualTreeAsset asset;
        public Vector2 offset = new Vector2(0, -20);
        [Range(0.1f, 1f)]public float delay = 0.3f;

        private List<VisualElement> elements = new List<VisualElement>();
        private List<TooltipManipulator> manipulators = new List<TooltipManipulator>();

        public override void OnEnableSafe()
        {
            OnDisableSafe();

            elements = root.Query<VisualElement>().ToList();
            elements = elements.Where(e => !string.IsNullOrEmpty(e.tooltip)).ToList();

            foreach (var element in elements) 
            {
                var manipulator = new TooltipManipulator(element.tooltip, asset, offset);
                manipulators.Add(manipulator);
                element.AddManipulator(manipulator);
            }
        }

        private void Update()
        {
            foreach (var m in manipulators) 
            {
                m.delay = delay;
            }
        }

        public override void OnDisableSafe()
        {
            for (int i = 0; i < elements.Count && i < manipulators.Count; i++)
            {
                if (elements[i] != null && manipulators[i] != null)
                {
                    elements[i].RemoveManipulator(manipulators[i]);
                }
            }

            manipulators.Clear();
            elements.Clear();
        }
    }
}
