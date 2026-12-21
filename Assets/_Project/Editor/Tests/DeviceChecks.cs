using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        sealed partial class MousePath
        {
            // Queue device states at the same boundary as a platform event. Neither
            // the cursor coordinates nor the action buttons bypass WorkshopControls.
            Gamepad controller;
            Keyboard board;
            Mouse mouse;
            PointerFrame delivered;
            bool KeysOnly => Scenario == 7;
            Touchscreen tablet;
            WorkshopControls Controls => manager.Controls;

            // A batch editor has no focused Game view. Its public parameterless
            // update processes the editor queue. Explicitly flush the player queue.
            static readonly System.Action<InputUpdateType> ProcessPlayerEvents =
                (System.Action<InputUpdateType>)System.Delegate.CreateDelegate(typeof(System.Action<InputUpdateType>),
                    typeof(InputSystem).GetMethod("Update",System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Static,null,new[]{typeof(InputUpdateType)},null));

            void Pump()
            {
                ProcessPlayerEvents(InputUpdateType.Manual);
                var sample = Controls.Read(Dt);
                delivered = sample;
                last = sample.Position;
                manager.Step(sample,Dt);
            }

            void PadFrame(GamepadState state = default)
            {
                InputSystem.QueueStateEvent(controller,state);
                Pump();
            }

            void Press(GamepadButton button)
            {
                PadFrame(new GamepadState().WithButton(button));
                PadFrame();
            }

            void Aim(Part id) => Aim(At(id),id);

            void Aim(Vector2 target,Part id)
            {
                if (KeysOnly) { KeyAim(target,id); return; }
                for (int i=0;i<240;i++)
                {
                    Vector2 delta = target-Controls.Position;
                    if (delta.magnitude < 2.7f && Controls.Pad) break;
                    float ratio = delta.magnitude/(Dt*Mathf.Min(Screen.height,Screen.width*1.22f)*1.17f);
                    float stick = .125f+.8f*Mathf.Sqrt(Mathf.Clamp01(ratio));
                    PadFrame(new GamepadState {leftStick = delta.normalized*stick});
                }
                PadFrame();
                Check(Controls.Pad && (last-target).magnitude < 4,$"Could not aim at {id} from {last} to {target}.");
            }

            void Finger(Vector2 at, Phase phase, int id = 1)
            {
                InputSystem.QueueStateEvent(tablet,new TouchState {touchId=id,position=at,phase=phase});
                Pump();
            }

            void TapScreen(Vector2 at)
            {
                Finger(at,Phase.Began);
                Finger(at,Phase.Ended);
                Pump();
                Pump();
                Check(Controls.Touching && Scene.DirectTouch,"Touch was mistaken for a mouse");
            }

            void CameraButtonClick()
            {
                var settings = InputSystem.settings;
                var mode = settings.updateMode;
                var background = settings.backgroundBehavior;
                var focus = settings.editorInputBehaviorInPlayMode;
                var device = InputSystem.AddDevice<Mouse>();
                try
                {
                    settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
                    settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    Pump();
                    var button = (RectTransform)Sequence.hints.canvas.transform.Find("Step back");
                    Check(button.gameObject.activeInHierarchy,"Camera indicator missing");
                    Canvas.ForceUpdateCanvases();
                    Vector2 at = RectTransformUtility.WorldToScreenPoint(null,button.position);
                    Check(Mathf.Abs(at.x-Screen.width*.5f)<3 && at.y<Screen.height*.12f,
                        "Camera indicator is not at the bottom centre");
                    InputSystem.QueueStateEvent(device,new MouseState {position=at}.WithButton(MouseButton.Left));
                    Pump();
                    Check(delivered.CameraButton && delivered.RightDown && delivered.RightUp && !delivered.Down,
                        "Camera indicator did not produce the Back action");
                    Pump();
                    Check(!delivered.CameraButton,"Holding the camera button repeated the click");
                    InputSystem.QueueStateEvent(device,new MouseState {position=at});
                    Pump();
                    Check(!delivered.CameraButton && !delivered.Down && !delivered.Up &&
                        !delivered.RightDown && !delivered.RightUp,"Camera input leaked into the scene");
                }
                finally
                {
                    InputSystem.RemoveDevice(device);
                    settings.updateMode = mode;
                    settings.backgroundBehavior = background;
                    settings.editorInputBehaviorInPlayMode = focus;
                }
            }

            void DeviceAction(Part part,float hold = 0,float wait = .4f)
            {
                Aim(part);
                if (KeysOnly) HoldButton(Mathf.Max(.035f,hold));
                else if (hold == 0) Press(GamepadButton.South);
                else HoldButton(hold);
                Rest(wait);
            }

            void HoldButton(float seconds)
            {
                if (KeysOnly)
                {
                    for (int i=0;i<seconds/Dt;i++) KeyFrame(Key.E);
                    KeyFrame();
                    return;
                }
                for (int i=0;i<seconds/Dt;i++) PadFrame(new GamepadState {rightTrigger=1});
                PadFrame();
            }

            void Seated(Part destination,float duration)
            {
                Aim(Seat(destination),destination);
                HoldButton(duration);
                Rest(.42f);
            }

            void DeviceMovement()
            {
                DeviceAction(Part.Driver);
                Check(Hand.Tool==Part.Driver,"Driver not back on rack");
                DeviceAction(Part.RightScrew,1.42f);
                Check(Hand.Payload==Part.RightScrew,"Second screw not on tip");
                DeviceAction(Part.Tray);
                Expect(RepairStage.LiftBridge);
                DeviceAction(Part.Tweezers);
                DeviceAction(Part.Bridge);
                DeviceAction(Part.Tray);
                Check(Hand.Tool == Part.Tweezers && Hand.Payload == Part.None,"Lost tweezers after placing bridge");
                DeviceAction(Part.DamagedGear);
                DeviceAction(Part.Tray,0,1.32f);
                Expect(RepairStage.Replace);
                DeviceAction(Part.Axles,0,1.24f);
                DeviceAction(Part.AxleSupply,0,2.38f);
                DeviceAction(Part.SpareGear);
                Seated(Part.Spindle,.96f);
                Expect(RepairStage.RefitBridge);
                DeviceAction(Part.Tweezers);
                DeviceAction(Part.Bridge);
                Seated(Part.Bridge,1.06f);
                Expect(RepairStage.Fasten);
                DeviceAction(Part.Driver);
                foreach (var id in new[]{Part.LeftScrew,Part.RightScrew})
                {
                    DeviceAction(id);
                    Seated(id==Part.LeftScrew ? Part.LeftHole : Part.RightHole,.12f);
                    DeviceAction(id,1.17f);
                }
                Expect(RepairStage.Wind);
                DeviceAction(Part.Key);
                DeviceAction(Part.Arbor,2.82f);
                Expect(RepairStage.Regulate);
                DeviceAction(Part.Driver);
                Aim(Part.Adjuster);
                if (KeysOnly)
                {
                    KeyFrame(Key.E);
                    for (int i=0;i<2.1f/Dt && Game.Balance.Offset<-.01f;i++)
                        KeyFrame(Key.E,Key.RightArrow,Key.LeftShift);
                    KeyFrame();
                }
                else
                {
                    PadFrame(new GamepadState {rightTrigger=1});
                    for (int i=0;i<2/Dt && Game.Balance.Offset<-.01f;i++)
                        PadFrame(new GamepadState {rightTrigger=1,rightStick=Vector2.right});
                    PadFrame();
                }
                Rest(4.35f);
                Expect(RepairStage.Close);
                Debug.Log("[TLM] Drawer, placement, screws, winding and calibration passed on " + Controls.Mode);
            }

            void RadioSlide()
            {
                var radio = Sequence.Radio;
                var stations = radio.stations;
                radio.stations = new[] {new RadioStation {name="Test"}};
                var knob = At(Part.Radio);
                TapScreen(knob);
                Check(radio.Power,"Touch missed radio");
                var gain = radio.Volume;
                Finger(knob,Phase.Began);
                var end = knob+Vector2.right*Mathf.Min(Screen.width,Screen.height)*.13f;
                Finger(end,Phase.Moved);
                Finger(end,Phase.Ended);
                Pump();
                Check(radio.Power && radio.Volume>gain,"Volume swipe toggled radio power");
                TapScreen(knob);
                Check(!radio.Power,"Second tap did not turn radio off");
                radio.stations = stations;
            }

            public void Devices()
            {
                float initial = manager.Volume;
                var settings = InputSystem.settings;
                var mode = settings.updateMode;
                var background = settings.backgroundBehavior;
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                var focus = settings.editorInputBehaviorInPlayMode;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
                controller = InputSystem.AddDevice<Gamepad>();
                tablet = InputSystem.AddDevice<Touchscreen>();
                board = InputSystem.AddDevice<Keyboard>();
                mouse = InputSystem.AddDevice<Mouse>();
                try
                {
                    Rest(1.38f);
                    if (Scenario == 7 || Scenario == 8) { SingleDeviceJob(); return; }
                    PadFrame();
                    RadioSlide();
                    Press(GamepadButton.Start);
                    Check(manager.State == Session.Paused && Controls.Pad,"Start did not pause");
                    Press(GamepadButton.DpadDown);
                    Press(initial > .5f ? GamepadButton.DpadLeft : GamepadButton.DpadRight);
                    Check(Mathf.Abs(manager.Volume-initial) > .01f,"D-pad failed on volume slider");
                    manager.SetVolume(initial);
                    Press(GamepadButton.East);
                    Check(manager.State == Session.Arrival && manager.ui.veil.alpha < .01f && Rig.Mode==ViewMode.Room,"Window dark or moved after resume");
                    Press(GamepadButton.North);
                    Check(!WorkshopLanguage.Russian,"Language on north button");
                    Press(GamepadButton.North);
                    Check(WorkshopLanguage.Russian,"Language on north button (return)");
                    var pos = Controls.Position;
                    PadFrame(new GamepadState {rightStick = Vector2.left});
                    float slow = Vector2.Distance(pos,Controls.Position);
                    pos = Controls.Position;
                    PadFrame(new GamepadState {leftStick = Vector2.right});
                    Check(slow>0 && Vector2.Distance(pos,Controls.Position)>3*slow,$"Fine aim speed slow {slow}, fast {Vector2.Distance(pos,Controls.Position)}, cursor {Controls.Position}");
                    PadFrame();
                    WaitFor(VisitStage.Knocking,22);
                    Press(GamepadButton.West);
                    WaitFor(VisitStage.Payment,7);
                    Aim(Part.Banknotes);
                    Press(GamepadButton.South);
                    WaitFor(VisitStage.Suspended,3);
                    Aim(Part.Watch);
                    PadFrame(new GamepadState {rightTrigger=1});
                    PadFrame();
                    Check(Intro.delivery.Outcome==Handoff.CaughtCleanly,"Trigger did not catch");
                    Write();
                    Debug.Log("[TLM] Pad pause, volume, resume, language, fine aim, hatch, payment and catch passed.");
                    Aim(Part.Watch);
                    Press(GamepadButton.South);
                    Rest(1.33f);
                    Expect(RepairStage.Unlatch);
                    Press(GamepadButton.RightShoulder);
                    Check(Rig.Zoom > 0,"Pad zoom");
                    Press(GamepadButton.LeftShoulder);
                    Check(Mathf.Abs(Rig.Zoom)<.01f,"Pad reverse zoom");
                    // During a pinch, no finger may unintentionally unlatch the cover.
                    var latch = At(Part.Latch);
                    Finger(latch,Phase.Began);
                    Finger(latch-Vector2.right*60,Phase.Began,2);
                    Finger(latch-Vector2.right*95,Phase.Moved,2);
                    Finger(latch-Vector2.right*95,Phase.Ended,2);
                    Finger(latch,Phase.Ended);
                    Pump();
                    Pump();
                    Check(Game.Stage == RepairStage.Unlatch && Rig.Zoom>0,"Pinch also unlatched the watch or failed to zoom");
                    Rest(.75f);
                    TapScreen(At(Part.Latch));
                    Rest(1.24f);
                    Expect(RepairStage.Diagnose);
                    TapScreen(At(Part.Driver));
                    Check(Hand.Tool==Part.Driver,"Touch missed the screwdriver");
                    var left = At(Part.LeftScrew);
                    Finger(left,Phase.Began);
                    for (int i=0;i<.7f/Dt;i++) Pump();
                    Finger(left,Phase.Ended);
                    Pump();
                    Pump();
                    float lift = Game.Assembly.Screw(Part.LeftScrew).Lift;
                    Check(lift>.06f && lift<.95f && !Sequence.MidGesture,"Touch hold or release");
                    Aim(Part.LeftScrew);
                    OverlapButtons();
                    Check(Hand.Payload==Part.LeftScrew,"Trigger hold failed to lift the screw");
                    Aim(Part.Tray);
                    Press(GamepadButton.South);
                    Rest(.43f);
                    Check(Game.Assembly.Screw(Part.LeftScrew).InTray,"Pad missed tray");
                    Press(GamepadButton.East);
                    Check(!Hand.Busy && !Sequence.MidGesture,"Cancel left a tool in the hand");
                    Debug.Log("[TLM] Radio swipe, pinch, short taps, touch hold, change back to pad, trigger hold, tray and cancel passed.");
                    Rest(.42f);
                    DeviceMovement();
                }
                finally
                {
                    manager.SetVolume(initial);
                    InputSystem.RemoveDevice(board);
                    InputSystem.RemoveDevice(mouse);
                    InputSystem.RemoveDevice(tablet);
                    InputSystem.RemoveDevice(controller);
                    settings.updateMode = mode;
                    settings.backgroundBehavior = background;
                    settings.editorInputBehaviorInPlayMode = focus;
                }
            }
        }
    }
}
