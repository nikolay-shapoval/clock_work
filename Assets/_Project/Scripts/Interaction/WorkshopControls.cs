using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace LastMinute
{
    /// <summary>Translate each device into the same sample the bench consumes.
    /// A touch remains the sole pointer until all fingers have left the screen.</summary>
    public sealed partial class WorkshopControls : IDisposable
    {
        public enum Device { Mouse, Touch, Gamepad, Keyboard }
        public Device Mode { get; private set; }
        public bool Touching => Mode == Device.Touch;
        public bool Pad => Mode == Device.Gamepad;
        public bool VirtualCursor => Pad || Mode == Device.Keyboard || relative;
        public Vector2 Position => point;
        readonly GameManager game;
        readonly TouchNavigation nav;
        readonly Selectable[] pauseItems, results, creditItems;
        Vector2 point;
        float distance, ignoreMouse, nextMenuMove, nextZoom, intent;
        Vector2 contact;
        int menuDirection;
        int finger = -1;
        bool multiple, overControl, pending;
        int width, height;

        public WorkshopControls(GameManager owner)
        {
            game = owner;
            EnhancedTouchSupport.Enable();
            nav = new TouchNavigation(owner);
            var ui = game.ui;
            pauseItems = new Selectable[] { ui.resume,ui.volume,ui.sensitivity,ui.restart,ui.about };
            results = new Selectable[] { ui.playAgain,ui.credits };
            creditItems = new Selectable[] { ui.ContactLinks[0],ui.ContactLinks[1],ui.ContactLinks[2],ui.closeCredits };
            point = new Vector2(Screen.width*.5f,Screen.height*.5f);
            Use(Application.isMobilePlatform ? Device.Touch : Device.Mouse);
            game.SessionChanged += ResetMenu;
        }

        public void Dispose()
        {
            game.SessionChanged -= ResetMenu;
            EnhancedTouchSupport.Disable();
            if (EventSystem.current) EventSystem.current.sendNavigationEvents = true;
        }

        bool InMenu => game.State == Session.Paused || game.State == Session.Title || game.State == Session.Finished;

        void ResetMenu(Session state)
        {
            menuDirection = 0;
            nextMenuMove = 0;
            if (state == Session.Paused || state == Session.Title || state == Session.Finished)
            {
                secondary = cameraPress = false;
                if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            }
        }

        void Use(Device device)
        {
            bool touchChange = Touching != (device == Device.Touch);
            if (touchChange)
            {
                if (game.State == Session.Arrival || game.State == Session.Playing)
                    game.repair.ReleaseGesture();
                finger = -1;
                multiple = overControl = pending = false;
                primary = secondary = relative = menuHold = cameraPress = false;
                nextMenuMove = nextZoom = 0;
            }
            if (Mode != device)
            {
                Mode = device;
                if (InMenu && (device == Device.Mouse || device == Device.Touch)) game.ui.FocusSetting(null);
            }
            if (!touchChange && width == Screen.width && height == Screen.height) return;
            if (width > 0 && height > 0)
                point = new Vector2(point.x/width*Screen.width,point.y/height*Screen.height);
            width = Screen.width;
            height = Screen.height;
            nav.Layout(Touching);
            game.repair.scene.DirectTouch = Touching;
            game.opening.remote.TapToLift = Touching;
        }

        public PointerFrame Read(float dt)
        {
            var mouse = PointerFrame.Read();
            var keys = DesktopInput.Keys(Keyboard.current);
            var pad = DesktopInput.Pad(Gamepad.current);
            var touches = Touch.activeTouches;
            ignoreMouse = Mathf.Max(0,ignoreMouse-dt);
            // Presentation follows the last device. No desktop device gets
            // exclusive ownership of an action or pointer.
            if (touches.Count > 0 || finger >= 0)
            {
                ignoreMouse = .52f;
                Use(Device.Touch);
            }
            else if (pad.Used) Use(Device.Gamepad);
            else if (keys.Used || mouse.Activate || mouse.Escape) Use(Device.Keyboard);
            else if ((Pad && Gamepad.current == null) || (ignoreMouse <= 0 && (mouse.Down ||
                mouse.RightDown || mouse.Scroll != 0 || mouse.Delta.sqrMagnitude > .01f))) Use(Device.Mouse);
            else Use(Mode);

            nav.Show(Touching);
            if (InMenu) Cursor.visible = Mode == Device.Mouse;
            // Keep pointer events in uGUI. Handle submit and navigation here so a
            // single Space or South press cannot submit twice in the same frame.
            if (EventSystem.current) EventSystem.current.sendNavigationEvents = false;
            var frame = Touching ? ReadTouch(mouse.Escape,mouse.Activate,dt) :
                ReadDesktop(mouse,keys,pad,dt);
            nav.Feedback(frame.Position);
            lastMouse = mouse.Position;
            var pointer = game.repair.hints.pointer.transform;
            float scale = VirtualCursor ? 1.65f : 1;
            if (pointer.localScale.x != scale) pointer.localScale = Vector3.one*scale;
            if (game.shift.CanPan && (game.State == Session.Playing || game.State == Session.Arrival))
            {
                int side = frame.Down ? nav.PanAt(frame.Position) : 0;
                if (!Touching && frame.Scroll != 0 && !RadioController.IsControl(game.shift.Focus) &&
                    !TelevisionControls.IsControl(game.shift.Focus)) side = (int)frame.Scroll;
                if (side != 0)
                {
                    var rig = game.repair.cameraRig;
                    rig.LookTo(side*rig.Look < -.08f ? 0 : side);
                    if (Touching) overControl = true;
                    return new PointerFrame(point,default);
                }
            }
            return frame;
        }

        PointerFrame ReadTouch(bool escape, bool activate, float dt)
        {
            var samples = Touch.activeTouches;
            if (samples.Count == 0)
            {
                bool ended = finger >= 0 && !multiple && !overControl;
                finger = -1;
                multiple = overControl = false;
                return new PointerFrame(point,default,up:ended,escape:escape,activate:activate);
            }
            if (samples.Count >= 2 || multiple)
            {
                // A pinch only changes the magnification. Neither finger starts
                // another repair or a second tap on the same screw.
                float scroll = 0;
                bool released = !pending && !multiple && finger >= 0 && !overControl;
                pending = false;
                if (samples.Count > 1)
                {
                    float d = Vector2.Distance(samples[0].screenPosition,samples[1].screenPosition);
                    if (multiple && distance > 0 && !game.repair.hand.Busy)
                        scroll = Mathf.Clamp((d-distance)*10/Mathf.Max(1,Mathf.Min(width,height)),-2,2);
                    distance = d;
                }
                else distance = 0;
                multiple = true;
                finger = -2;
                return new PointerFrame(point,default,up:released,scroll:scroll,escape:escape);
            }

            var touch = samples[0];
            bool down = touch.phase == Phase.Began && finger < 0;
            bool up = touch.phase == Phase.Ended || touch.phase == Phase.Canceled;
            Vector2 previous = point;
            point = touch.screenPosition;
            if (down)
            {
                finger = touch.touchId;
                contact = point;
                intent = 0;
                pending = false;
                bool pause = nav.PauseAt(point);
                bool back = nav.BackAt(point);
                overControl = pause || back;
                if (overControl)
                    return new PointerFrame(point,default,escape:pause,cameraButton:back);

                // On an inspectable face a second finger can land one or two
                // frames later. Buffer the first contact briefly, but never
                // delay a catch, a beat, a seal or the moving-centre test.
                var mode = game.repair.cameraRig.Mode;
                var step = game.shift.Storage.Kit?.StepId;
                pending = !game.opening.Serving && !game.repair.hand.Busy &&
                    (mode == ViewMode.Watch || mode == ViewMode.Work) &&
                    step != JobStep.Centre && step != JobStep.Press && step != JobStep.Rhythm && step != JobStep.Seal;
            }
            if (pending)
            {
                if (!down) intent += dt;
                if (!up && intent < .076f && (point-contact).sqrMagnitude < 64)
                    return new PointerFrame(point,default,escape:escape);
                down = touch.phase != Phase.Canceled;
                pending = false;
            }
            bool suppressed = overControl || finger != touch.touchId;
            if (up) { finger = -1; overControl = false; }
            if (suppressed) return new PointerFrame(point,default,escape:escape);
            return new PointerFrame(point,down ? default : point-previous,down,!up,up,escape:escape,activate:activate);
        }

        void Menu(Vector2 v,float dt,bool submit,bool cancel)
        {
            var ui = game.ui;
            if (game.State == Session.Title)
            {
                if (submit) ui.begin.onClick.Invoke();
                return;
            }
            bool creditsOpen = ui.ShowingCredits;
            if (creditsOpen && cancel)
            {
                ui.closeCredits.onClick.Invoke();
                return;
            }
            var eventSystem = EventSystem.current;
            if (!eventSystem) return;
            var items = creditsOpen ? creditItems : game.State == Session.Paused ? pauseItems : results;
            int index = 0;
            for (int i=0;i<items.Length;i++)
                if (items[i].gameObject == eventSystem.currentSelectedGameObject) { index = i; break; }
            nextMenuMove -= dt;
            bool vertical = Mathf.Abs(v.y) >= Mathf.Abs(v.x);
            int direction = v.sqrMagnitude < .24f ? 0 :
                vertical ? (v.y > 0 ? -1 : 1) : (v.x > 0 ? 2 : -2);
            if (direction != 0 && (direction != menuDirection || nextMenuMove <= 0))
            {
                if (vertical)
                {
                    index = (index + direction + items.Length)%items.Length;
                    ui.FocusTick();
                }
                else if (items[index] is Slider slider)
                    slider.normalizedValue += Mathf.Sign(v.x)*.05f;
                nextMenuMove = direction == menuDirection ? .15f : .32f;
            }
            menuDirection = direction;
            ui.FocusSetting(items[index]);
            if (eventSystem.currentSelectedGameObject != items[index].gameObject) items[index].Select();
            if (submit && items[index] is Button button) button.onClick.Invoke();
        }
    }
}
