using System;
using UnityEngine;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        sealed partial class MousePath
        {
            public void TakeNew(Client client)
            {
                Window(client);
                if (client == Client.Astafiy)
                {
                    Rest(.24f);
                    var alarm = Intro.Order.Kit;
                    foreach (var surface in alarm.body.GetComponentsInChildren<MeshRenderer>())
                        Check(surface.bounds.min.z > 6.03f,"The alarm crossed the sill before being raised");
                    Shot("Alarm-BelowSill");
                    Rest(1.66f);
                    Shot("Alarm-Rise");
                    Rest(.61f);
                    Shot("Alarm-AtWindow");
                }
                WaitFor(VisitStage.Offer,5);
                Rest(.55f);
                Shot(client.ToString());
                Check(!Intro.payment.money.gameObject.activeSelf && !Intro.Order.Known,"Cash or name before receipt");
                Tap(Part.Offer);
                Write();
                Check(Current.Client == client,"Expected "+client+" on the mat");
                Tap(Part.Workpiece,1.18f);
                Shot(client+"-Dial");
            }

            public void Strap()
            {
                var job = Current;
                var kit = (StrapRepair)job.Kit;
                Tap(Part.Fault,.14f);
                Check(!Hand.Busy && !kit.Moving && kit.StepId == JobStep.RemoveFault &&
                    Scene[Part.Tweezers].feedback.Prompt > 0,"Touching a spring bar equipped the tweezers");
                Tap(Part.Tweezers,.21f);
                Check(Hand.Tool == Part.Tweezers,"Spring bar tool");
                Tap(Part.Fault,lifted:kit.oldPin);
                Supply(Drawer.Springs);
                Tap(Part.Insert,.14f);
                Check(!Hand.Busy && !kit.Holding && kit.StepId == JobStep.TakeSpare &&
                    Scene[Part.Tweezers].feedback.Prompt > 0,"A spare pin moved without tweezers");
                Tap(Part.Driver,.21f);
                Tap(Part.Insert,.14f);
                Check(Hand.Tool == Part.Driver && !kit.Holding,"Touching the pin swapped tools");
                Tap(Part.Tweezers,.21f);
                Tap(Part.Insert,.13f);
                Check(Hand.Tool == Part.Tweezers && kit.Holding,"Failed to grip spare pin");
                Tap(Part.Seat);
                Tap(Part.Strap,.43f);
                Check(!kit.Centred,"Bad test timing");
                Tap(Part.Test,.12f);
                Check(kit.Misses == 1 && kit.StepId == JobStep.Centre,"Failed pin was lost");
                for(int i=0;i<120 && !kit.Centred;i++) Rest(Dt);
                Shot("Ruler");
                Tap(Part.Test,.18f);
                Check(kit.Hits == 1,"Middle not accepted");
                Rest(2.84f);
                Check(job.Ready && Current == null,"Strap test");
                Debug.Log("[TLM] Nina strap checked.");
            }

            public void Faceted(bool switchJob)
            {
                var order = Current;
                var kit = (FacetedRepair)order.Kit;
                void TurnCrown(JobStep step, float duration)
                {
                    Step(Vector2.zero);
                    var crown = Scene[Part.Crown];
                    Check(kit.StepId == step && kit.Accepts(Part.Crown) && Shift.Focus != Part.Crown &&
                        crown.feedback.Prompt > .85f && !kit.stem.Find("Target glow") && !kit.body.Find("Target glow"),
                        "Zarya crown should glow without hovering or a surrounding ring during " + step);
                    Shot("Zarya-" + step);
                    Tap(Part.Crown,.12f);
                    Check(!kit.Accepts(Part.Crown) && crown.feedback.Prompt == 0,"Crown cue stayed on during " + step);
                    Rest(duration-.12f);
                }
                Tap(Part.Plate,lifted:kit.rim);
                Tap(Part.Fault,lifted:kit.shattered);
                TurnCrown(JobStep.CheckJam,1.23f);
                Check(order.SecondFault,"Failed to see bent hand");
                Shot("Jammed");
                Tap(Part.Test,1.7f);
                Check(Shift.cabinet.Lit == Drawer.Hands,"Light at hands");
                Tap(Part.Keys,1.19f);
                Tap(Part.KeySupply,.47f);
                Check(!order.HasSpare,"Accepted wrong part");
                Tap(Part.Keys,1.17f);
                if (switchJob)
                {
                    if (Rig.Mode == ViewMode.Cabinet) { Cancel(); Rest(.93f); }
                    Tap(Part.Ledger,1.1f);
                    Tap(Part.Row2,2.4f);
                    Check(Current.Pocket && Shift.cabinet.Lit == Drawer.None,"Wrong stock followed a different watch");
                    Check(kit.loose.localScale.x < .2f, "Set was not packed with its own box");
                    Tap(Part.MatEdge,1.23f);
                    Shot("Boxes");
                    Tap(Part.Box3,2.4f);
                    Check(Current==order && kit.shattered.IsChildOf(kit.loose) && kit.bent.IsChildOf(kit.loose),
                        "Removed crystal or hand missing");
                }
                Supply(Drawer.Hands);
                if (switchJob)
                {
                    if (Rig.Mode != ViewMode.Bench) { Cancel(); Rest(.93f); }
                    Tap(Part.Hands,1.33f);
                    Tap(Part.HandSupply,1.98f);
                    Check(!order.HasSpare && Shift.cabinet.Lit == Drawer.Hands &&
                        kit.insert.IsChildOf(Shift.cabinet.slots[(int)Drawer.Hands].bed),"Cannot return a spare");
                    Supply(Drawer.Hands);
                }
                Tap(Part.Insert,.14f);
                Tap(Part.Seat);
                TurnCrown(JobStep.TestHand,1.57f);
                Supply(Drawer.Glass);
                Tap(Part.Crystal,.14f);
                Tap(Part.Seat);
                Tap(Part.Plate);
                Shot("Gasket");
                Tap(Part.BezelRight,.27f);
                Tap(Part.BezelRight,.26f);
                Check(kit.Hits==1,"Same side counted twice");
                Tap(Part.BezelLeft,.28f);
                Tap(Part.BezelRight,.26f);
                Tap(Part.BezelLeft,1.45f);
                Shot("Clear");
                Rest(2.46f);
                Check(order.Ready && Current == null,"Crystal proof failed");
                Debug.Log("[TLM] Seda hand, crystal and alternating seal checked.");
            }

            public void Alarm()
            {
                var order = Current;
                var kit = (AlarmRepair)order.Kit;
                Tap(Part.Workpiece,.931f);
                Shot("Butterfly");
                Tap(Part.Fault,.61f,kit.broken);
                Supply(Drawer.Keys);
                Tap(Part.Insert,.14f);
                Tap(Part.Seat);
                Check(kit.StepId == JobStep.WindAlarm && Scene[Part.Insert].feedback.Prompt < .65f &&
                    !kit.square.Find("Target glow"),"Alarm key has an excessive highlight");
                Shot("Alarm-WindPrompt");
                Tap(Part.Key,.24f);
                Check(Hand.Tool == Part.Key,"Alarm winding tool");
                Tap(Part.Insert,1.07f);
                Check(Math.Abs(kit.Tolerance-.24f)<.001f,"Unexpected first beat tolerance");
                Check(Scene[Part.Crown].feedback.Prompt == 0,"Side wheel highlighted during the striker test");
                Check(!kit.marker || !kit.marker.gameObject.activeSelf,"Wrong alarm target is still shown");
                Check(Scene[Part.Test].focus.IsChildOf(kit.hammer),"Test target is not the striker");
                Shot("Alarm-Striker");
                Tap(Part.Test,.09f);
                Check(kit.Misses == 1 && kit.Hits == 0,"Preparation must not be a hit");
                for(int n=0;n<3;n++)
                {
                    for(int i=0;i<76 && !kit.Beat;i++) Rest(Dt);
                    Check(kit.Beat,"No beat");
                    Shot("Beat");
                    Tap(Part.Test,.09f);
                    if (n==0)
                    {
                        Escape(); Rest(1.7f); Escape();
                        Check(kit.Hits==1 && !kit.Beat,"Pause corrupted rhythm");
                    }
                    Check(kit.Hits == n+1,"One click per beat");
                }
                Check(kit.StepId == JobStep.FaceUp,"Alarm test did not complete");
                var strikerPose = kit.hammer.localRotation;
                Rest(.36f);
                Check(Quaternion.Angle(strikerPose,kit.hammer.localRotation)>2 &&
                    Scene[Part.Workpiece].feedback.Prompt > .1f,"Repaired alarm became motionless without a next action");
                var wheelHome = kit.setting.localPosition;
                var wheelRotation = kit.setting.localRotation;
                Tap(Part.Workpiece,1.03f);
                Step(Vector2.zero);
                Check(kit.setting.localPosition.x > wheelHome.x+.008f &&
                    Quaternion.Angle(kit.setting.localRotation,wheelRotation) > 2,
                    "Side wheel did not move while awaiting the final setting");
                Rest(.18f);
                Check(kit.StepId == JobStep.SetAlarm && !kit.body.Find("Target glow") && !kit.setting.Find("Target glow") &&
                    Scene[Part.Crown].feedback.Prompt > .85f && Scene[Part.Workpiece].feedback.Prompt == 0 &&
                    Scene[Part.Insert].feedback.Prompt == 0 && Scene[Part.Test].feedback.Prompt == 0,
                    "Only the side wheel should glow, without a surrounding ring");
                Shot("Alarm-Crown");
                Tap(Part.Crown,1.21f);
                Check(Vector3.Distance(kit.setting.localPosition,wheelHome)<.0001f &&
                    Quaternion.Angle(kit.setting.localRotation,wheelRotation)<.1f,"Wheel did not return to its stem");
                Check(Scene[Part.Crown].feedback.Prompt == 0,"Setting cue survived the turn");
                Shot("SixForty");
                Check(Math.Abs(Mathf.DeltaAngle(kit.alarm.localEulerAngles.y,200))<.1f,"Alarm time");
                Rest(2.7f);
                Check(order.Ready && Current==null,"Alarm test");
                Debug.Log("[TLM] Astafiy alarm rhythm and 6:40 checked.");
            }
        }
    }
}
