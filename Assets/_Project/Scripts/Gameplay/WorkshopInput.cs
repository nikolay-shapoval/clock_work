using UnityEngine;

namespace LastMinute
{
    public sealed partial class RepairSequenceController
    {
        internal bool MayPick(Part id)
        {
            if (id == Part.Crystal || id == Part.Cover && Stage == RepairStage.Unlatch)
                return Stage == RepairStage.Unlatch && Crystal.Pickable(id,hand.Tool);
            if (id >= Part.MatEdge) return false;
            if (id == hand.Tool || id == hand.Payload) return false;
            if (TelevisionControls.IsControl(id)) return !hand.Busy && cameraRig.Mode == ViewMode.Room;
            if (id == Part.LampSwitch || id == Part.Coffee || id == Part.Ashtray || RadioController.IsControl(id))
                return !hand.Busy && cameraRig.AtBench;
            if (RemoteController.IsRemote(id))
                return !hand.Busy && cameraRig.Mode == ViewMode.Room;
            if (WorkshopText.Tool(id)) return true;
            if (Stage == RepairStage.Examine) return id == Part.Watch;
            if (id == Part.Watch) return !hand.Busy;
            if (id == Part.Latch) return !hand.Busy && (Stage == RepairStage.Unlatch && !Crystal.Pending ||
                Stage == RepairStage.Close);
            if (id == Part.Cover) return Stage == RepairStage.Close;
            if (Stage == RepairStage.Unlatch || Stage >= RepairStage.Close) return false;

            if (hand.Tool == Part.Loupe) return WorkshopText.CanMagnify(id) ||
                (id == Part.Bridge && !game.Assembly.BridgeInstalled);
            if (hand.Tool == Part.Driver) return Stage == RepairStage.Regulate ? id == Part.Adjuster : WorkshopText.Screw(id);
            if (hand.Tool == Part.Tweezers)
                return id == Part.DamagedGear && Stage == RepairStage.Extract ||
                    id == Part.SpareGear && Stage == RepairStage.Replace ||
                    id == Part.Bridge && (Stage == RepairStage.LiftBridge || Stage == RepairStage.RefitBridge);
            if (hand.Tool == Part.Key) return id == Part.Arbor;
            if (id == Part.Arbor || id == Part.Adjuster) return id == Part.Arbor ?
                Stage == RepairStage.Wind : Stage == RepairStage.Regulate;
            if (Stage == RepairStage.Diagnose) return WorkshopText.Wheel(id);
            if (id == Part.Bridge) return Stage == RepairStage.LiftBridge ||
                Stage == RepairStage.RefitBridge || !game.Assembly.BridgeInstalled;
            if (WorkshopText.Screw(id)) return Stage == RepairStage.Unfasten || Stage == RepairStage.Fasten;
            if (id == Part.SpareGear || id == Part.DamagedGear)
                return Stage == RepairStage.Extract || Stage == RepairStage.Replace;
            return false;
        }

        void BareHand(PointerFrame input, Interactable hit)
        {
            if (!hit) return;
            label = hit.label;
            pointer = hit.movable ? PointerIcon.Grab : PointerIcon.Inspect;
            if (RadioController.IsControl(focus))
            {
                pointer = PointerIcon.Rotate;
                label = Radio.Touch(focus,input,scene.DirectTouch);
                return;
            }
            if (focus == Part.Watch && cameraRig.Inspecting) label = "Drag to turn  ·  Scroll to zoom";
            if (focus == Part.Cover) label = "Close the cover";
            if (focus == Part.Latch) label = Stage == RepairStage.Close ? "Close the cover" : "Open the latch";
            if (focus == Part.DamagedGear && Stage == RepairStage.Diagnose) label = "Fourth wheel";
            if (!input.Down) return;

            if (focus == Part.Ashtray)
            {
                hit.GetComponent<AshtrayController>().Extinguish();
            }
            else if (focus == Part.Coffee) Coffee.Drink();
            else if (focus == Part.LampSwitch) Lamp.Toggle();
            else if (focus == Part.Watch)
            {
                cameraRig.To(ViewMode.Watch);
                if (game.Examine(Part.Watch)) Play(Cue.Pick);
                else Remind();
                watch.inspection.Begin();
            }
            else if (focus == Part.Crystal)
            {
                hand.Lift(focus);
                Effects.Lift(Crystal.Spare.transform,.86f);
                StartGrab(input);
                Play(Cue.Pick);
            }
            else if (focus == Part.Latch || focus == Part.Cover)
            {
                bool close = Stage == RepairStage.Close;
                if (game.Examine(focus))
                {
                    // CoverClose includes the entire hinge movement before the snap.
                    Play(close ? Cue.Close : Cue.Open);
                    if (!close) Effects.Glint(watch.lid.latch,.14f,.18f);
                }
            }
            else if (WorkshopText.Tool(focus))
            {
                if (focus != Part.Driver && focus != Part.Loupe && !(focus == Part.Tweezers && Crystal.NeedsTweezers) &&
                    (Stage < RepairStage.Diagnose || Stage >= RepairStage.Close)) Remind();
                else Equip(focus, input);
            }
            else if (focus == Part.Bridge && (Stage == RepairStage.LiftBridge || Stage == RepairStage.RefitBridge))
            {
                // Lifting the bridge requires the player to pick up the tweezers.
                pointer = PointerIcon.Inspect;
            }
            else if (focus == Part.SpareGear && Stage == RepairStage.Replace) TakeWheel(input);
            else if (focus == Part.DamagedGear && Stage == RepairStage.Extract)
                Deny("Use the tweezers. The teeth are fragile.");
            else if (WorkshopText.Screw(focus))
                Deny("These screws need the screwdriver.");
            else if (Stage == RepairStage.Diagnose)
            {
                cameraRig.To(ViewMode.Watch);
                watch.inspection.Begin();
                Tell("Look through the magnifying glass.");
            }
            else Remind();
        }

        void Equip(Part tool, PointerFrame input)
        {
            hand.Equip(tool);
            StartGrab(input);
            if (tool == Part.Loupe)
            {
                watch.inspection.Centre();
                watch.inspection.Release();
            }
            examining = Part.None;
            dwell = 0;
            if (!cameraRig.Inspecting && (tool != Part.Driver || (Stage >= RepairStage.Diagnose && cameraRig.Mode != ViewMode.Room))) cameraRig.To(ViewMode.Watch);
            if (tool != Part.Loupe && !WorkshopText.Suits(tool, Stage))
            {
                Remind();
                return;
            }
            switch (tool)
            {
                case Part.Loupe: Tell("Pass the glass slowly over each wheel."); break;
                case Part.Driver:
                    Tell(Stage == RepairStage.Fasten ? "Lift a screw from the tray with the tip." :
                        "Set the tip on a screw. Hold and circle anticlockwise."); break;
                case Part.Key: Tell("Hold over the square arbor. Turn clockwise into the green."); break;
                case Part.Tweezers: Tell("Pinch the wheel at its centre. Lift it away."); break;
            }
        }

        void UseTool(PointerFrame input, float dt)
        {
            pointer = PointerIcon.Hold;
            if (WorkshopText.Tool(focus))
            {
                label = scene[focus].label;
                if (input.Down) Equip(focus, input);
                return;
            }
            if (hand.Tool == Part.Loupe)
            {
                InspectThroughGlass(dt);
                return;
            }

            bool engage = input.Down || (grabbed && dragging && input.Held);
            if (hand.Tool == Part.Tweezers && focus == Part.Cover && Crystal.NeedsTweezers)
            {
                pointer = PointerIcon.Grab;
                if (engage) Crystal.Remove();
                return;
            }
            if (hand.Tool == Part.Tweezers && focus == Part.Bridge &&
                (Stage == RepairStage.LiftBridge || Stage == RepairStage.RefitBridge))
            {
                pointer = PointerIcon.Grab;
                if (engage) TakeBridge(input);
                return;
            }
            if (hand.Tool == Part.Driver && WorkshopText.Screw(focus))
            {
                var screw = game.Assembly.Screw(focus);
                if (game.Loosening && !screw.InTray && screw.Loose ||
                    Stage == RepairStage.Fasten && screw.InTray)
                {
                    pointer = PointerIcon.Grab;
                    label = "Lift screw";
                    if (engage)
                    {
                        hand.Lift(focus);
                        Effects.Lift(ScrewHead(focus),.084f);
                        StartGrab(input);
                        Play(Cue.Grip);
                        Tell(Stage == RepairStage.Fasten ? "Place it in an empty hole." : "Take it to the parts tray.");
                    }
                    return;
                }
                if (!screw.InTray && (game.Loosening || Stage == RepairStage.Fasten && !screw.Tight))
                {
                    pointer = PointerIcon.Rotate;
                    label = game.Loosening ? "Hold and turn anticlockwise" : "Hold and turn clockwise";
                    if (engage) BeginTurn(focus);
                    return;
                }
            }
            if (hand.Tool == Part.Tweezers &&
                (focus == Part.DamagedGear && Stage == RepairStage.Extract ||
                 focus == Part.SpareGear && Stage == RepairStage.Replace))
            {
                pointer = PointerIcon.Grab;
                label = focus == Part.DamagedGear ? "Lift the damaged wheel" : "Take the spare";
                if (engage) TakeWheel(input);
                return;
            }
            if (hand.Tool == Part.Key && focus == Part.Arbor && Stage == RepairStage.Wind)
            {
                pointer = PointerIcon.Rotate;
                label = "Hold and wind clockwise";
                if (engage) BeginTurn(focus);
                return;
            }
            if (hand.Tool == Part.Driver && focus == Part.Adjuster && Stage == RepairStage.Regulate)
            {
                pointer = PointerIcon.Slide;
                label = "Hold and drag left or right";
                if (engage) BeginTurn(focus);
                return;
            }
            if (input.Down) Deny(WorkshopText.Instruction(game));
        }

        void InspectThroughGlass(float dt)
        {
            if (examining != focus)
            {
                dwell = 0;
                examining = focus;
            }
            if (!WorkshopText.CanMagnify(focus) && focus != Part.Bridge) return;
            float before = dwell;
            dwell += dt;
            if (dwell >= .27f) label = WorkshopText.Observation(focus);
            if (before < .27f && dwell >= .27f)
            {
                game.Statistics.Examine();
                Play(Cue.Find, .85f);
            }
            if (focus != Part.DamagedGear || Stage != RepairStage.Diagnose || dwell < 1.48f) return;
            game.Examine(focus);
            Effects.Glint(scene[focus].transform,.235f,.31f);
            cameraRig.Nudge(.055f);
            Play(Cue.Find);
            hand.ReturnAll();
            examining = Part.None;
        }

        void TakeWheel(PointerFrame input)
        {
            hand.Lift(focus);
            Effects.Lift(scene[focus].transform,.235f);
            if (focus == Part.DamagedGear)
                Effects.Snap(scene[focus].transform,new Vector3(.045f,.052f,-.016f),new Vector3(1,0,-.45f),.14f);
            StartGrab(input);
            Play(Cue.Extract);
            Tell(focus == Part.SpareGear ? "Match the marks. Scroll or right-drag to rotate." :
                "Set the damaged wheel in the parts tray.");
        }

        void TakeBridge(PointerFrame input)
        {
            hand.Lift(Part.Bridge);
            Effects.Lift(scene[Part.Bridge].transform,.45f);
            StartGrab(input);
            Play(Cue.Lift);
        }
    }
}
