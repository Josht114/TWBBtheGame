using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace Oil.Core
{
    public enum InputKind { Keyboard, Mouse, Gamepad }

    /// <summary>
    /// Knows which device the player touched last, so prompts can name the right button.
    /// Also owns vibration. Lives on GameRoot.
    /// </summary>
    public class ActiveInput : MonoBehaviour
    {
        // Worn sticks rest slightly off centre and must not count as being used.
        private const float StickInUse = 0.4f;
        private const float MouseInUse = 3f;

        private static Gamepad pad;
        private float rumbleEnds;

        public static InputKind Kind { get; private set; }
        /// <summary>True for controllers marked with shapes instead of letters.</summary>
        public static bool HasShapes => pad is DualShockGamepad;

        /// <summary>The device or a binding changed.</summary>
        public static event Action Changed;
        /// <summary>The gamepad in use was unplugged or ran out of power.</summary>
        public static event Action PadLost;

        public static void BindingsChanged() => Changed?.Invoke();

        private void OnEnable() => InputSystem.onDeviceChange += OnDeviceChange;

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            StopRumble();
            Use(InputKind.Keyboard, null);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) StopRumble();
        }

        private void Update()
        {
            foreach (Gamepad candidate in Gamepad.all)
                if (InUse(candidate)) Use(InputKind.Gamepad, candidate);
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) Use(InputKind.Keyboard, pad);
            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.delta.ReadValue().magnitude > MouseInUse))
                Use(InputKind.Mouse, pad);
            if (rumbleEnds > 0 && (Time.unscaledTime > rumbleEnds || Time.timeScale == 0)) StopRumble();
        }

        private static bool InUse(Gamepad candidate)
        {
            if (candidate.leftStick.ReadValue().magnitude > StickInUse || candidate.rightStick.ReadValue().magnitude > StickInUse) return true;
            foreach (InputControl control in candidate.allControls)
                if (control is UnityEngine.InputSystem.Controls.ButtonControl button && !button.synthetic && button.wasPressedThisFrame) return true;
            return false;
        }

        private static void Use(InputKind kind, Gamepad used)
        {
            if (Kind == kind && pad == used) return;
            Kind = kind;
            pad = used;
            Cursor.visible = kind != InputKind.Gamepad;
            Changed?.Invoke();
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device != pad || (change != InputDeviceChange.Removed && change != InputDeviceChange.Disconnected)) return;
            bool wasInUse = Kind == InputKind.Gamepad;
            Use(InputKind.Keyboard, null);
            if (wasInUse) PadLost?.Invoke();
        }

        /// <param name="strength">0 to 1.</param>
        public void Rumble(float strength, float seconds)
        {
            if (!GameSettings.Vibration || Kind != InputKind.Gamepad) return;
            pad.SetMotorSpeeds(strength, strength * 0.6f);
            rumbleEnds = Time.unscaledTime + seconds;
        }

        private void StopRumble()
        {
            if (rumbleEnds <= 0) return;
            rumbleEnds = 0;
            pad?.ResetHaptics();
        }
    }
}
