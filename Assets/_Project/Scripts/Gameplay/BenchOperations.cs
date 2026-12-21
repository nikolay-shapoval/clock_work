using UnityEngine;

namespace LastMinute
{
    public sealed partial class RepairSequenceController
    {
        const float HoldDelay = .21f;
        // A fresh spring reaches the middle of the green band after about 960°.
        public float WindHoldSeconds { get; set; } = 2.8f;
        float steady, motionTravel, alignTime;
        float trimLoad, centreCooldown;
        int trimMark;
        bool circular;
        public bool MidGesture => Crystal.Moving || active != Part.None || watch.inspection.Dragging || watch.lid.Moving || Scratches.Active;
        public bool PartsSettling
        {
            get
            {
                if (Crystal.Spare.movable.Returning) return true;
                foreach (var item in scene.objects)
                    if (item.movable && item.id < Part.Remote && !WorkshopText.Tool(item.id) && item.movable.Returning)
                        return true;
                return false;
            }
        }

        public void PutBack()
        {
            if (hand.Payload != Part.None)
            {
                hand.Deposit(scene[hand.Payload].movable.home);
                grabbed = dragging = fromTurn = false;
                alignTime = 0;
            }
            else Cancel();
        }

        void Carry(PointerFrame input, float dt)
        {
            Part part = hand.Payload;
            SnapPoint point = scene.Nearest(part, input.Position, canPlace);
            bool inTray = point && point.destination == Part.Tray && scene[Part.Tray].contact.bounds
                .IntersectRay(scene.view.ScreenPointToRay(input.Position));
            bool close = point && (inTray || point.InReach(scene.view, input.Position));
            bool angle = close && point.Aligned(hand.Orientation);
            bool tryingToAlign = alignTime > 0;
            if (!close || angle || !input.Held || input.RightHeld) alignTime = 0;
            else if (!point.Aligned(hand.Orientation))
            {
                alignTime += dt;
                if (alignTime >= .14f)
                {
                    float error = point.AngularError(hand.Orientation);
                    hand.Rotate(-Mathf.Clamp(error,-142*dt,142*dt));
                    preview = point;
                    pointer = PointerIcon.Rotate;
                    if (point.Aligned(hand.Orientation)) Place(point);
                    return;
                }
            }
            bool release = input.Down || input.Up && (dragging || tryingToAlign && close) && !fromTurn;
            if (input.Up)
            {
                grabbed = dragging = fromTurn = false;
            }
            if (close && angle)
            {
                preview = point;
                pointer = PointerIcon.Valid;
                label = point.destination == Part.Tray ? "Set in tray" :
                    part == Part.SpareGear ? "Seat wheel" : "Place";
                if (release || input.Up) Place(point);
                return;
            }

            pointer = close || dragging ? PointerIcon.Invalid : PointerIcon.Hold;
            if (close)
            {
                pointer = PointerIcon.Rotate;
                bool clockwise = point.AngularError(hand.Orientation) < 0;
                label = clockwise ? "Scroll up to align" : "Scroll down to align";
                // A press starts assisted alignment. Judge the angle on release.
                if (!input.Up) return;
            }
            if (!release) return;
            if (close)
            {
                Deny("Rotate until the marks meet. Scroll or hold the right button and drag.");
                return;
            }

            // A missed click keeps the part in hand. A released drag drops it
            // safely back to its last committed position.
            if (input.Up)
            {
                if (part == Part.Bridge) hand.ReturnAll(true);
                else hand.Deposit(scene[part].movable.home, true);
            }
        }

        void Place(SnapPoint point)
        {
            Part part = hand.Payload;
            if (Crystal.Accepts(part,point.destination))
            {
                Crystal.Install();
                preview = null;
                grabbed = dragging = false;
                return;
            }
            if (!game.Place(part, point.destination)) return;
            hand.Deposit(point.Anchor,contact:point.destination == Part.Tray ? InTray : Seated);
            preview = null;
            grabbed = dragging = false;
            if (point.destination == Part.Tray)
            {
                // Place has already advanced the stage. Return the screwdriver after
                // the last screw, but keep the empty tweezers for the wheel.
                if (Stage == RepairStage.LiftBridge) hand.ReturnAll();
            }
            else if (WorkshopText.Screw(part))
            {
                Tell("Hold the screw and circle clockwise to tighten.");
            }
            else hand.ReturnAll();
        }

        void InTray(DraggableObject item)
        {
            Part part = item.GetComponent<Interactable>().id;
            bool screw = WorkshopText.Screw(part);
            if (screw) Effects.TrayContact(ScrewHead(part));
            else Effects.Glint(item.transform,part == Part.Bridge ? .45f : .235f,.18f,strength:.64f);
            Play(Cue.Tink,screw ? 1.22f : .84f);
        }

        // A raised head is well above the base of its interaction collider.
        Transform ScrewHead(Part id) => watch.screws[watch.screws[0].screw.id == id ? 0 : 1].head;

        void Seated(DraggableObject item)
        {
            Part part = item.GetComponent<Interactable>().id;
            if (WorkshopText.Screw(part))
            {
                Play(Cue.ScrewIn);
                Effects.Glint(ScrewHead(part),.084f,.16f);
                return;
            }
            bool wheel = part == Part.SpareGear;
            Play(wheel ? Cue.Seat : Cue.Bridge);
            cameraRig.Nudge(.045f);
            Effects.Glint(item.transform,wheel ? .235f : .45f);
            if (wheel)
            {
                watch.EngageWheel();
                Effects.Snap(item.transform,new Vector3(.03f,.065f,.045f),new Vector3(.58f,0,1),.18f);
            }
            else
                Effects.Snap(item.transform,new Vector3(.078f,.071f,0),Vector3.right,.15f);
        }

        void BeginTurn(Part id)
        {
            active = id;
            grabbed = dragging = false;
            motion.Reset();
            steady = motionTravel = 0;
            circular = false;
            turnAudio = wrongWay = 0;
            Play(Cue.Grip);
            if (id == Part.Arbor) Tell("Turn clockwise. Release in the green band.");
            else if (id == Part.Adjuster)
            {
                trimLoad = centreCooldown = 0;
                trimMark = Mathf.RoundToInt(game.Balance.Offset * CalibrationController.Divisions);
                hand.Roll = -game.Balance.ScrewAngle;
                Tell("Drag sideways until the needle stays in the green.");
            }
            else Tell(Stage == RepairStage.Fasten ? "Hold and circle clockwise." : "Hold and circle anticlockwise.");
        }

        void Manipulate(PointerFrame input, float dt)
        {
            focus = active;
            if (active == Part.Adjuster)
            {
                // A short swipe can deliver its last movement on release.
                if (input.Held || input.Up) Adjust(input,dt);
                if (input.Up || !input.Held) active = Part.None;
                return;
            }
            if (input.Up || !input.Held)
            {
                if (active == Part.Arbor) FinishWinding();
                active = Part.None;
                return;
            }
            Vector2 centre = scene.Centre(active);
            bool winding = active == Part.Arbor;
            bool clockwise = winding || Stage == RepairStage.Fasten;
            float change = motion.Sample(input.Position, centre, 9 * InteractionManager.UIScale)
                * (clockwise ? -1 : 1) * Mathf.Sqrt(cameraRig.Sensitivity);
            motionTravel += Mathf.Abs(change);
            if (motionTravel > 7) circular = true;
            if (!circular)
            {
                steady = input.Delta.sqrMagnitude < 9*InteractionManager.UIScale*InteractionManager.UIScale ? steady+dt : 0;
                // The ratchet still applies resistance. A circular gesture
                // disables the automatic turn for the rest of this press.
                float degreesPerSecond = winding ? 960f/Mathf.Max(.55f,WindHoldSeconds-HoldDelay) : 563f;
                change = steady > HoldDelay ? degreesPerSecond*dt : 0f;
            }
            if (change < 0) wrongWay -= change;
            else wrongWay = Mathf.Max(0, wrongWay - change);
            if (wrongWay > 62)
            {
                Tell(clockwise ? "The ratchet turns clockwise." : "Go anticlockwise to loosen it.", 2.1f);
                wrongWay = 0;
            }
            pointer = PointerIcon.Rotate;
            change = Mathf.Clamp(change, 0, 75);
            if (winding)
            {
                Wind(centre, change);
                return;
            }

            var screw = game.Assembly.Screw(active);
            float before = screw.Lift;
            bool done = game.Turn(active, change);
            float lift = screw.Lift;
            if ((before < .5f && lift >= .5f) || (before > .5f && lift <= .5f))
                Effects.Turn(ScrewHead(active),.078f,.043f,clockwise);
            hand.Roll += change * (clockwise ? -1 : 1);
            turnAudio += Mathf.Abs(lift - before);
            if (turnAudio >= .105f)
            {
                turnAudio -= .105f;
                Play(Cue.Turn, .96f + .18f * lift);
            }
            hints.TurnGuide(centre, clockwise ? 1 - lift : lift, clockwise,
                clockwise ? "CLOCKWISE" : "ANTICLOCKWISE", false);
            if (!done) return;
            Effects.Fastener(ScrewHead(active),clockwise);
            if (clockwise)
            {
                Play(Cue.Lock);
                if (Stage == RepairStage.Wind) hand.ReturnAll();
                else Remind();
            }
            else
            {
                Play(Cue.Unseat);
                hand.Lift(active);
                fromTurn = true;
                Tell("The screw is on the tip. Move it to the tray and click.");
            }
            active = Part.None;
        }

        void Wind(Vector2 centre, float change)
        {
            var spring = game.Spring;
            bool slipped = spring.Slipped;
            float turns = spring.Turns;
            game.Wind(change);
            if (!slipped)
            {
                // One passing reflection per revolution, including a partial wind
                // continued on a later press. The ratchet clicks much more often.
                if (!spring.Slipped && Mathf.FloorToInt(turns+.75f) != Mathf.FloorToInt(spring.Turns+.75f))
                    Effects.Turn(scene[Part.Barrel].transform,.235f,.04f,true);
                hand.Roll -= change;
                turnAudio += change;
                if (turnAudio > 28f)
                {
                    turnAudio %= 28;
                    Play(Cue.Ratchet, .74f + .76f * spring.Tension);
                    cameraRig.Nudge(.015f + spring.Tension * .033f);
                }
            }
            if (spring.Slipped && !slipped)
            {
                game.Statistics.Mistake();
                gauge.Slip();
                Effects.Turn(scene[Part.Barrel].transform,.235f,.04f,false);
                Play(Cue.Slip);
                cameraRig.Nudge(.13f);
                Tell("Too tight. Release the key and try again.");
            }
            hints.TurnGuide(centre, spring.Tension, true,
                spring.Slipped ? "TOO TIGHT" : spring.InRange ? "RELEASE" : "CLOCKWISE", spring.Slipped);
        }

        void FinishWinding()
        {
            bool slipped = game.Spring.Slipped;
            if (game.ReleaseKey())
            {
                Play(Cue.Lock);
                hand.ReturnAll();
                // Carry the first impulse from the barrel through the train.
                Effects.Glint(scene[Part.Barrel].transform,.323f,.22f);
                Effects.Glint(scene[Part.Centre].transform,.221f,.22f,.085f);
                Effects.Glint(scene[Part.SpareGear].transform,.235f,.22f,.15f);
                Effects.Glint(watch.balance,.265f,.29f,.22f);
            }
            else
            {
                Tell(slipped ? "The spring has eased. Wind a little further." :
                    "A little more. Hold and turn clockwise.");
            }
        }

        void Adjust(PointerFrame input, float dt)
        {
            pointer = PointerIcon.Slide;
            float amount = input.Delta.x * cameraRig.Sensitivity / Mathf.Max(105, Mathf.Min(Screen.width,Screen.height) * .34f);
            var balance = game.Balance;
            float before = balance.Offset;
            bool wasInTune = balance.InTune;
            game.Adjust(amount);
            float change = balance.Offset - before;
            hand.Roll = -balance.ScrewAngle;
            trimLoad = Mathf.Clamp(trimLoad * Mathf.Exp(-18 * dt) + change * 68, -6, 6);
            turnAudio -= dt;
            centreCooldown -= dt;

            // Five degrees per division on the enamel scale. The extra .2
            // prevents repeated clicks when the pointer rests between marks.
            float division = balance.Offset * CalibrationController.Divisions;
            bool stop = Mathf.Abs(balance.Offset) == 1 && change != 0;
            if (wasInTune != balance.InTune || stop || Mathf.Abs(division - trimMark) >= .7f)
            {
                trimMark = Mathf.RoundToInt(division);
                if (balance.InTune && !wasInTune && centreCooldown <= 0)
                {
                    Effects.Glint(watch.regulator,.074f,.17f);
                    Effects.Glint(watch.coil,.19f,.22f,.055f,.72f);
                    Play(Cue.OnRate,1.12f);
                    cameraRig.Nudge(.028f);
                    trimLoad = -Mathf.Sign(change) * 2.8f;
                    centreCooldown = .14f;
                    turnAudio = .06f;
                }
                else if (!balance.InTune && turnAudio <= 0)
                {
                    Play(Cue.Trim,stop ? .68f : wasInTune ? .80f : 1 + balance.Offset * .21f);
                    turnAudio = .052f;
                }
            }
            label = balance.InTune ? "Steady…" : balance.Offset < 0 ? "Slow  ·  slide right" : "Fast  ·  slide left";
        }
    }
}
