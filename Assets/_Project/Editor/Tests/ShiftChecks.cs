using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        static bool Flag(string flag) => Array.IndexOf(Environment.GetCommandLineArgs(),flag) >= 0;
        static void PlanTest(int pass)
        {
            var profiles = Object.FindAnyObjectByType<GameManager>().shift.profiles;
            Client[] order = pass switch
            {
                1 => new[] {Client.Nina,Client.Seda,Client.Gagik},
                2 => new[] {Client.Gia,Client.Gagik,Client.Seda,Client.Astafiy,Client.Nina},
                3 => new[] {Client.Astafiy,Client.Gia,Client.Gagik},
                4 or 5 or 6 or 7 or 8 => new[] {Client.Gagik,Client.Nina,Client.Astafiy},
                _ => new[] {Client.Gia,Client.Gagik}
            };
            for (int seed=1;seed<50000;seed++)
            {
                var day = new ShiftSchedule(profiles,order.Length,seed);
                bool same = true;
                for (int i=0;i<order.Length;i++) same &= day.Planned(i)==order[i];
                if (!same || day.VisitsDuringWork(1) != (pass != 1)) continue;
                SessionState.SetInt("LastMinute.ReplaySeed",seed);
                SessionState.SetInt("LastMinute.ReplayCount",order.Length);
                Debug.Log($"[TLM] Replay with seed {seed}, {order.Length} orders");
                return;
            }
            throw new InvalidOperationException("No seed found");
        }

        static int Scenario => (Flag("-twoOrders") || Flag("-digitalManual")) ? 0 : (Flag("-shortShift") || Flag("-visitorVisual")) ? 1 :
            Flag("-alarm") ? 3 : (Flag("-pocket") || Flag("-quickIteration") || Flag("-glass") || Flag("-guestProps")) ? 4 : Flag("-switch") ? 5 : Flag("-devices") ? 6 : Flag("-keyboard") ? 7 : Flag("-pad") ? 8 : 2;

        static IEnumerator RunChecks()
        {
            var manager = Object.FindAnyObjectByType<GameManager>();
            Check(manager && manager.Game != null,"Workshop did not start.");
            manager.enabled = false;
            manager.repair.cameraRig.Sensitivity = 1;
            WorkshopLanguage.Select(Language.Russian,false);
            int awake = Time.frameCount;
            while (Time.frameCount - awake < 4)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            }
            var replay = new MousePath(manager);
            if (Flag("-tvQuality"))
            {
                var test = replay.TVQuality();
                while (test.MoveNext()) yield return test.Current;
                yield break;
            }
            if (Flag("-visitorVisual"))
            {
                replay.VisitorVisual();
                yield break;
            }
            if (Flag("-branding"))
            {
                manager.ui.Display(Session.Finished);
                manager.ui.end.alpha = 1;
                manager.ui.credits.onClick.Invoke();
                var panel = manager.ui.creditPanel.transform;
                Check(panel.Find("Fonts") == null && manager.ui.ContactLinks.Length == 3,"Credits still include the fonts or omit a contact");
                WorkshopLanguage.Select(Language.Russian,false);
                Check(panel.Find("Title").GetComponent<TMPro.TMP_Text>().text == "CLOCK WORK" &&
                    panel.Find("Line one").GetComponent<TMPro.TMP_Text>().text == "Создано Николаем Шаповалом" &&
                    panel.Find("Line two").GetComponent<TMPro.TMP_Text>().text == "для Mandragora","Russian credits");
                WorkshopCapture.Frame(manager,"ClockWork-Credits-RU");
                WorkshopLanguage.Select(Language.English,false);
                Check(panel.Find("Line one").GetComponent<TMPro.TMP_Text>().text == "Created by Nikolay Shapoval" &&
                    panel.Find("Line two").GetComponent<TMPro.TMP_Text>().text == "for Mandragora","English credits");
                WorkshopCapture.Frame(manager,"ClockWork-Credits-EN");
                Debug.Log("[TLM] CLOCK WORK branding, bilingual attribution and three contact links checked.");
                yield break;
            }
            if (Flag("-digitalManual"))
            {
                replay.GiaFirst();
                replay.FinishDigital();
                yield break;
            }
            if (Flag("-guestProps"))
            {
                replay.GuestProps();
                yield break;
            }
            if (Flag("-glass"))
            {
                replay.DroppedCrystal();
                yield break;
            }
            if (Flag("-quickIteration"))
            {
                replay.QuickIteration();
                yield break;
            }
            if (Scenario >= 6)
            {
                replay.Devices();
                yield break;
            }
            if (Scenario==2) AudioListener.volume = 0;
            if (Scenario == 0 || Scenario == 2)
            {
                replay.GiaFirst();
                yield return null;
                replay.Interrupt(Scenario==2);
                yield return null;
                replay.FinishDigital();
                yield return null;
                if (Scenario == 2)
                {
                    replay.TakeNew(Client.Seda);
                    replay.Faceted(true);
                }
                yield return null;
                replay.PocketJob();
            }
            else if (Scenario == 1)
            {
                replay.TakeNew(Client.Nina);
                replay.Strap();
                yield return null;
                replay.TakeNew(Client.Seda);
                replay.Faceted(false);
            }
            else if (Scenario == 3)
            {
                replay.TakeNew(Client.Astafiy);
                replay.Alarm();
                yield break;
            }
            else if (Scenario == 4 || Scenario == 5)
            {
                var visit = replay.Opening(Scenario == 4 ? 0 : 2);
                while (visit.MoveNext()) yield return visit.Current;
                if (Scenario == 5)
                {
                    replay.ParkOpenPocket();
                    yield break;
                }
                replay.Start();
                replay.HoldRepair();
                yield return null;
                replay.CheckNextVisitor();
                replay.Escape();
                manager.ui.back.onClick.Invoke();
                var reload = AwaitReload(manager,Session.Title);
                while(reload.MoveNext()) yield return reload.Current;
                manager = Object.FindAnyObjectByType<GameManager>();
                manager.ui.begin.onClick.Invoke();
                manager.Pause();
                manager.ui.restart.onClick.Invoke();
                reload = AwaitReload(manager,Session.Arrival);
                while(reload.MoveNext()) yield return reload.Current;
                Debug.Log("[TLM] Title, new shift and pause restart verified.");
                yield break;
            }
            yield return null;
            replay.ReturnAll();
            yield return null;
            manager.ui.playAgain.onClick.Invoke();
            var clean = AwaitReload(manager,Session.Arrival);
            while(clean.MoveNext()) yield return clean.Current;
            Debug.Log("[TLM] End restart reset all records and inventory.");
        }

        sealed partial class MousePath
        {
            ShiftController Shift => manager.shift;
            WorkOrder Current => Shift.Storage.Active;
            OpeningSequenceController Intro => manager.opening;
            WorkbenchCameraController Rig => Sequence.cameraRig;
            void Shot(string name) => WorkshopCapture.Frame(manager,"Shift-"+name);

            void Tap(Part target, float settle = .52f)
            {
                var p = At(target);
                Step(p);
                bool onScreen = p.x >= 0 && p.y >= 0 && p.x < Screen.width && p.y < Screen.height;
                if (Shift.Focus != target || !onScreen)
                {
                    Shot("Miss-"+target);
                    throw new InvalidOperationException($"Expected {target} at {p} in {Screen.width} x {Screen.height}, hit {Shift.Focus}, mode {Rig.Mode}, visit {Intro.Stage}, hand {Hand.Tool}, {Hand.Payload}, {Current?.Kit?.StepId}, {Game.Stage}.");
                }
                Click(p);
                Rest(settle);
            }

            void Window(Client who, bool pickup = false)
            {
                WaitFor(VisitStage.Knocking,30);
                Check(Intro.Order.Client == who && Intro.Pickup == pickup,$"Expected {who}, found {Intro.Order.Client}, pickup {Intro.Pickup}");
                if (Rig.Mode != ViewMode.Room)
                {
                    Step(last,rightDown:true);
                    Step(last,rightUp:true);
                    Rest(1.3f);
                    Check(Rig.Mode == ViewMode.Room,"One back press did not show the window");
                }
                Rest(.29f);
                Tap(Part.Handle);
                WaitFor(VisitStage.Approach,2);
                Debug.Log($"[TLM] At hatch {who}, collection {pickup}.");
            }

            void Write()
            {
                var order = Intro.Order;
                WaitFor(VisitStage.Booking,10);
                Rest(.43f);
                Check(order.Known == order.Pocket,"Name disclosed too early");
                Check(Shift.ledger.Open,"Notebook not opened automatically");
                if (!order.Pocket)
                {
                    WaitFor(VisitStage.Ask,1);
                    Check(!order.Known,"Unprompted identity");
                    WaitFor(VisitStage.Answer,2);
                    Rest(.56f);
                    Shot("Consult"+order.Number);
                    WorkshopLanguage.Select(Language.English,false);
                    Check(Sequence.hints.hint.text == order.Profile.reply.en,"Reply failed to translate");
                    WorkshopLanguage.Select(Language.Russian,false);
                }
                WaitFor(VisitStage.Write,3);
                Check(order.Known && Shift.ledger.Writing,"No automatic entry");
                Rest(.92f);
                Shot("Writing"+order.Number);
                WaitFor(VisitStage.Receipt,3);
                Check(order.Recorded && order.Paid == order.Pocket,"Order incorrectly registered");
                WaitFor(VisitStage.Done,7);
                Rest(1.3f);
                Debug.Log($"[TLM] Filed {order.Client} {order.Number}. Total {Shift.Day.Revenue}.");
            }

            public void GiaFirst()
            {
                Rest(1.26f);
                Shot("Initial");
                Rest(.13f);
                Shot("Room");
                Check(Shift.Day.First == Client.Gia,"Reproducible order");
                Window(Client.Gia);
                WaitFor(VisitStage.Offer,5);
                Rest(.38f);
                Shot("Gia");
                Tap(Part.Offer);
                Write();
                Check(Current.Client == Client.Gia,"Gia was not put on mat");
                Shot("Digital");
                Tap(Part.Workpiece,1.21f);
                Shot("LCD");
                Tap(Part.Workpiece,.86f);
                Shot("Back");
                var kit = (DigitalRepair)Current.Kit;
                Tap(Part.FastenerA,.95f);
                Check(kit.Holding && kit.bolts[0].parent != kit.inTray[0],"Screw moved to the tray without a second click");
                Shot("Digital-CarriedScrew");
                // Cancel once to verify an unscrewed part is still recoverable.
                Step(last,rightDown:true);
                Step(last,rightUp:true);
                Rest(.42f);
                if (Rig.Mode != ViewMode.Work) { Tap(Part.Workpiece,1.16f); }
                Tap(Part.FastenerA,.24f);
                Check(kit.Holding,"Loosened screw could not be recovered");
                Tap(Part.Tray,.43f);
                Tap(Part.FastenerB,.95f);
                Check(kit.Holding && kit.bolts[1].parent != kit.inTray[1],"Second screw moved automatically");
                Tap(Part.Tray,.43f);
                Check(Current.Kit.StepId == JobStep.LiftPlate,"Not both screws in tray");
            }

            public void Interrupt(bool fail)
            {
                var kit = (DigitalRepair)Current.Kit;
                var prev = Current;
                WaitFor(VisitStage.Knocking,28);
                Check(Rig.Mode == ViewMode.Work,"Knocking moved camera");
                Window(Client.Gagik);
                WaitFor(VisitStage.Payment,6);
                Shot("Advance");
                Tap(Part.Banknotes);
                WaitFor(VisitStage.Suspended,3);
                Check(Intro.stop.Active && Shift.Day.Revenue == 150,"Suspension or advance");
                Escape(); Rest(.53f); Escape();
                Shot("Catch");
                if (!fail) Tap(Part.Watch);
                else Rest(2.64f);
                Check(!Intro.stop.Active && Intro.delivery.Outcome == (fail ? Handoff.DroppedAndDamaged : Handoff.CaughtCleanly),"Handoff result");
                Rest(1.2f);
                Shot("Handoff");
                Write();
                Check(Current == prev && kit.StepId == JobStep.LiftPlate,"Lost previous job");
                Check(!Intro.delivery.shards[0].gameObject.activeSelf && Intro.delivery.cracks.gameObject.activeSelf==fail,
                    "Impact marks leaked to a different job");
                for (int i=0;i<2;i++) Check(kit.bolts[i].parent == kit.inTray[i] && kit.bolts[i].gameObject.activeInHierarchy,"Bolt not restored");
                Shot("Resumed");
            }

            void Supply(Drawer slot)
            {
                Rest(1.32f);
                Check(Shift.cabinet.Lit == slot,"Unlit drawer "+slot);
                Check(Rig.Mode == ViewMode.Cabinet,"Required drawer was not brought into view");
                Shot(slot+"-Lit");
                Tap(Part.Springs+(int)slot,1.27f);
                Check(Shift.cabinet.Open == slot,"Wrong drawer");
                Shot(slot+"-Open");
                Tap(Part.PinSupply+(int)slot,2.4f);
                Check(Current.Required == Drawer.None && !Shift.cabinet.Busy,"Part did not reach tray");
            }

            public void FinishDigital()
            {
                if (Rig.Mode != ViewMode.Work) Tap(Part.Workpiece,1.16f);
                Tap(Part.Plate);
                Shot("Clamp");
                Tap(Part.Fault,.95f);
                Check(Current.Kit.Holding,"Removed clamp screw was not held");
                Tap(Part.Tray,.43f);
                Supply(Drawer.Screws);
                Tap(Part.Insert,.17f);
                Tap(Part.Seat);
                Tap(Part.Insert,.12f);
                Tap(Part.Insert,1.76f);
                Check(Current.Kit.Hits == 1,"Delay should cost one step");
                for(int i=0;i<4;i++) Tap(Part.Insert,.19f);
                Tap(Part.Plate);
                Tap(Part.FastenerB,.32f);
                Check(Current.Kit.Holding,"Tray screw was not held for reassembly");
                Tap(Part.FastenerSeatB,1.16f);
                Tap(Part.FastenerA,.32f);
                Check(Current.Kit.Holding,"Second tray screw was not held");
                Tap(Part.FastenerSeatA,1.16f);
                Tap(Part.Workpiece,1.24f);
                Shot("LCD-Fixed");
                Rest(3.47f);
                Check(Shift.Day.Orders[0].Ready && Current == null,"Digital verification");
                Debug.Log("[TLM] Digital watch ready");
            }

            public void PocketJob()
            {
                Tap(Part.Ledger,1.25f);
                Shot("TwoRows");
                Tap(Part.Row2,2);
                Check(Current.Pocket,"Pocket job not active");
                Check(!Intro.delivery.shards[0].gameObject.activeSelf &&
                    Intro.delivery.cracks.gameObject.activeSelf==(Intro.delivery.Outcome==Handoff.DroppedAndDamaged),
                    "Scattered shards returned with the watch");
                RepairPocket();
            }

            public void DroppedCrystal()
            {
                Window(Client.Gagik);
                WaitFor(VisitStage.Payment,7);
                Tap(Part.Banknotes);
                WaitFor(VisitStage.Suspended,3);
                Rest(3.41f);
                Check(Intro.delivery.Outcome == Handoff.DroppedAndDamaged && Intro.delivery.cracks.gameObject.activeSelf &&
                    Intro.delivery.shards[0].gameObject.activeSelf,"No visible impact");
                Write();
                Check(Current.Pocket && !Intro.delivery.shards[0].gameObject.activeSelf,"Impact debris travelled with order");
                Tap(Part.Watch,1.3f);
                ChangeCrystal();
                Tap(Part.Latch,1.25f);
                Expect(RepairStage.Diagnose);
                Shot("Crystal-Movement");
                Debug.Log("[TLM] Missed catch, glass removal, drawer stock, placement and original movement verified.");
            }

            void ChangeCrystal()
            {
                if (!Sequence.Crystal.Pending) return;
                Check(Scene[Part.Tweezers].feedback.Prompt > .35f,"Crystal tool not guided");
                Shot("Crystal-Damaged");
                Tap(Part.Tweezers,.4f);
                Tap(Part.Cover,.43f);
                Shot("Crystal-Discarding");
                Rest(.28f);
                var discard = Scene.view.WorldToViewportPoint(Intro.delivery.cracks.parent.position);
                Check(discard.x < -.25f && discard.y < -.2f,"Broken glass did not leave the frame");
                Rest(.62f);
                Check(Current.CrystalRemoved && !Intro.delivery.cracks.gameObject.activeSelf,"Broken crystal remained");
                Supply(Drawer.Glass);
                Check(Current.HasSecond && Sequence.Crystal.Spare.Available,"New glass was not delivered");
                Shot("Crystal-Spare");
                Tap(Part.Crystal,.25f);
                Check(Hand.Payload == Part.Crystal,"New glass was not picked up");
                Click(At(Part.Cover));
                Rest(.9f);
                Check(Current.CrystalReplaced && !Sequence.Crystal.Pending && !Hand.Busy,"New glass was not seated");
                Shot("Crystal-Replaced");
            }

            void RepairPocket()
            {
                Open();
                Disassemble(0);
                Supply(Drawer.Axles);
                Assemble(0);
                Regulate(0);
                Finish();
            }

            public void ReturnAll()
            {
                while(Shift.Day.Served < Shift.Day.Count)
                {
                    WaitFor(VisitStage.Knocking,20);
                    var record = Intro.Order;
                    if (!Intro.Pickup)
                    {
                        if (record.Pocket)
                        {
                            Window(Client.Gagik);
                            WaitFor(VisitStage.Payment,6);
                            Tap(Part.Banknotes);
                            WaitFor(VisitStage.Suspended,3);
                            Tap(Part.Watch);
                            Write();
                            RepairPocket();
                            continue;
                        }
                        TakeNew(record.Client);
                        if (record.Client == Client.Nina) Strap();
                        else if (record.Client == Client.Astafiy) Alarm();
                        else throw new InvalidOperationException("Unexpected arrival "+record.Client);
                        continue;
                    }
                    Window(record.Client,true);
                    WaitFor(VisitStage.Select,4);
                    Rest(.5f);
                    Shot("Collect"+record.Number);
                    Check(Rig.Mode == ViewMode.Boxes && Scene[Part.Offer].feedback.Prompt > .35f,
                        "The collected watch was not highlighted in its own box");
                    int before = Shift.Day.Revenue;
                    Tap(Part.Offer);
                    Check(Intro.Chosen == record.Slot,"Missing chosen order");
                    if (!record.Pocket)
                    {
                        WaitFor(VisitStage.Payment,2);
                        Rest(.88f);
                        Shot("Paid"+record.Number);
                        Check(Vector3.Distance(Intro.payment.money.transform.position,record.Profile.portrait.pay.grip.position)<.06f,
                            "Money not at the current customer’s hand");
                        Tap(Part.Banknotes,.01f);
                        Click(last);
                    }
                    WaitFor(VisitStage.Thanks,2);
                    Check(Shift.Day.Revenue == before + (record.Pocket ? 0 : record.Profile.price),"Payment total");
                    WaitFor(VisitStage.Done,7);
                    Check(record.Delivered && record.Paid,"Handover");
                    Rest(.99f);
                }
                Rest(.9f);
                Shot("Signed");
                for (int i=0;i<6.0f/Dt && manager.State!=Session.Finished;i++) Rest(Dt);
                Rest(.8f);
                EndScreen();
                Check(Shift.Day.Count!=5 || Shift.Day.Revenue==600,"Full shift must pay 600");
                for (int i=0;i<Shift.Day.Count;i++) Check(Shift.ledger.rows[i].strike.gameObject.activeSelf &&
                    Shift.ledger.rows[i].check.gameObject.activeSelf && Shift.Day.Orders[i].Delivered,"Missing paper marks");
                Debug.Log($"[TLM] Delivered {Shift.Day.Served} watches for {Shift.Day.Revenue} rubles.");
            }
        }
    }
}
