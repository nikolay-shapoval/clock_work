using UnityEngine;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        sealed partial class MousePath
        {
            void Hold(Vector2 point,float seconds)
            {
                Step(point);
                Step(point,true,true);
                for (int i=0;i<seconds/Dt;i++) Step(point,held:true);
                Step(point,up:true);
            }

            void PickBridgeByEye(int end)
            {
                var beam = Scene[Part.Bridge].transform.Find("Polished bridge");
                var errors = Game.Statistics.Mistakes;
                for (int i = 0; i < 2; i++)
                {
                    var eye = beam.Find("Eye " + i);
                    for (int degrees = 0; degrees < 360; degrees += 10)
                    {
                        float angle = degrees * Mathf.Deg2Rad;
                        var rim = new Vector3(.085f * Mathf.Cos(angle), .038f, .085f * Mathf.Sin(angle));
                        Step(Scene.Project(eye.TransformPoint(rim)));
                        Check(Sequence.Focus == Part.Bridge && Hand.Payload == Part.None,
                            $"Bridge eye {i} at {degrees} degrees in {Game.Stage} hit {Sequence.Focus} or grabbed on hover");
                    }
                }
                var target = beam.Find("Eye " + end);
                var edge = target.localPosition.normalized * .1f + Vector3.up * .038f;
                Click(Scene.Project(target.TransformPoint(edge)));
                Check(Hand.Payload == Part.Bridge && Game.Statistics.Mistakes == errors,
                    $"Failed to grip the outside of bridge eye {end} in {Game.Stage}");
            }

            public void HoldRepair(bool bridgeWithTweezers = false)
            {
                Click(Part.Watch);
                Rest(1.35f);
                Click(Part.Latch);
                Rest(1.13f);
                Check(Scene[Part.Driver].feedback.Prompt > .35f,"Required screwdriver unlit");
                Click(Part.Driver);
                var screwPoint = At(Part.LeftScrew);
                Step(screwPoint,true,true);
                for (int i=0;i<.31f/Dt;i++) Step(screwPoint,held:true);
                bool callerWaiting = Intro.Waiting;
                Step(screwPoint+Vector2.right*18,held:true,rightDown:true);
                Check(!Hand.Busy,"Right press during screwdriver use did not put it down");
                Step(last,up:true,rightUp:true);
                Rest(.4f);
                if (callerWaiting)
                {
                    Check(Rig.Mode == ViewMode.Room,"Back did not show the waiting caller");
                    Click(Part.Watch);
                    Rest(1.15f);
                }
                Check(Rig.Mode == ViewMode.Watch && Scene[Part.Driver].feedback.Prompt > .35f,
                    "Returning the driver changed the camera or lost the prompt");
                Click(Part.Driver);
                Hold(At(Part.LeftScrew),.57f);
                float left = Game.Assembly.Screw(Part.LeftScrew).Lift;
                Check(left>.1f && left<1,"Partial lift");
                Click(At(Part.MatEdge));
                Check(!Hand.Busy,"Mat edge did not release tool");
                Click(Part.Driver);
                foreach(var screw in new[]{Part.LeftScrew,Part.RightScrew})
                {
                    Hold(At(screw),1.42f);
                    Check(Hand.Payload==screw,"One-button screw lift");
                    Click(At(Part.Tray));
                    Rest(.42f);
                }
                Expect(RepairStage.LiftBridge);
                if (!bridgeWithTweezers)
                {
                    Check(!Hand.Busy && Scene[Part.Tweezers].feedback.Prompt == 0,"Removing the bridge suggested a required tool");
                    PickBridgeByEye(0);
                    Check(Hand.Tool == Part.None,"Lifting the bridge equipped tweezers");
                    Click(At(Part.Tray));
                    Rest(.42f);
                    Expect(RepairStage.Extract);
                    Check(!Hand.Busy && Scene[Part.Tweezers].feedback.Prompt > .35f,"Wheel extraction needs tweezers");
                    Click(Part.DamagedGear);
                    Check(!Hand.Busy && Game.Assembly.Gear != GearState.Empty,"Bare hand extracted the damaged wheel");
                }
                // The tweezers rest beside the back rim of the mat. In the
                // seated view their visible upper jaw projects onto the rim,
                // where a click formerly triggered the camera's Back action.
                Rig.To(ViewMode.Bench);
                Rest(1.15f);
                var tweezers = (BoxCollider)Scene[Part.Tweezers].contact;
                var jaw = tweezers.transform.TransformPoint(tweezers.center+Vector3.right*.075f);
                var jawPoint = Scene.Project(jaw);
                var matPoint = Scene.OnPlane(jawPoint,.067f);
                Check(matPoint.z >= 1.67f && jawPoint.x >= 0 && jawPoint.x < Screen.width &&
                    jawPoint.y >= 0 && jawPoint.y < Screen.height,"Tweezers regression was not on the visible mat rim");
                Click(jawPoint);
                Check(Hand.Tool == Part.Tweezers && Rig.Mode == ViewMode.Watch,
                    "Clicking the tweezers activated the camera's Back action");
                Rest(.95f);
                if (bridgeWithTweezers)
                {
                    PickBridgeByEye(0);
                    Click(At(Part.Tray));
                }
                Rest(bridgeWithTweezers ? 2.5f : 1.55f);
                Check(Hand.Tool == Part.Tweezers && Hand.Payload == Part.None &&
                    Scene[Part.DamagedGear].feedback.Prompt == 0,"Tweezers returned, grabbed the wheel or guided too early");
                Rest(1.3f);
                Check(Scene[Part.DamagedGear].feedback.Prompt > .3f,"Stalled extraction did not reveal the wheel");
                Shot("IdleWheel");
                Click(Part.DamagedGear);
                Check(Hand.Payload == Part.DamagedGear && Scene[Part.DamagedGear].feedback.Prompt == 0,
                    "Wheel was not lifted manually or stayed lit during carry");
                CheckLift(Scene[Part.DamagedGear].transform);
                Click(At(Part.Tray));
                Rest(.63f);
                Expect(RepairStage.Replace);
                Supply(Drawer.Axles);
                int mistakes = Game.Statistics.Mistakes;
                int seats = 0;
                void OnContact(Cue cue, float pitch)
                {
                    if (cue != Cue.Seat && cue != Cue.Bridge) return;
                    var part = Scene[cue == Cue.Seat ? Part.SpareGear : Part.Bridge].movable;
                    Check(!part.Returning && Vector3.Distance(part.transform.position,part.home.position)<.001f,
                        "A contact cue preceded the part");
                    seats++;
                }
                Sequence.Sound += OnContact;
                Click(Part.SpareGear);
                Hold(Seat(Part.Spindle),.96f);
                Expect(RepairStage.RefitBridge);
                Rest();
                if (bridgeWithTweezers)
                {
                    Click(Part.Driver);
                    Rest(.35f);
                    Check(Scene[Part.Tweezers].feedback.Prompt > .85f && Scene[Part.Bridge].feedback.Prompt == 0,
                        "Wrong tool should emphasize the tweezers first");
                    Click(Part.Tweezers);
                }
                else
                {
                    Click(Part.Bridge);
                    Check(Hand.Payload == Part.Bridge && Hand.Tool == Part.None,"Could not pick up bridge directly from tray");
                    Click(At(Part.MatEdge));
                    Rest();
                    Check(!Hand.Busy && !Game.Assembly.BridgeInstalled,"Cancelled bridge did not return to tray");
                }
                Rest(3.9f);
                Check(Scene[Part.Bridge].feedback.Prompt > .3f && Scene[Part.Tweezers].feedback.Prompt == 0,
                    "Stalled reassembly should highlight only the bridge");
                Shot("IdleBridge");
                PickBridgeByEye(1);
                Check(Hand.Tool == (bridgeWithTweezers ? Part.Tweezers : Part.None),"Picking up the bridge switched tools");
                Hold(Seat(Part.Bridge),1.03f);
                Expect(RepairStage.Fasten);
                Debug.Log("[TLM] Bridge removed and refitted " + (bridgeWithTweezers ? "with tweezers." : "by hand."));
                Rest();
                Sequence.Sound -= OnContact;
                Check(seats == 2 && Game.Statistics.Mistakes == mistakes,"False reject or missing seat during alignment");
                Click(Part.Driver);
                foreach (Part id in new[]{Part.LeftScrew,Part.RightScrew})
                {
                    Click(id);
                    Click(Seat(id==Part.LeftScrew?Part.LeftHole:Part.RightHole));
                    Rest();
                    Hold(At(id),1.14f);
                    Rest();
                }
                Expect(RepairStage.Wind);
                Shot("WindingGlow");
                Click(Part.Key);
                Rest();
                Hold(At(Part.Arbor),2.82f);
                Expect(RepairStage.Regulate);
                Rest();
                Click(Part.Driver);
                Rest();
                var start = At(Part.Adjuster);
                var end = start+Vector2.right*(Mathf.Max(105,Screen.height*.34f)*.77f);
                int clicks = 0, centres = 0, locks = 0;
                void Feedback(Cue cue, float pitch)
                {
                    if (cue == Cue.Trim) clicks++;
                    if (cue == Cue.OnRate) centres++;
                    if (cue == Cue.Tuned) locks++;
                }
                Sequence.Sound += Feedback;
                Step(start,true,true);
                Step(start,held:true);
                var needle = Sequence.hints.cursor.transform.Find("Calibration needle").GetComponent<UnityEngine.UI.Image>();
                Check(Sequence.hints.ShowingSlide && needle.rectTransform.anchoredPosition.x < 0,
                    "Calibration cursor does not show the slow offset");
                Shot("CalibrationArrow");
                var forward = Sequence.hints.cursor.sprite;
                int steps = Mathf.RoundToInt(.48f/Dt);
                for (int i=1;i<=steps;i++) Step(Vector2.Lerp(start,end,i/(float)steps),held:true);
                Check(clicks >= 3 && clicks <= 10 && centres == 1,"Missing or overlapping regulator clicks");
                for (int i=0;i<.67f/Dt;i++) Step(end,held:true);
                Check(centres == 1 && Game.Balance.SettledBeats > 0,"Repeated centre contact or missing strike");
                var fast = start+(end-start)/.77f;
                Step(fast,held:true);
                Check(needle.rectTransform.anchoredPosition.x > 0,"Calibration needle did not move to the fast side");
                Check(Sequence.hints.cursor.sprite != forward && Game.Balance.SettledBeats == 0,
                    "Overshoot did not reverse the guide or clear the strikes");
                Shot("CalibrationFast");
                Step(end,up:true);
                Check(Game.Balance.InTune && needle.color == Sequence.hints.mint &&
                    Mathf.Abs(needle.rectTransform.anchoredPosition.x) < .1f,"Calibration cursor did not show the target");
                Shot("CalibrationCentred");
                Rest(1.05f);
                var settling = (RectTransform)Sequence.hints.cursor.transform.Find("Calibration settling");
                Check(Sequence.hints.ShowingSlide && settling.gameObject.activeSelf && settling.childCount == 4,
                    "Calibration feedback disappeared during settling");
                Shot("CalibrationBeats");
                for (int i=0;i<1.1f/Dt && Game.Stage == RepairStage.Regulate;i++) Step(end);
                Expect(RepairStage.Close);
                Check(centres == 2 && locks == 1 && Game.Balance.SettledBeats == 4 &&
                    Sequence.hints.ShowingSlide,"Missing fourth strike or wrong number of feedback events");
                Shot("CalibrationLock");
                Sequence.Sound -= Feedback;
                Rest(.55f);
                Check(!Sequence.hints.ShowingSlide && !Sequence.gauge.instrument.activeSelf,"Guide stuck after lock");
                Shot("CalibrationGlow");
                Click(Part.Loupe);
                Check(Hand.Tool == Part.Loupe,"Loupe unavailable after calibration");
                Cancel();
                if (Rig.Mode != ViewMode.Watch)
                {
                    Rest(.8f);
                    Click(Part.Watch);
                    Rest(1.1f);
                }
                Finish();
                Debug.Log("[TLM] Stationary hold, automatic alignment, winding and calibration checked.");
            }

            public void ParkOpenPocket()
            {
                // Reachable with the pointer at high zoom, even if the brass ruler is out of frame.
                Vector2 edge = new Vector2(Screen.width*.5f,Screen.height*.024f);
                Tap(Part.LampSwitch);
                Check(!Sequence.Lamp.Power && !Intro.television.Power,"Desk power fixture");
                Click(Part.Watch);
                Rest(1.3f);
                Click(Part.Latch);
                Rest(1.04f);
                Click(Part.Driver);
                Hold(At(Part.LeftScrew),1.46f);
                Click(At(Part.Tray));
                Rest(.56f);
                Hold(At(Part.RightScrew),.63f);
                float right = Game.Assembly.Screw(Part.RightScrew).Lift;
                Check(right>.05f && right<.9f && Hand.Tool==Part.Driver,"Partial turn");
                WaitFor(VisitStage.Knocking,26);
                Check(Rig.Mode==ViewMode.Watch && Hand.Tool==Part.Driver,"Knock took the screwdriver");
                Step(last,rightDown:true);
                Step(last,rightUp:true);
                Rest(1.14f);
                Check(!Hand.Busy && Rig.Mode == ViewMode.Room,"Back must show the window and return the tool");
                Tap(Part.Handle);
                WaitFor(VisitStage.Offer,6);
                Tap(Part.Offer);
                Write();
                Check(Current.Pocket && Rig.Inspecting,"Intake stole the active job or camera");
                Click(edge);
                Rest(1.24f);
                Tap(Part.Ledger,1.08f);
                Tap(Part.Row2,1.98f);
                Check(Current.Client==Client.Nina && !Intro.television.Power && !Sequence.Lamp.Power,
                    "Switching reset a device");
                Tap(Part.Workpiece,1.01f);
                Tap(Part.Tweezers,.21f);
                Tap(Part.Fault);
                Supply(Drawer.Springs);
                Tap(Part.Tweezers,.21f);
                Tap(Part.Insert,.27f);
                Click(edge);
                Rest(.39f);
                Check(!Current.Kit.Holding && Current.Kit.StepId==JobStep.TakeSpare,"Dropped spare");
                Check(Hand.Tool == Part.Tweezers,"Cancelling a pin placement dropped the tool");
                Click(edge);
                Check(!Hand.Busy && Rig.Mode == ViewMode.Work,"Returning the tweezers moved the camera");
                Click(edge);
                Rest(1.17f);
                Tap(Part.Box1,2.4f);
                var screw = Scene[Part.LeftScrew].movable;
                Check(Current.Pocket && Game.Assembly.Screw(Part.LeftScrew).InTray &&
                    screw.transform.parent==screw.home && screw.gameObject.activeInHierarchy &&
                    Mathf.Approximately(Game.Assembly.Screw(Part.RightScrew).Lift,right) && Rig.Inspecting,
                    "Pocket watch did not retain the exact tray, lift and view");
                Shot("Parked");
                Click(Part.Driver);
                Hold(At(Part.RightScrew),1.4f);
                Click(At(Part.Tray));
                Rest(.42f);
                Click(Part.Tweezers);
                Click(Part.Bridge);
                Click(At(Part.Tray));
                Rest(.42f);
                Check(Hand.Tool == Part.Tweezers,"Lost tweezers at the tray after switching orders");
                Click(Part.DamagedGear);
                Click(At(Part.Tray));
                Rest(1.3f);
                Tap(Part.Screws,1.35f);
                Tap(Part.ScrewSupply,.45f);
                Check(!Current.HasSpare,"Wrong stock with lamp off");
                Tap(Part.Screws,1.13f);
                Supply(Drawer.Axles);
                Check(!Sequence.Lamp.Power && Current.HasSpare,"Wheel is inaccessible in the dark");
                Debug.Log("[TLM] Parked open pocket watch, partial screw, spare recovery and unlit drawers checked.");
            }

            public void VisitorVisual()
            {
                foreach (var profile in Shift.profiles)
                    if (profile.portrait)
                    {
                        Check(!profile.portrait.transform.Find("Handkerchief") &&
                            !profile.portrait.transform.Find("Newspaper"),"A visitor still has a wrapping");
                    }
                Window(Client.Nina);
                WaitFor(VisitStage.Offer,6);
                Rest(.6f);
                Shot("NinaSilhouette");
                Tap(Part.Offer);
                Write();
                Check(Current.Client == Client.Nina && Current.Recorded,"Direct watch intake failed");
                Debug.Log("[TLM] Visitors have no wrapping; Nina presents and registers her watch directly.");
            }

            public void GuestProps()
            {
                Window(Client.Gagik);
                WaitFor(VisitStage.Payment,7);
                Rest(.5f);
                bool power = Intro.television.Power;
                Tap(Part.TVPower,.38f);
                Check(Intro.television.Power != power,"TV unavailable during the visit");
                bool lamp = Sequence.Lamp.Power;
                Tap(Part.LampSwitch,.38f);
                Check(Sequence.Lamp.Power != lamp,"Lamp unavailable during the visit");
                Tap(Part.Ashtray,.3f);
                Check(Intro.ashtray.Out,"Cigarette unavailable during the visit");
                int sips = Sequence.Coffee.Sips;
                Tap(Part.Coffee,1.87f);
                Check(Sequence.Coffee.Sips == sips+1,"Coffee unavailable during the visit");
                Tap(Part.VolumeUp,.9f);
                Check(Intro.remote.Held,"Remote unavailable during the visit");
                Tap(Part.Power,.38f);
                Check(Intro.television.Power == power,"Remote did not control TV during the visit");
                Step(last,rightDown:true);
                Step(last,rightUp:true);
                Rest(.4f);
                Check(!Intro.remote.Held && Intro.Stage == VisitStage.Payment &&
                    !Intro.payment.Accepted,"An optional prop advanced or blocked payment");
                Tap(Part.Banknotes);
                WaitFor(VisitStage.Suspended,3);
                Tap(Part.Watch);
                Write();
                Check(Current.Pocket,"Repair did not start after optional interactions");
                Debug.Log("[TLM] TV, lamp, cigarette, coffee, remote and handoff checked during a live visitor.");
            }

            public void QuickIteration()
            {
                Rest(1.15f);
                Check(!Scene[Part.Note] && !Scene[Part.Landing],"Removed objects are still interactive");
                Tap(Part.Driver,.18f);
                Step(last+Vector2.right*24,rightDown:true);
                Check(!Hand.Busy,"Desk screwdriver did not return");
                Step(last,rightUp:true);
                Rest(.3f);
                Check(Vector3.Distance(Scene[Part.Driver].movable.home.position,Scene[Part.Driver].transform.position)<.01f,
                    "Desk screwdriver did not reach its rest");
                WaitFor(VisitStage.Knocking,9);
                Check(Shift.Day.Clock >= 5 && Shift.Day.Clock < 8.04f,"First knock not within 5–8 seconds");
                Shot("FirstKnock");
                Rig.To(ViewMode.Bench);
                Check(Shift.CameraBackSuggested,"Waiting customer does not prompt a camera change");
                CameraButtonClick();
                Rest(.9f);
                Check(Rig.Mode == ViewMode.Room,"Camera indicator did not immediately show the window");
                Window(Client.Gagik);
                WaitFor(VisitStage.Payment,7);
                Rest(.4f);
                Shot("Silhouette");
                Tap(Part.Banknotes,.01f);
                WaitFor(VisitStage.Suspended,3);
                var hand = Intro.visitor.toss.wrist.position;
                var watch = Scene[Part.Watch].transform.position;
                float storm = Shift.winter.Elapsed;
                Rest(.28f);
                Check(hand == Intro.visitor.toss.wrist.position && watch == Scene[Part.Watch].transform.position &&
                    storm == Shift.winter.Elapsed,"Visitor, watch or snow moved during time stop");
                Tap(Part.Watch,.01f);
                Check(Intro.delivery.Outcome == Handoff.CaughtCleanly,"Watch could not be caught during time stop");
                Write();
                Check(Shift.winter.Elapsed > storm,"Snow did not resume after the catch");
                Start();
                HoldRepair(bridgeWithTweezers:true);
                Check(Shift.Day.Orders[0].Ready,"Closed watch was not accepted as ready");
                Window(Client.Nina);
                WaitFor(VisitStage.Offer,6);
                Tap(Part.Offer);
                Write();
                WaitFor(VisitStage.Knocking,30);
                // The completion may expedite the third drop-off before the
                // first collection. Accept it without doing another repair.
                if (!Intro.Pickup)
                {
                    Window(Intro.Order.Client);
                    WaitFor(VisitStage.Offer,6);
                    Tap(Part.Offer);
                    Write();
                }
                Window(Client.Gagik,true);
                WaitFor(VisitStage.Select,4);
                Rest(1.1f);
                Check(Rig.Mode == ViewMode.Boxes && Scene[Part.Offer].feedback.Prompt > .35f,
                    "Collection watch is not highlighted in its box");
                Shot("DirectCollection");
                Tap(Part.Box2,.16f);
                Check(!Shift.Day.Orders[0].Delivered && Intro.Choosing,"Wrong box triggered a handover");
                Tap(Part.Offer,.01f);
                WaitFor(VisitStage.Thanks,2);
                Check(Shift.Day.Orders[0].Delivered && Shift.Day.Revenue == 150,"Direct handover or duplicate payment");
                Rest(2.24f);
                Check(Intro.Listening && Intro.ListeningTicks >= 2,"Repaired watch is silent at the visitor's ear");
                WaitFor(VisitStage.Done,7);
                bool anyQueued = false;
                Rest(.18f);
                foreach (var order in Shift.Day.Orders)
                {
                    if (order == Current || !order.Recorded || order.Ready) continue;
                    anyQueued = true;
                    float prompt = Shift.ledger.rows[order.Slot].box.feedback.Prompt;
                    Check(Current == null ? prompt > .35f : prompt == 0,
                        "A waiting repair was highlighted at the wrong time");
                }
                Check(anyQueued,"No queued repair to verify");
                Debug.Log("[TLM] Earlier knock, right-click return, tool prompts, cabinet view, closing and direct box handover passed.");
            }

            public void CheckNextVisitor()
            {
                Check(!Shift.Day.Finished && manager.State==Session.Playing,"Gagik ended the whole shift");
                Window(Client.Nina);
                WaitFor(VisitStage.Offer,6);
                Shot("AfterMemory");
            }
        }
    }
}
