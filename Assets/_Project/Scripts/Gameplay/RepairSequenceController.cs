using System;
using UnityEngine;

namespace LastMinute
{
    /// <summary>Maps workshop gestures to legal repair operations. Both an ordinary
    /// click-pick-click and a continuous drag use the same interaction path.</summary>
    public sealed partial class RepairSequenceController : MonoBehaviour
    {
        public InteractionManager scene;
        public ToolController hand;
        public WorkbenchCameraController cameraRig;
        public PocketWatchController watch;
        public CalibrationUI gauge;
        public HintUI hints;
        public RadioController Radio { get; private set; }
        public PocketCrystalRepair Crystal { get; private set; }
        internal RepairEffects Effects { get; private set; }
        RemoteController remote;
        public TelevisionControls TVControls { get; private set; }
        public DeskLampController Lamp { get; private set; }
        public CoffeeController Coffee { get; private set; }
        public DeskScratchController Scratches { get; private set; }
        public event Action<Cue, float> Sound;
        GameProgressManager game;
        RepairStage Stage => game.Stage;
        readonly CircularMotion motion = new CircularMotion();
        Predicate<Part> filter;
        Func<Part, Part, bool> canPlace;
        Part focus, active, examining;
        SnapPoint preview;
        PointerIcon pointer;
        string label;
        float turnAudio, wrongWay, dwell, idle, rightTravel;
        Vector2 grabAt;
        bool grabbed, dragging, fromTurn, rightStarted, afterDiagnosis;
        public Part Focus => focus;
        public Part Active => active;
        public bool Aligning => preview != null;

        public void Initialize(GameProgressManager progress, RemoteController handset, TelevisionControls television)
        {
            Effects = new RepairEffects(transform);
            hand.ToolPicked += ToolLifted;
            game = progress;
            remote = handset;
            TVControls = television;
            filter = MayPick;
            canPlace = game.Allows;
            game.StageChanged += Enter;
            scene.Initialize();
            hand.PrepareLoupe();
            Radio = scene[Part.Radio].GetComponent<RadioController>();
            Lamp = scene[Part.LampSwitch].GetComponentInParent<DeskLampController>();
            Coffee = scene[Part.Coffee].GetComponentInParent<CoffeeController>();
            Scratches = Lamp.GetComponentInParent<DeskScratchController>();
            hints.Clear();
        }

        void ToolLifted(Part tool)
        {
            // Grip origins sit at the working ends. Keep the reflection on the
            // jaws, blade or key stem as the tool tilts towards the light.
            if (tool is Part.Tweezers or Part.Driver or Part.Key)
                Effects.Glint(scene[tool].transform,.23f,.22f,.035f,.67f);
        }

        void OnDestroy()
        {
            if (hand) hand.ToolPicked -= ToolLifted;
            Effects?.Dispose();
        }

        public void PresentRunning(float seconds) =>
            watch.hands.Set(Math.Floor(game.Balance.Beats)+Mathf.Max(0,seconds)*CalibrationController.BeatRate);

        public void PrepareCrystal(GameManager manager)
        {
            Crystal = new PocketCrystalRepair(manager);
            canPlace = (part,target) => game.Allows(part,target) || Crystal.Accepts(part,target);
        }

        void Play(Cue cue, float pitch = 1) => Sound?.Invoke(cue, pitch);

        void Tell(string text, float duration = 4.2f)
        {
            idle = 0;
            afterDiagnosis = false;
        }

        public void Remind() => Tell(WorkshopText.Instruction(game));

        void Enter(RepairStage stage)
        {
            watch.inspection.Centre();
            if (stage == RepairStage.Unlatch || stage == RepairStage.Diagnose || stage == RepairStage.Close ||
                stage == RepairStage.Closing) cameraRig.To(ViewMode.Watch);
            cameraRig.NormalSize();
            if (stage == RepairStage.Close)
            {
                Cancel();
                Play(Cue.Tuned);
                Effects.Glint(watch.balance,.265f,.35f);
                cameraRig.Nudge(.055f);
            }
            if (stage == RepairStage.Closing)
            {
                Cancel();
                hints.Clear();
                return;
            }
            if (stage == RepairStage.Unfasten && active == Part.None)
            {
                Tell("This gear cannot transfer movement correctly.", 3.3f);
                afterDiagnosis = true;
            }
            else Remind();
        }

        public void Step(PointerFrame input, float dt)
        {
            preview = null;
            pointer = PointerIcon.Default;
            label = null;
            focus = Part.None;
            hints.HideGuide();
            Crystal.Step(dt,Stage == RepairStage.Unlatch && cameraRig.Inspecting);
            if (Stage < RepairStage.Closing)
            {
                idle += dt;
                if (afterDiagnosis && idle > 3.65f) Remind();
                if (idle > 10 && active == Part.None) RemindHand();
                Handle(input, dt);
            }
            if (Stage == RepairStage.Extract && hand.Tool == Part.Tweezers &&
                hand.Payload == Part.None && focus == Part.DamagedGear)
                scene[Part.DamagedGear].feedback.Prompt = .95f;
            bool confirming = game.ConfirmingRate && hints.ShowingSlide;
            if (confirming || Stage == RepairStage.Regulate && game.Balance.InTune && hand.Tool == Part.Driver)
                pointer = PointerIcon.Slide;

            scene.Preview(preview);
            Transform lockPoint = Crystal.Moving ? Crystal.Lock : active != Part.None ? scene[active].focus : Scratches.Active ? Scratches.Tip : null;
            hand.Step(input.Position, lockPoint, preview, dt, Scratches.Active, active == Part.Adjuster ? trimLoad : 0);
            scene.Step(focus, dt);
            watch.Step(game, dt);
            if (watch.lid.JustClosed && Stage == RepairStage.Closing)
            {
                Effects.Snap(watch.lid.latch,new Vector3(.066f,.17f,0),Vector3.right,.18f);
                Crystal.Reflect();
                cameraRig.Nudge(.058f);
            }
            watch.inspection.Step(dt);
            gauge.Step(game, dt);
            cameraRig.Step(dt, Stage, hand.Busy, hand.Tool == Part.Loupe);
            if (Stage < RepairStage.Closing)
                hints.DrawPointer(input.Position, pointer, label, dt, CaptionClearance(),
                    string.IsNullOrEmpty(label) ? default : cameraRig.DialArea(),game.Balance,scene.DirectTouch,
                    active == Part.Adjuster);
        }

        float CaptionClearance()
        {
            // Keep captions below the actual footprint of a held part as the
            // camera moves in. A small screw needs less space than a lens.
            float scale = 1 / (1 - cameraRig.Zoom);
            if (hand.Tool == Part.Loupe) return 155 * scale;
            if (hand.Payload == Part.Bridge) return 155 * scale;
            if (hand.Payload == Part.SpareGear || hand.Payload == Part.DamagedGear) return 104 * scale;
            if (focus == Part.Watch && !cameraRig.Inspecting) return 178;
            return 51;
        }

        void RemindHand()
        {
            if (hand.Payload != Part.None && game.Allows(hand.Payload, Part.Tray))
                Tell("Carry it to the wooden parts tray on the right.");
            else if (hand.Payload == Part.SpareGear) Tell("Turn the wheel to match the two marks. Use the scroll wheel or right-drag.");
            else if (hand.Payload == Part.Bridge) Tell("Match both holes. Scroll or right-drag to turn the bridge.");
            else if (hand.Tool != Part.None && !WorkshopText.Suits(hand.Tool, Stage))
                Tell("Right-click to put the tool down.");
            else if (hand.Tool == Part.Loupe && Stage != RepairStage.Diagnose) Tell("Right-click to put the magnifying glass back.");
            else if (Stage == RepairStage.Regulate && hand.Tool == Part.Driver) Tell("Drag the small screw beside the balance. Centre the needle.");
            else if (cameraRig.Zoom > .09f) Tell("Scroll out or right-click to return to the bench.");
            else Remind();
        }

        void Handle(PointerFrame input, float dt)
        {
            if (!input.Held || hand.Tool != Part.Driver || active != Part.None) Scratches.Stop();
            if (Coffee.Drinking)
            {
                if (input.RightDown) Coffee.SetDown();
                return;
            }
            if (input.RightDown && remote.Held)
            {
                remote.Step(input,scene.view,Part.None,dt);
                rightStarted = false;
                return;
            }
            if (input.RightDown)
            {
                rightTravel = 0;
                rightStarted = true;
            }
            if (input.RightHeld && rightStarted && hand.Payload != Part.None && active == Part.None)
            {
                rightTravel += input.Delta.magnitude;
                if (rightTravel > 7 * InteractionManager.UIScale)
                    hand.Rotate(input.Delta.x * cameraRig.Sensitivity / InteractionManager.UIScale);
            }
            if (input.RightUp && rightStarted)
            {
                rightStarted = false;
                if (rightTravel <= 7 * InteractionManager.UIScale || hand.Payload == Part.None || active != Part.None)
                {
                    if (hand.Busy || active != Part.None)
                    {
                        Cancel();
                        Play(Cue.Return);
                        Remind();
                    }
                    else
                    {
                        watch.inspection.Centre();
                        watch.inspection.Release();
                        cameraRig.To(cameraRig.Mode == ViewMode.Bench ? ViewMode.Room : ViewMode.Bench);
                    }
                    return;
                }
            }
            if (active == Part.None && input.Scroll != 0 && cameraRig.Mode != ViewMode.Room)
            {
                if (hand.Payload != Part.None) hand.Rotate(12f * input.Scroll);
                else cameraRig.Scroll(input.Scroll);
            }

            if (watch.lid.Moving || Crystal.Moving) return;
            if (input.Up || !input.Held) watch.inspection.Release();
            if (watch.inspection.Dragging)
            {
                watch.inspection.Drag(input.Delta, cameraRig.Sensitivity);
                pointer = PointerIcon.Rotate;
                return;
            }
            if (active != Part.None)
            {
                Manipulate(input, dt);
                return;
            }

            if (grabbed && (input.Position - grabAt).magnitude > 12 * InteractionManager.UIScale) dragging = true;
            if (hand.Payload != Part.None)
            {
                Carry(input,dt);
                return;
            }
            var hit = scene.Pick(input.Position, filter);
            focus = hit ? hit.id : Part.None;
            remote.Step(input,scene.view,focus,dt);
            if (cameraRig.Mode == ViewMode.Room && !hand.Busy && TVControls.Touch(input,focus,scene.view))
            {
                pointer = PointerIcon.Rotate;
                return;
            }
            if (Scratches.Scrape(input,scene,hand,focus,dt))
            {
                pointer = PointerIcon.Hold;
                return;
            }
            if (RemoteController.IsRemote(focus))
            {
                pointer = focus == Part.Remote ? PointerIcon.Grab : PointerIcon.Inspect;
                return;
            }

            if (hand.Tool != Part.None)
                UseTool(input, dt);
            else
                BareHand(input, hit);
            if (input.Up) grabbed = dragging = false;
        }

        public void Cancel(bool drop = false)
        {
            if (remote.Held) remote.PutAway();
            Coffee.SetDown();
            hand.ReturnAll(drop);
            ReleaseGesture();
        }

        // Cut only the in-flight gesture on a device change or pause. A part
        // already on the tip can still be placed using the next device.
        public void ReleaseGesture()
        {
            Scratches.Stop();
            if (active == Part.Arbor) game.Spring.Cancel();
            scene.Preview(null);
            active = examining = Part.None;
            grabbed = dragging = fromTurn = rightStarted = false;
            watch.inspection.Release();
            motion.Reset();
            dwell = wrongWay = turnAudio = alignTime = 0;
        }

        void StartGrab(PointerFrame input)
        {
            alignTime = 0;
            grabbed = true;
            dragging = false;
            fromTurn = false;
            grabAt = input.Position;
            idle = 0;
            watch.inspection.Centre();
        }

        void Deny(string message)
        {
            game.Statistics.Mistake();
            Play(Cue.Reject);
            Tell(message, 3);
        }
    }
}
