using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        sealed partial class MousePath
        {
            void KeyFrame(params Key[] keys)
            {
                InputSystem.QueueStateEvent(board,new KeyboardState(keys));
                Pump();
            }

            void KeyTap(Key key)
            {
                KeyFrame(key);
                KeyFrame();
            }

            void KeyAim(Vector2 target,Part part)
            {
                // Reach the target with the directional keys alone, using the
                // same acceleration and fine-adjustment key as a player.
                for (int i=0;i<4/Dt;i++)
                {
                    var delta = target-Controls.Position;
                    if (delta.magnitude<3.6f) break;
                    bool horizontal = Mathf.Abs(delta.x)>Mathf.Abs(delta.y)*.55f;
                    bool vertical = Mathf.Abs(delta.y)>Mathf.Abs(delta.x)*.55f;
                    var state = new KeyboardState();
                    if (horizontal) state.Set(delta.x>0 ? Key.D : Key.A,true);
                    if (vertical) state.Set(delta.y>0 ? Key.W : Key.S,true);
                    if (delta.magnitude<Screen.height*Dt*2.35f) state.Set(Key.LeftShift,true);
                    InputSystem.QueueStateEvent(board,state);
                    Pump();
                }
                KeyFrame();
                Check((target-Controls.Position).magnitude<4 && Controls.Mode==WorkshopControls.Device.Keyboard,
                    $"Keyboard could not reach {part} at {target} from {Controls.Position}.");
            }

            void Command(Key key,GamepadButton button)
            {
                if (KeysOnly) KeyTap(key);
                else Press(button);
            }

            void SingleDeviceJob()
            {
                Command(Key.Escape,GamepadButton.Start);
                Check(manager.State==Session.Paused,"Single-device pause");
                Command(Key.DownArrow,GamepadButton.DpadDown);
                var gain = manager.Volume;
                Command(gain>.5f ? Key.LeftArrow : Key.RightArrow,gain>.5f ? GamepadButton.DpadLeft : GamepadButton.DpadRight);
                Check(!Mathf.Approximately(manager.Volume,gain),"Single-device slider");
                manager.SetVolume(gain);
                Command(Key.UpArrow,GamepadButton.DpadUp);
                Command(Key.Enter,GamepadButton.South);
                Check(manager.State==Session.Arrival && Rig.Mode==ViewMode.Room,"Single-device resume");
                Command(Key.L,GamepadButton.North);
                Check(!WorkshopLanguage.Russian,"Single-device language");
                Command(Key.L,GamepadButton.North);
                WaitFor(VisitStage.Knocking,22);
                Command(Key.Space,GamepadButton.West);
                WaitFor(VisitStage.Payment,7);
                DeviceAction(Part.Banknotes);
                WaitFor(VisitStage.Suspended,3);
                DeviceAction(Part.Watch);
                Check(Intro.delivery.Outcome==Handoff.CaughtCleanly,"Single-device catch");
                Write();
                DeviceAction(Part.Watch,0,1.3f);
                Expect(RepairStage.Unlatch);
                Command(Key.Equals,GamepadButton.RightShoulder);
                Check(Rig.Zoom > 0,"Single-device zoom");
                Command(Key.Minus,GamepadButton.LeftShoulder);
                DeviceAction(Part.Latch,0,1.3f);
                DeviceAction(Part.Driver);
                Command(Key.Q,GamepadButton.East);
                Check(!Hand.Busy,"Single-device cancel");
                Rest(.42f);
                DeviceAction(Part.Driver);
                DeviceAction(Part.LeftScrew,1.47f);
                DeviceAction(Part.Tray);
                Command(Key.Q,GamepadButton.East);
                Rest(.42f);
                DeviceMovement();
                DeviceAction(Part.Latch,0,2.4f);
                Expect(RepairStage.Complete);
                Check(Shift.Day.Orders[0].Ready,"Single-device did not complete the first order");
                Debug.Log($"[TLM] {Controls.Mode} alone. Pause, settings, hatch, catch, pocket repair, closure and storage passed.");
            }

            void OverlapButtons()
            {
                for (int i=0;i<.62f/Dt;i++) PadFrame();
                var start = Controls.Position;
                int downs = 0, ups = 0;
                for (int i=0;i<1.52f/Dt;i++)
                {
                    float t = i*Dt;
                    var physical = new MouseState {position=start}.WithButton(MouseButton.Left,t>=.17f && t<.9f);
                    var keys = t<.59f ? new KeyboardState(Key.E) : default;
                    var pad = new GamepadState {rightTrigger=t>=.32f && t<1.4f ? 1 : 0};
                    InputSystem.QueueStateEvent(board,keys);
                    InputSystem.QueueStateEvent(mouse,physical);
                    InputSystem.QueueStateEvent(controller,pad);
                    Pump();
                    if (delivered.Down) downs++;
                    if (delivered.Up) ups++;
                    Check(delivered.Held==(t<1.4f) && (Controls.Position-start).magnitude<.1f,"Mixed hold broke or jumped");
                }
                Check(downs==1 && ups==1 && Hand.Payload==Part.LeftScrew,"Mixed press fired twice or dropped the screw");
                Debug.Log("[TLM] E, mouse button and right trigger held in succession with overlaps produced exactly one press and release.");
            }
        }
    }
}
