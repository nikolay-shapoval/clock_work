using UnityEngine;
using UnityEngine.InputSystem;

namespace LastMinute
{
    public readonly struct PointerFrame
    {
        public readonly Vector2 Position, Delta;
        public readonly float Scroll;
        public readonly bool Down, Held, Up, RightDown, RightHeld, RightUp, Escape, Activate, CameraButton;

        public PointerFrame(Vector2 position, Vector2 delta, bool down = false, bool held = false, bool up = false,
            bool rightDown = false, bool rightHeld = false, bool rightUp = false, float scroll = 0,
            bool escape = false, bool activate = false, bool cameraButton = false)
        {
            Position = position;
            Delta = delta;
            Down = down;
            Held = held;
            Up = up;
            // A camera button press sends a complete Back tap in a single frame.
            CameraButton = cameraButton;
            RightDown = rightDown || cameraButton;
            RightHeld = rightHeld;
            RightUp = rightUp || cameraButton;
            Escape = escape;
            Activate = activate;
            Scroll = scroll;
        }

        public static PointerFrame Read()
        {
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            bool activate = keyboard != null && (keyboard.enterKey.wasPressedThisFrame ||
                keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame);
            if (mouse == null) return new PointerFrame(Vector2.zero, Vector2.zero, escape: escape, activate: activate);
            return new PointerFrame(mouse.position.ReadValue(), mouse.delta.ReadValue(),
                mouse.leftButton.wasPressedThisFrame, mouse.leftButton.isPressed, mouse.leftButton.wasReleasedThisFrame,
                mouse.rightButton.wasPressedThisFrame, mouse.rightButton.isPressed, mouse.rightButton.wasReleasedThisFrame,
                Mathf.Sign(mouse.scroll.y.ReadValue()) * Mathf.Min(1, Mathf.Abs(mouse.scroll.y.ReadValue())), escape, activate);
        }
    }

    public enum PointerIcon { Default, Inspect, Grab, Hold, Valid, Invalid, Rotate, Slide }
}
