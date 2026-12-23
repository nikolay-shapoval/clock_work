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

        static int Scenario => (Flag("-twoOrders") || Flag("-digitalManual")) ? 0 : (Flag("-shortShift") || Flag("-strap") || Flag("-visitorVisual")) ? 1 :
            Flag("-alarm") ? 3 : (Flag("-pocket") || Flag("-quickIteration") || Flag("-glass") || Flag("-guestProps") ||
            Flag("-catchFocus") || Flag("-catchMiss")) ? 4 : Flag("-switch") ? 5 : Flag("-devices") ? 6 : Flag("-keyboard") ? 7 : Flag("-pad") ? 8 : 2;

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
            if (Flag("-shopLanguage"))
            {
                replay.ShopLanguage();
                yield break;
            }
            if (Flag("-catchFocus") || Flag("-catchMiss"))
            {
                replay.SuspendedCatch(Flag("-catchMiss"));
                yield break;
            }
            if (Flag("-deskFeedback"))
            {
                replay.DeskFeedback();
                yield break;
            }
            if (Flag("-collectionPayment"))
            {
                replay.CollectionPayment();
                yield break;
            }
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
                if (Flag("-strap")) yield break;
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
                manager.ui.about.onClick.Invoke();
                Check(manager.State == Session.Paused && manager.ui.ShowingCredits,"About did not keep the shift paused");
                replay.Escape();
                Check(manager.State == Session.Paused && manager.ui.pause.gameObject.activeSelf,"About did not return to pause");
                manager.ui.restart.onClick.Invoke();
                var reload = AwaitReload(manager,Session.Arrival);
                while(reload.MoveNext()) yield return reload.Current;
                Debug.Log("[TLM] About, return to pause and restart verified.");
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

            public void ShopLanguage()
            {
                var book = Shift.ledger;
                var lines = Object.FindObjectsByType<TranslatedText>();
                void Verify(string key, string expected)
                {
                    var binding = Array.Find(lines,line => line.english == key && line.isActiveAndEnabled);
                    Check(binding && binding.label.text == expected,"Incorrect shop lettering for " + key);
                    binding.label.ForceMeshUpdate();
                    Check(binding.label.textBounds.size.x <= binding.limit + .01f,"Text exceeds the sign for " + key);
                }
                Rest(1.35f);
                Window(Shift.Day.First);
                WaitFor(VisitStage.Offer,6);
                Rest(.4f);
                foreach (var lang in new[] { Language.English, Language.Russian })
                {
                    WorkshopLanguage.Select(lang,false);
                    bool ru = lang == Language.Russian;
                    Verify("WATCH REPAIR",ru ? "РЕМОНТ ЧАСОВ" : "WATCH REPAIR");
                    Verify("OPEN",ru ? "ОТКРЫТО" : "OPEN");
                    Verify("No. 047",ru ? "№ 047" : "No. 047");
                    Verify("Crystal",ru ? "Стекло" : "Crystal");
                    Verify("For parts",ru ? "На запчасти" : "For parts");
                    Verify("Ani     crystal",ru ? "Ани     стекло" : "Ani     crystal");
                    Check(book.number.text == (ru ? "№ 048" : "No. 048"),"First receipt number");
                    Shot("Shop-"+lang);
                }
                Tap(Part.Offer);
                Write();
                book.ShowStub(Current);
                foreach (var lang in new[] { Language.English, Language.Russian })
                {
                    WorkshopLanguage.Select(lang,false);
                    bool ru = lang == Language.Russian;
                    var prefix = ru ? "№ " : "No. ";
                    Check(book.ticketNumber.text == prefix+"048" && book.rows[0].boxNumber.text == prefix+"048" &&
                        book.number.text == prefix+"049","Switching language changed the active or next order number");
                    Check(book.shop.text == (ru ? "РЕМ. ЧАСОВ" : "WATCH REPAIR") &&
                        book.signature.text == (ru ? "Армен, Гюмри" : "Armen, Gyumri"),"Receipt lettering");
                    foreach (var text in new[] { book.shop, book.number, book.signature, book.ticketNumber, book.rows[0].boxNumber })
                    {
                        text.ForceMeshUpdate(true);
                        Check(text.textBounds.size.x <= text.rectTransform.rect.width + .01f,"Text exceeds the slip for " + text.text);
                    }
                }
                Debug.Log("[TLM] Shop signs, envelope, receipt, stub and box number passed in both languages.");
            }

            public void DeskFeedback()
            {
                Rest(1.2f);
                ParticleSystem Effect(string name) => Shift.transform.Find(name).GetComponent<ParticleSystem>();
                var dust = Effect("Cabinet dust");
                var chips = Effect("Wood fibres");
                var snow = Effect("Sill flurry");
                Check(dust.particleCount+chips.particleCount+snow.particleCount==0,"Idle workshop emitted contact effects");
                Shot("Wiring");
                Escape();
                var ui = manager.ui;
                Check(manager.State == Session.Paused && AudioListener.pause,"Pause did not silence the workshop");
                Check(ui.about.GetComponentInChildren<TMPro.TMP_Text>().text == "Об игре","Pause still offers the title");
                ui.about.onClick.Invoke();
                Check(manager.State == Session.Paused && ui.ShowingCredits && !ui.pause.gameObject.activeSelf &&
                    ui.ContactLinks.Length == 3 && !ui.results.activeInHierarchy,"About lost pause or exposed results");
                Shot("PausedAbout");
                Escape();
                Check(manager.State == Session.Paused && ui.pause.gameObject.activeSelf && !ui.ShowingCredits,
                    "Escape from About did not restore pause");
                ui.resume.onClick.Invoke();
                Check(!AudioListener.pause && manager.State == Session.Arrival,"About lost the current visit");
                var tv = Intro.television.controls.transform;
                var rest = tv.localRotation;
                Tap(Part.TVCabinet,.01f);
                Check(Quaternion.Angle(rest,tv.localRotation)>1,"Cabinet did not react");
                int lifted = dust.particleCount;
                Check(lifted>0 && lifted<=12,"Cabinet failed to lift dust");
                Rest(.21f);
                Shot("VentDust");
                Escape();
                float paused = dust.time;
                Rest(.6f);
                Check(dust.time==paused,"Cabinet dust moved during pause");
                Escape();
                Tap(Part.TVCabinet,.01f);
                Check(dust.particleCount<=lifted,"Rapid knocks stacked dust clouds");
                Rest(1.1f);
                Check(dust.particleCount==0,"Cabinet dust lingered");
                Check(Quaternion.Angle(rest,tv.localRotation)<.1f,"Cabinet drifted after impact");
                Tap(Part.Coffee,.79f);
                Shot("CupInterior");
                Rest(1);
                Rig.To(ViewMode.Bench);
                Rest(.9f);
                Tap(Part.Driver,.2f);
                var scratches = Sequence.Scratches;
                Vector2 Wood(float x) => Scene.Project(new Vector3(x,.006f,-2.36f));
                Step(Wood(-1),true,true);
                for (int i=1;i<=45;i++) Step(Wood(-1+i*.047f),held:true);
                Check(scratches.Active && scratches.Marks>36 && Vector3.Distance(
                    Scene[Part.Driver].transform.position,scratches.Tip.position)<.01f,"Tip is not following wood");
                Check(chips.particleCount>0,"No wood lifted from cut");
                Shot("ScratchedWood");
                int count = scratches.Marks;
                for (int i=0;i<1f/Dt;i++) Step(last,held:true);
                Check(count==scratches.Marks && chips.particleCount==0,"Stationary driver kept scraping");
                Step(last,up:true);
                Check(!scratches.Active,"The scratch did not stop");
                Step(Scene.Project(Vector3.zero),true,true);
                Check(!scratches.Active && chips.particleCount==0,"Cut into the mat");
                Step(last,up:true);
                Step(last,rightDown:true);
                Step(last,rightUp:true);
                WaitFor(VisitStage.Knocking,10);
                Rig.To(ViewMode.Room);
                Rest(1.1f);
                Check(snow.particleCount==0,"Snow entered the shut window");
                Tap(Part.Handle,.46f);
                Check(snow.particleCount>0 && Intro.hatch.Angle>.24f,"Opening the sash missed the gust");
                Shot("SillFlurry");
                Rest(1.3f);
                Check(snow.particleCount==0 && Intro.hatch.Angle>.99f,"Flurry continued with the hatch open");
                Debug.Log("[TLM] Paused About, cabinet dust, coffee, wood contact, mat protection and window gust passed.");
            }

            public void CollectionPayment()
            {
                TakeNew(Client.Nina);
                var job = Current;
                job.Complete();
                Shift.Storage.SwitchTo(null);
                Rest(1.6f);
                Intro.Call(new ShiftSchedule.Visit(job,true,Shift.Day.Clock));
                Window(job.Client,true);
                WaitFor(VisitStage.Select,4);
                Rest(1.1f);
                var at = At(Part.Offer);
                Click(at);
                if (!Flag("-rapidTap"))
                {
                    WaitFor(VisitStage.Payment,2);
                    Rest(.95f);
                    Check(Intro.ConfirmingPayment && !job.Paid && (at-At(Part.Offer)).magnitude<5,
                        "Selection moved or accepted money on the first click");
                    Shot("WatchPayment");
                }
                Click(Flag("-cash") ? At(Part.Banknotes) : at);
                WaitFor(VisitStage.Thanks,2);
                Click(last);
                Check(job.Paid && job.Delivered && Shift.Day.Revenue==job.Profile.price &&
                    Shift.Day.Served==1,"Collection did not settle exactly once");
                Debug.Log("[TLM] Collection payment passed. Cash "+Flag("-cash")+", rapid "+Flag("-rapidTap"));
            }

            // Read the renderer after input, while the piece is still leaving its seat.
            // This also catches a hover update overwriting the reflection block.
            static void CheckLift(Transform piece)
            {
                if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
                var block = new MaterialPropertyBlock();
                foreach (var face in piece.GetComponentsInChildren<MeshRenderer>())
                {
                    face.GetPropertyBlock(block);
                    if (block.GetVector("_ContactOrigin").w > 0 && block.GetVector("_ContactSweep").w > 0) return;
                }
                throw new InvalidOperationException("Missing lift reflection on "+piece.name);
            }

            void Tap(Part target, float settle = .52f, Transform lifted = null)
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
                if (lifted) CheckLift(lifted);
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
                else Rest(WatchThrowController.CatchTime+.14f);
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
                var drawer = Shift.cabinet.slots[(int)slot];
                float travel = drawer.closed.z - drawer.face.transform.localPosition.z;
                Check(travel > .15f && travel < .21f && Shift.cabinet.Open == Drawer.None &&
                    drawer.socket.feedback.Prompt == 0 && Current.Required == slot,
                    "Suggested drawer did not peek, or exposed stock before the click: "+slot);
                Shot(slot+"-Lit");
                Tap(Part.Springs+(int)slot,1.27f);
                Check(Shift.cabinet.Open == slot && drawer.openness == 1 && drawer.socket.feedback.Prompt > 0,
                    "Wrong drawer or unlit stock");
                Shot(slot+"-Open");
                Tap(Part.PinSupply+(int)slot,2.4f);
                Check(Current.Required == Drawer.None && !Shift.cabinet.Busy,"Part did not reach tray");
            }

            public void FinishDigital()
            {
                if (Rig.Mode != ViewMode.Work) Tap(Part.Workpiece,1.16f);
                Tap(Part.Plate,lifted:((DigitalRepair)Current.Kit).lid);
                Shot("Clamp");
                Tap(Part.Fault,.95f);
                Check(Current.Kit.Holding,"Removed clamp screw was not held");
                Tap(Part.Tray,.43f);
                Supply(Drawer.Screws);
                Tap(Part.Insert,.17f);
                Tap(Part.Seat);
                Tap(Part.Insert,.12f);
                Shot("Digital-ClampTurn");
                Tap(Part.Insert,1.76f);
                Check(Current.Kit.Hits == 1,"Delay should cost one step");
                var plate = Scene[Part.Plate].feedback;
                Check(plate.Prompt == 0,"Caseback lit before the clamp was secure");
                for(int i=0;i<4;i++) Tap(Part.Insert,.19f);
                Check(Current.Kit.StepId == JobStep.ReturnPlate,"Battery clamp not secured");
                if (Flag("-digitalManual"))
                {
                    Rig.To(ViewMode.Bench);
                    Step(Scene.Project(Vector3.right*.91f));
                    Rest(.94f);
                    Shot("Digital-ReturnPlate");
                }
                Check(plate.surfaces.Length > 0 && plate.Prompt > .6f && Scene[Part.Insert].feedback.Prompt == 0
                    && Scene[Part.FastenerA].feedback.Prompt == 0 && Scene[Part.FastenerB].feedback.Prompt == 0,
                    "The caseback in the tray must be the only illuminated part after securing the clamp");
                Tap(Part.Plate);
                Check(plate.Prompt == 0 && Current.Kit.StepId == JobStep.Refit,"Caseback still lit during refit");
                if (Rig.Mode != ViewMode.Work) Tap(Part.Workpiece,1.16f);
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
                Rest(WatchThrowController.CatchTime+.91f);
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
                Tap(Part.Cover,.43f,Intro.delivery.cracks.parent);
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
                        Check(Intro.ConfirmingPayment && Scene[Part.Offer].feedback.Prompt > .35f,
                            "Selected watch did not stay available for payment");
                        Tap(record.Slot%2==0 ? Part.Offer : Part.Banknotes,.01f);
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
