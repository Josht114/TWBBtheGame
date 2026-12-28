using System.Linq;
using UnityEngine.UIElements;

namespace Oil.Presentation
{
    /// <summary>Pictures are style classes listed in UI/Art.uss, such as "icon-cash" and "portrait-oilman".</summary>
    public static class UiArt
    {
        /// <summary>Swaps an element's picture. Underscores in model names become dashes.</summary>
        public static void Set(VisualElement element, string prefix, string picture)
        {
            string wanted = prefix + picture.Replace('_', '-');
            if (element.ClassListContains(wanted)) return;
            foreach (string old in element.GetClasses().Where(c => c.StartsWith(prefix)).ToList())
                element.RemoveFromClassList(old);
            element.AddToClassList(wanted);
        }

        public static VisualElement Icon(string picture)
        {
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("icon");
            icon.AddToClassList("icon-" + picture);
            return icon;
        }
    }
}
