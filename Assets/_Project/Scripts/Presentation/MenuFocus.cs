using System;
using System.Collections.Generic;
using Oil.Core;
using UnityEngine.UIElements;

namespace Oil.Presentation
{
    /// <summary>Keeps menus usable without a mouse: something is always selected, and never something hidden.</summary>
    public static class MenuFocus
    {
        /// <param name="preferred">The button to select when nothing is, if it can be used.</param>
        public static void Keep(VisualElement root, string preferred)
        {
            root.schedule.Execute(() =>
            {
                if (ActiveInput.Kind == InputKind.Mouse) return;
                if (root.focusController?.focusedElement is VisualElement focused && Usable(focused)) return;
                Button wanted = root.Q<Button>(preferred);
                if (wanted == null || !Usable(wanted)) wanted = root.Query<Button>().Where(Usable).First();
                wanted?.Focus();
            }).Every(0);
        }

        public static bool Usable(VisualElement element)
        {
            if (!element.focusable || !element.enabledInHierarchy) return false;
            for (VisualElement e = element; e != null; e = e.parent)
                if (e.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        /// <summary>Turns off everything beside an overlay. Call the result to turn it back on.</summary>
        public static Action Cover(VisualElement overlay)
        {
            // It may have been covered itself, by the menu it was opened from.
            overlay.SetEnabled(true);
            var covered = new List<VisualElement>();
            foreach (VisualElement sibling in overlay.parent.Children())
            {
                if (sibling == overlay || !sibling.enabledSelf) continue;
                sibling.SetEnabled(false);
                covered.Add(sibling);
            }
            return () => covered.ForEach(e => e.SetEnabled(true));
        }
    }
}
