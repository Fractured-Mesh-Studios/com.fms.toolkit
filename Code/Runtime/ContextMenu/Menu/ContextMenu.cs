using LoggerEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace UI.ContextMenu
{
    public interface IContextManipulator
    {
        public string title { get; }

        public string category { get; }

        public int priority { get; }

        public VisualElement target { set; get; }

        public void RegisterCallbacksOnTarget();

        public void UnregisterCallbacksFromTarget();

        public void OnGeometryChangedFromTarget(GeometryChangedEvent evt);
    }

#if UNITY_2021_1_OR_NEWER
    [UxmlElement]
#endif
    public partial class ContextMenu : VisualElement
    {
        private Dictionary<IContextManipulator, VisualElement> m_context = new Dictionary<IContextManipulator, VisualElement>();
        private const string ContextItemClass = "context-item";
        private List<string> m_categories = new List<string>();

#if !UNITY_2021_1_OR_NEWER
        public new class UxmlFactory : UxmlFactory<ContextMenu, UxmlTraits> { }

        public new class UxmlTraits : VisualElement.UxmlTraits { }
#endif

        public ContextMenu()
        {
            DebugClient.Log("ContextMenuElement Initialized");

            RegisterCallback<DetachFromPanelEvent>(OnDetach);
            RegisterCallback<GeometryChangedEvent>(OnGeometryChange);
        }

        ~ContextMenu()
        {
            UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            UnregisterCallback<GeometryChangedEvent>(OnGeometryChange);

            Clear();
        }

        #region EventCallbacks
        private void OnDetach(DetachFromPanelEvent evt)
        {
            DebugClient.Log("Detach To Panel Context Element");

            foreach (var context in m_context)
            {
                var key = context.Key;
                var target = context.Value;

                key.UnregisterCallbacksFromTarget();
            }

            for (int i = m_categories.Count - 1; i >= 0; i--)
            {
                RemoveCategory(m_categories[i]);
            }
        }

        private void OnGeometryChange(GeometryChangedEvent evt)
        {
            if (m_context.Count == 0)
            {
                RemoveOrphanedContextItems(new HashSet<VisualElement>());
                RemoveUnusedCategories();
                return;
            }

            var orderedContexts = m_context.OrderBy(x => x.Key.priority).ToList();
            var activeElements = new HashSet<VisualElement>();

            for (int i = 0; i < orderedContexts.Count; i++)
            {
                var contextPair = orderedContexts[i];
                var key = contextPair.Key;

                AddCategory(key.category);

                var element = EnsureContextElement(key, contextPair.Value);

                if (element != null)
                {
                    activeElements.Add(element);
                }
            }

            RemoveOrphanedContextItems(activeElements);
            RemoveUnusedCategories();
        }
        #endregion

        #region ContextManagement
        public void AddContext(IContextManipulator context)
        {
            m_context.Add(context, null);
        }

        public void AddContextUnsafe(IContextManipulator context)
        {
            AddCategory(context.category);

            Label instance = new Label();

            m_context.Add(context, instance);

            instance.AddToClassList("context-item");


            contentContainer.Add(instance);

            instance.text = context.title;
            context.target = instance;
            context.RegisterCallbacksOnTarget();
        }

        public void RemoveContext(IContextManipulator context)
        {
            m_context.Remove(context);
        }

        public void RemoveContextUnsafe(IContextManipulator context)
        {
            if (m_context.TryGetValue(context, out VisualElement element))
            {
                context.UnregisterCallbacksFromTarget();
                contentContainer.Remove(element);
                m_context.Remove(context);
            }

            if (!HasActiveContextForCategory(context.category))
            {
                RemoveCategory(context.category);
            }
        }

        public void ClearContext()
        {
            m_context.Clear();
        }

        public void ClearContextUnsafe()
        {
            foreach (var context in m_context)
            {
                var key = context.Key;
                var target = context.Value;
                key.UnregisterCallbacksFromTarget();
                contentContainer.Remove(target);
            }
            m_context.Clear();

            for (int i = m_categories.Count - 1; i >= 0; i--)
            {
                RemoveCategory(m_categories[i]);
            }

            m_categories.Clear();
        }
        #endregion

        #region Helpers
        private bool HasActiveContextForCategory(string category)
        {
            foreach (var kvp in m_context)
            {
                if (!string.Equals(kvp.Key.category, category, StringComparison.Ordinal))
                    continue;

                if (IsElementActive(kvp.Value))
                    return true;
            }

            return false;
        }

        private static bool IsElementActive(VisualElement element)
        {
            return element != null &&
                   element.panel != null &&
                   element.enabledInHierarchy &&
                   element.resolvedStyle.display != DisplayStyle.None &&
                   element.resolvedStyle.visibility == Visibility.Visible;
        }

        private VisualElement EnsureContextElement(IContextManipulator context, VisualElement element)
        {
            if (element == null)
            {
                return CreateContextElement(context);
            }

            element.name = context.title;

            if (!element.ClassListContains(ContextItemClass))
            {
                element.AddToClassList(ContextItemClass);
            }

            if (element.parent != contentContainer)
            {
                element.RemoveFromHierarchy();
                contentContainer.Add(element);
            }

            element.style.display = DisplayStyle.Flex;
            element.style.visibility = Visibility.Visible;
            element.SetEnabled(true);

            if (!IsElementActive(element))
            {
                return RebuildContextElement(context, element);
            }

            if (context.target != element)
            {
                context.UnregisterCallbacksFromTarget();
                context.target = element;
                context.RegisterCallbacksOnTarget();
            }

            m_context[context] = element;
            return element;
        }

        private VisualElement RebuildContextElement(IContextManipulator context, VisualElement existing)
        {
            if (existing != null)
            {
                context.UnregisterCallbacksFromTarget();
                existing.RemoveFromHierarchy();
            }

            return CreateContextElement(context);
        }

        private VisualElement CreateContextElement(IContextManipulator context)
        {
            var instance = new Label
            {
                text = context.title,
                name = context.title
            };

            instance.AddToClassList(ContextItemClass);
            contentContainer.Add(instance);

            context.target = instance;
            context.RegisterCallbacksOnTarget();

            m_context[context] = instance;

            return instance;
        }

        private void RemoveOrphanedContextItems(HashSet<VisualElement> activeElements)
        {
            var toRemove = new List<VisualElement>();

            foreach (var child in contentContainer.Children())
            {
                if (!child.ClassListContains(ContextItemClass))
                    continue;

                if (!activeElements.Contains(child))
                {
                    toRemove.Add(child);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                toRemove[i].RemoveFromHierarchy();
            }
        }

        private void RemoveUnusedCategories()
        {
            for (int i = m_categories.Count - 1; i >= 0; i--)
            {
                var category = m_categories[i];

                if (!HasActiveContextForCategory(category))
                {
                    RemoveCategory(category);
                }
            }
        }
        #endregion

        #region Category
        private void AddCategory(string category)
        {
            if (m_categories.Contains(category))
                return;

            VisualElement cat = new VisualElement();
            cat.name = category;
            cat.AddToClassList("section-header");

            VisualElement lineL = new VisualElement();
            lineL.AddToClassList("section-line");

            VisualElement lineR = new VisualElement();
            lineR.AddToClassList("section-line");

            Label label = new Label(category);
            label.AddToClassList("section-label");

            cat.Add(lineL);
            cat.Add(label);
            cat.Add(lineR);

            contentContainer.Add(cat);

            m_categories.Add(category);

            DebugClient.Log("Added Category: " + cat.name);
        }

        private void RemoveCategory(string category)
        {
            if (!m_categories.Contains(category))
                return;

            VisualElement categoryL = contentContainer.Query(category);

            contentContainer.Remove(categoryL);

            DebugClient.Log("Removed Category: " + categoryL.name);

            m_categories.Remove(category);
        }
        #endregion
    }
}