using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace LastMinute
{
    // Physical keys work with both Cyrillic and Latin keyboard layouts.
    struct DesktopInput
    {
        public Vector2 Move, Navigate;
        public bool Press, Hold, Back, BackHeld, Language, Pause, Hatch;
        public int Zoom;
        public bool Used => Move != Vector2.zero || Press || Back || Language || Pause || Hatch || Zoom != 0;

        static bool Active(ButtonControl key) => key.isPressed || key.wasPressedThisFrame;
        static int Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);

        public static DesktopInput Keys(Keyboard keyboard)
        {
            if (keyboard == null) return default;
            var direction = new Vector2(
                Axis(Active(keyboard.dKey) || Active(keyboard.rightArrowKey),
                     Active(keyboard.aKey) || Active(keyboard.leftArrowKey)),
                Axis(Active(keyboard.wKey) || Active(keyboard.upArrowKey),
                     Active(keyboard.sKey) || Active(keyboard.downArrowKey)));
            return new DesktopInput
            {
                Move = direction.normalized * (keyboard.shiftKey.isPressed ? .145f : 1f),
                Navigate = direction,
                Press = keyboard.eKey.wasPressedThisFrame,
                Hold = keyboard.eKey.isPressed,
                Back = keyboard.qKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame,
                BackHeld = keyboard.qKey.isPressed || keyboard.backspaceKey.isPressed,
                Language = keyboard.lKey.wasPressedThisFrame,
                Zoom = Axis(Active(keyboard.equalsKey) || Active(keyboard.numpadPlusKey) || Active(keyboard.pageUpKey),
                            Active(keyboard.minusKey) || Active(keyboard.numpadMinusKey) || Active(keyboard.pageDownKey))
            };
        }

        public static DesktopInput Pad(Gamepad pad)
        {
            if (pad == null) return default;
            Vector2 main = pad.leftStick.ReadValue(), fine = pad.rightStick.ReadValue();
            if (main.sqrMagnitude < .018f) main = default;
            if (fine.sqrMagnitude < .018f) fine = default;
            var cross = pad.dpad.ReadValue();
            return new DesktopInput
            {
                Move = main*main.magnitude*1.17f+fine*.21f+cross*.29f,
                Navigate = cross+main,
                Press = pad.buttonSouth.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame,
                Hold = pad.buttonSouth.isPressed || pad.rightTrigger.isPressed,
                Back = pad.buttonEast.wasPressedThisFrame,
                BackHeld = pad.buttonEast.isPressed,
                Pause = pad.startButton.wasPressedThisFrame,
                Hatch = pad.buttonWest.wasPressedThisFrame,
                Language = pad.buttonNorth.wasPressedThisFrame,
                Zoom = Axis(Active(pad.rightShoulder),Active(pad.leftShoulder))
            };
        }
    }

    public sealed partial class WorkshopControls
    {
        Vector2 lastMouse, previousDirection;
        float acceleration;
        bool primary, secondary, reserveHatch, relative, menuHold, cameraPress;
        int previousZoom;

        // Overlapping presses of E, the trigger and the mouse share a single
        // gesture from the first press until the last button is released.
        PointerFrame ReadDesktop(PointerFrame mouse, DesktopInput keys, DesktopInput pad, float dt)
        {
            if ((keys.Language || pad.Language) && (game.opening.AllowLanguage || InMenu))
                WorkshopLanguage.Select(WorkshopLanguage.Russian ? Language.English : Language.Russian);
            bool pause = mouse.Escape || pad.Pause;
            bool pointer = ignoreMouse <= 0;
            bool confirm = Keyboard.current != null && (Keyboard.current.enterKey.isPressed ||
                Keyboard.current.numpadEnterKey.isPressed || Keyboard.current.spaceKey.isPressed);
            // Do not turn a held hatch shortcut into a click on the customer.
            if (mouse.Activate) reserveHatch = !InMenu && game.opening.Waiting;
            bool hatch = mouse.Activate && reserveHatch || pad.Hatch;
            bool submit = keys.Press || pad.Press || mouse.Activate && !reserveHatch;
            bool action = keys.Hold || pad.Hold || confirm && !reserveHatch || pointer && mouse.Held;
            bool down = !primary && (submit || pointer && mouse.Down);
            bool up = !action && (primary || down);
            bool cancel = keys.Back || pad.Back;
            bool back = !secondary && (cancel || pointer && mouse.RightDown);
            bool holdingBack = (secondary || back) && (keys.BackHeld || pad.BackHeld || pointer && mouse.RightHeld);
            bool releaseBack = !holdingBack && (secondary || back);

            if (InMenu)
            {
                // A menu release must never put down a tool or change the camera.
                bool accept = submit && !primary;
                menuHold = primary = action;
                secondary = false;
                if (game.State == Session.Paused && (cancel || pause))
                    return new PointerFrame(point,default,escape:true);
                if (Pad || Mode == Device.Keyboard || accept || cancel)
                    Menu(keys.Navigate+pad.Navigate,dt,accept,cancel || pause);
                return new PointerFrame(point,default);
            }

            if (menuHold)
            {
                menuHold = action;
                action = down = up = false;
            }
            var start = point;
            if (pointer && Mouse.current != null)
            {
                if (!relative && (mouse.Delta != Vector2.zero || mouse.Down || mouse.RightDown))
                    point = mouse.Position;
                else if (relative && mouse.Delta != Vector2.zero)
                {
                    // Track physical motion relative to the virtual cursor. Never
                    // warp the OS mouse, even in a browser without pointer lock.
                    Vector2 travel = mouse.Position-lastMouse;
                    point += travel;
                    if (!primary && !secondary && !action && !holdingBack && keys.Move == default && pad.Move == default)
                        point = Vector2.MoveTowards(point,mouse.Position,travel.magnitude*.42f);
                    relative = (point-mouse.Position).sqrMagnitude > .5f;
                }
            }

            if (keys.Move == Vector2.zero || Vector2.Dot(keys.Move,previousDirection) <= 0) acceleration = 0;
            float speed = keys.Move.sqrMagnitude < .5f ? 1 : Mathf.Lerp(.28f,1.26f,acceleration/.23f);
            previousDirection = keys.Move;
            acceleration += dt;
            var motion = Vector2.ClampMagnitude(keys.Move*speed+pad.Move,1.42f);
            if (motion != Vector2.zero)
            {
                relative = true;
                point += motion*(dt*Mathf.Min(height,width*1.22f)*Mathf.Sqrt(game.repair.cameraRig.Sensitivity));
            }
            point.x = Mathf.Clamp(point.x,1,width-1);
            point.y = Mathf.Clamp(point.y,1,height-1);

            int zoom = Mathf.Clamp(keys.Zoom+pad.Zoom,-1,1);
            float scroll = pointer ? mouse.Scroll : 0;
            nextZoom -= dt;
            if (zoom != 0 && (nextZoom <= 0 || zoom != previousZoom))
            {
                scroll = Mathf.Clamp(scroll+zoom,-1,1);
                nextZoom = .16f;
            }
            previousZoom = zoom;
            primary = action;
            secondary = !pause && holdingBack;
            if (cameraPress)
            {
                cameraPress = action;
                return new PointerFrame(point,default,escape:pause,activate:hatch);
            }
            if (down && nav.BackAt(point))
            {
                cameraPress = action;
                return new PointerFrame(point,default,rightDown:true,rightUp:true,escape:pause);
            }
            return new PointerFrame(point,point-start,down,action,up,back,holdingBack,releaseBack,scroll,pause,hatch);
        }
    }
}
