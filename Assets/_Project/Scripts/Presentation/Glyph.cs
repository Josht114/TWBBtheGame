using System.Collections.Generic;
using System.Linq;
using Oil.Core;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Oil.Presentation
{
    /// <summary>A picture of the key or button for an action, on whichever device is in use.</summary>
    public class Glyph : VisualElement
    {
        private const string Keyboard = "Keyboard&Mouse", Gamepad = "Gamepad";

        // The ends of the picture names in Art/UI: pad_south, ps_south and so on.
        private static readonly Dictionary<string, string> Pictures = new Dictionary<string, string>
        {
            { "buttonSouth", "south" }, { "buttonEast", "east" }, { "buttonWest", "west" }, { "buttonNorth", "north" },
            { "leftShoulder", "lb" }, { "rightShoulder", "rb" }, { "leftTrigger", "lt" }, { "rightTrigger", "rt" },
            { "start", "start" }, { "select", "select" }, { "leftStick", "ls" }, { "rightStick", "rs" },
            { "leftStickPress", "ls" }, { "rightStickPress", "rs" }, { "dpad", "dpad" }
        };
        private static readonly HashSet<string> WithoutShapes = new HashSet<string> { "start", "select", "ls", "rs", "dpad" };

        // Keyboard names too long for a small key.
        private static readonly Dictionary<string, string> ShortNames = new Dictionary<string, string>
        {
            { "Escape", "Esc" }, { "Backspace", "Bksp" }, { "Up Arrow", "Up" }, { "Down Arrow", "Down" },
            { "Left Arrow", "Left" }, { "Right Arrow", "Right" }
        };

        private readonly Label key = new Label();
        private InputAction action;

        public Glyph(InputAction action = null)
        {
            this.action = action;
            pickingMode = PickingMode.Ignore;
            key.pickingMode = PickingMode.Ignore;
            key.AddToClassList("key-name");
            AddToClassList("glyph");
            Add(key);
            RegisterCallback<AttachToPanelEvent>(_ => { ActiveInput.Changed += Refresh; Refresh(); });
            RegisterCallback<DetachFromPanelEvent>(_ => ActiveInput.Changed -= Refresh);
        }

        /// <summary>Shows an action's key in the corner of its button.</summary>
        public static void Mark(Button button, InputAction action)
        {
            button.AddToClassList("keyed");
            button.Add(new Glyph(action));
        }

        public void Show(InputAction shown)
        {
            if (action == shown) return;
            action = shown;
            Refresh();
        }

        private void Refresh()
        {
            if (action == null) return;
            string picture = Picture(action);
            UiArt.Set(this, "glyph-", picture);
            key.text = picture == "key" ? KeyName(action) : "";
        }

        private static string Picture(InputAction action)
        {
            if (ActiveInput.Kind == InputKind.Mouse && action.name == "Interact") return "mouse";
            if (ActiveInput.Kind != InputKind.Gamepad) return "key";
            string control = action.bindings.First(b => b.groups == Gamepad).effectivePath.Split('/')[1];
            if (!Pictures.TryGetValue(control, out string picture)) return "key";
            return (ActiveInput.HasShapes && !WithoutShapes.Contains(picture) ? "ps-" : "pad-") + picture;
        }

        /// <summary>The key in words, for sentences.</summary>
        public static string KeyName(InputAction action)
        {
            if (ActiveInput.Kind == InputKind.Mouse && action.name == "Interact") return "the mouse button";
            if (ActiveInput.Kind == InputKind.Gamepad) return Display(action, action.bindings.IndexOf(b => b.groups == Gamepad));
            int first = action.bindings.IndexOf(b => b.groups == Keyboard);
            if (!action.bindings[first].isPartOfComposite) return Display(action, first);
            return string.Concat(new[] { "up", "left", "down", "right" }.Select(part => Display(action, action.bindings.IndexOf(b => b.name == part))));
        }

        private static string Display(InputAction action, int binding)
        {
            string name = action.GetBindingDisplayString(binding);
            return ShortNames.TryGetValue(name, out string shorter) ? shorter : name;
        }
    }
}
