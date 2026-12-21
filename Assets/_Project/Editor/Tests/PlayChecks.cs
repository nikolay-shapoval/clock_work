using System;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        const string TestSession = "LastMinute.ReplayActive";
        static IEnumerator replay;
        static int exitStatus;
        static bool errors;

        [MenuItem("Tools/Clock Work/Tests/Visitor shift")]
        public static void PlayChecks()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            Validate();
            PlanTest(Scenario);
            SessionState.SetBool(TestSession,true);
            if (!Application.isBatchMode) EditorApplication.EnterPlaymode();
            else
            {
                double start = EditorApplication.timeSinceStartup;
                void AfterImport()
                {
                    if (EditorApplication.timeSinceStartup - start < 1.5 || EditorApplication.isCompiling ||
                        EditorApplication.isUpdating) return;
                    EditorApplication.update -= AfterImport;
                    EditorApplication.EnterPlaymode();
                }
                EditorApplication.update += AfterImport;
            }
        }

        [InitializeOnLoadMethod]
        static void MonitorPlayback() => EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool(TestSession,false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                errors = false;
                Application.logMessageReceived += RecordError;
                replay = RunChecks();
                EditorApplication.update += RunFrame;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(TestSession);
                if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(TestSession + ".exit",1));
            }
        };

        static void RecordError(string text, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) errors = true;
        }

        static void RunFrame()
        {
            try
            {
                if (replay.MoveNext()) return;
                Check(!errors,"Runtime logged an error.");
                Debug.Log("[TLM] PASS. Selected workshop input scenario completed.");
                exitStatus = 0;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                exitStatus = 1;
            }
            Application.logMessageReceived -= RecordError;
            EditorApplication.update -= RunFrame;
            SessionState.SetInt(TestSession + ".exit",exitStatus);
            EditorApplication.ExitPlaymode();
        }

        static IEnumerator AwaitReload(GameManager manager, Session expected)
        {
            Check(manager.State == Session.Reloading,"Reload button ignored");
            double limit = EditorApplication.timeSinceStartup + 26;
            while (manager && EditorApplication.timeSinceStartup < limit)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            }
            Check(!manager,"Scene failed to reload.");
            yield return null;
            var fresh = Object.FindAnyObjectByType<GameManager>();
            Check(fresh && fresh.State == expected,"Unexpected state after reload.");
            fresh.enabled = false;
            Check(fresh.Game.Stage == RepairStage.Examine && fresh.Game.Statistics.Mistakes == 0 &&
                fresh.opening.Stage == VisitStage.Watching && !fresh.opening.stop.Active &&
                !fresh.opening.payment.Accepted && !fresh.opening.delivery.Landed &&
                fresh.shift.Day.Revenue == 0 && fresh.shift.Day.Served == 0 && fresh.shift.Day.Orders.Count==0,
                "Old state survived a restart");
            foreach (var slot in fresh.shift.cabinet.slots)
                Check(!slot.spent && slot.part && slot.part.parent == slot.bed, "Stock missing on restart");
            foreach (var row in fresh.shift.ledger.rows)
                Check(row.owner.text.Length==0 && !row.strike.gameObject.activeSelf,"Dirty paper after restart");
        }

        // No calls to repair operations here. The harness provides only screen
        // coordinates, buttons, scroll deltas and elapsed time to the production input path.
        sealed partial class MousePath
        {
            readonly GameManager manager;
            GameProgressManager Game => manager.Game;
            RepairSequenceController Sequence => manager.repair;
            InteractionManager Scene => Sequence.scene;
            ToolController Hand => Sequence.hand;
            Vector2 last;
            static readonly float Dt = Flag("-thirty") ? 1f / 30 : 1f / 60;

            public MousePath(GameManager owner) { manager = owner; }
            Vector2 At(Part id) => Scene.Centre(id);
            Vector2 Seat(Part id) => Scene.Project(Scene.Socket(Hand.Payload,id).Anchor.position);

            void Step(Vector2 p, bool down = false, bool held = false, bool up = false,
                bool rightDown = false, bool rightUp = false, float wheel = 0, bool escape = false, bool rightHeld = false)
            {
                manager.Step(new PointerFrame(p,p-last,down,held,up,rightDown,rightHeld || rightDown,rightUp,wheel,escape),Dt);
                last = p;
            }

            void Rest(float seconds = .38f)
            {
                int frames = Mathf.CeilToInt(seconds / Dt);
                for (int i = 0; i < frames; ++i) Step(last);
            }

            void Click(Vector2 p)
            {
                Step(p);
                Step(p,true,true);
                Step(p,up:true);
            }

            void Click(Part target)
            {
                Step(At(target));
                Check(Sequence.Focus == target, $"Expected {target}, hit {Sequence.Focus} at {last} in {Game.Stage} with {Hand.Tool}.");
                Click(At(target));
            }

            void Drag(Part part, Vector2 to)
            {
                Vector2 from = At(part);
                Step(from,true,true);
                for (int i = 1; i <= 18; ++i) Step(Vector2.Lerp(from,to,i/18f),held:true);
                Step(to,up:true);
                Rest(.6f);
            }

            public void Escape() => Step(last,escape:true);
            void Cancel()
            {
                Step(last,rightDown:true);
                Step(last,rightUp:true);
                Rest();
            }

            void Expect(RepairStage stage)
            {
                Check(Game.Stage == stage,$"Expected {stage}, got {Game.Stage}. Held {Hand.Tool}, {Hand.Payload}. Focus {Sequence.Focus}");
                Debug.Log("[TLM] Play " + stage);
            }

            void Frame(string scene)
            {
                WorkshopCapture.Frame(manager, scene);
            }

            public void Start()
            {
                Rest(2.6f);
                Expect(RepairStage.Examine);
                Frame("01-Desk");
                Check(manager.State == Session.Playing && Game.Statistics.Mistakes == 0,"Initial state");
                Check(manager.AudioUnlocked,"Audio input gate");
                Check(!Scene[Part.Note],"The removed letter is still interactive");
            }

            public void Open()
            {
                Click(Part.Watch);
                Rest(1.2f);
                Expect(RepairStage.Unlatch);
                Frame("03-Dial");
                Step(last,wheel:1);
                Check(Sequence.cameraRig.Zoom > 0,"Inspect zoom");
                Cancel();
                Check(!Sequence.cameraRig.Inspecting,"Return to bench");
                Rest(.9f);
                Click(Part.Watch);
                Rest(.9f);
                ChangeCrystal();
                Click(Part.Latch);
                Rest(1.1f);
                Frame("04-Movement");
                Expect(RepairStage.Diagnose);
                Escape();
                float time = Game.Statistics.Seconds;
                Rest();
                Check(manager.State == Session.Paused && Game.Statistics.Seconds == time,"Pause clock");
                Frame("14-Pause");
                Language activeLanguage = WorkshopLanguage.Current;
                WorkshopLanguage.Select(activeLanguage == Language.English ? Language.Russian : Language.English,false);
                Check(Game.Stage == RepairStage.Diagnose && manager.State == Session.Paused, "Language changed progress");
                WorkshopLanguage.Select(activeLanguage,false);
                Escape();
            }

            void Turn(Part screw, bool clockwise, float turns)
            {
                Vector2 p = At(screw);
                Step(p,true,true);
                Check(Sequence.Active == screw,$"Could not seat {Hand.Tool} on {screw}, hit {Sequence.Focus}.");
                for (int i = 0; i <= (int)(turns * 56); ++i)
                {
                    float a = Mathf.PI * i / 28f * (clockwise ? -1 : 1);
                    Step(At(screw) + new Vector2(56 * Mathf.Cos(a),44 * Mathf.Sin(a)) * InteractionManager.UIScale,held:true);
                    if (Sequence.Active == Part.None) break;
                }
                Step(last,up:true);
            }

            public void Disassemble(int pass)
            {
                if (pass != 0)
                {
                    Click(Part.Loupe);
                    Step(At(Part.Balance));
                    Rest(.62f);
                    Frame("05-Lens");
                    Expect(RepairStage.Diagnose);
                    Step(At(Part.DamagedGear));
                    Rest(1.77f);
                    Expect(RepairStage.Unfasten);
                }
                Click(Part.Driver);
                foreach (var screw in pass == 0 ? new [] { Part.RightScrew,Part.LeftScrew } : new [] { Part.LeftScrew,Part.RightScrew })
                {
                    Turn(screw,true,.5f);
                    Check(Game.Assembly.Screw(screw).Tight,"Wrong turn advanced screw");
                    Turn(screw,false,.45f);
                    Frame("06-Screw");
                    Check(!Game.Assembly.Screw(screw).Loose,"Short turn removed screw");
                    Turn(screw,false,2.4f);
                    Check(Hand.Payload == screw,"Loose screw pickup");
                    Click(Seat(Part.Tray));
                    Rest();
                    Check(Game.Assembly.Screw(screw).InTray,"Screw deposit");
                }
                Expect(RepairStage.LiftBridge);
                Click(Part.Tweezers);
                Drag(Part.Bridge,new Vector2(39,60));
                Check(Game.Assembly.BridgeInstalled && !Hand.Busy && !Scene[Part.Bridge].movable.Dropping,
                    "Invalid bridge drop did not recover");
                Click(Part.Tweezers);
                Drag(Part.Bridge,At(Part.Tray));
                Expect(RepairStage.Extract);
                Check(Hand.Tool == Part.Tweezers && Hand.Payload == Part.None,"Bridge deposit should keep empty tweezers");
                Hand.ReturnAll();
                Rest();
                Click(Part.DamagedGear);
                Check(!Hand.Busy,"Bare-hand extraction");
                Click(Part.Tweezers);
                Click(Part.DamagedGear);
                Check(Hand.Payload == Part.DamagedGear,"Tweezers");
                Cancel();
                // A waiting customer makes right-click look up at the window.
                // Sample the tray in its new view after taking the tweezers again.
                bool lookedUp = Sequence.cameraRig.Mode == ViewMode.Room;
                Click(Part.Tweezers);
                if (lookedUp) Rest(.94f);
                Drag(Part.DamagedGear,At(Part.Tray));
                Expect(RepairStage.Replace);
                Frame("07-Empty");
                if (pass == 1)
                {
                    Cancel();
                    TiltAndInspect();
                }
            }

            void TiltAndInspect()
            {
                Vector2 origin = At(Part.Watch);
                Step(origin,true,true);
                Check(Sequence.watch.inspection.Dragging, "Watch did not start turning");
                Step(origin + new Vector2(82,11)*InteractionManager.UIScale,held:true);
                Step(last,up:true);
                Rest();
                Check(Quaternion.Angle(Sequence.watch.transform.rotation,Quaternion.identity)>9,"Inspection rotation");
                foreach (var item in Scene.objects)
                    if (item.movable)
                        Check(Vector3.Distance(item.movable.home.position,item.transform.position)<.004f,
                            "Part left its seat during inspection " + item.id);
                Cancel();
                Rest(.83f);
                Click(Part.Watch);
                Rest(.97f);
            }

            public void Assemble(int pass)
            {
                Click(Part.SpareGear);
                Step(Seat(Part.Spindle));
                Check(!Sequence.Aligning,"Misaligned gear was accepted.");
                Click(last);
                Check(Game.Assembly.Gear == GearState.Empty && Hand.Payload == Part.SpareGear,"Bad orientation lost gear");
                if (pass == 0)
                    for (int i = 0; i < 4; ++i) Step(last,wheel:-1);
                else
                {
                    Step(last,rightDown:true);
                    Step(last-Vector2.right*48*InteractionManager.UIScale,rightHeld:true);
                    Step(last,rightUp:true);
                    Step(Seat(Part.Spindle));
                }
                Check(Sequence.Aligning,"No wheel preview");
                Rest(); Frame("08-Install");
                Click(last);
                Rest();
                Expect(RepairStage.RefitBridge);
                if (pass == 1) TiltAndInspect();
                Click(Part.Tweezers);
                Click(Part.Bridge);
                Step(Seat(Part.Bridge));
                for (int i = 0; i < 5; ++i) Step(last,wheel:1);
                Check(Sequence.Aligning,"No bridge preview");
                Click(last);
                Rest();
                Expect(RepairStage.Fasten);
                Click(Part.Driver);
                foreach (Part id in new[] { Part.LeftScrew,Part.RightScrew })
                {
                    Click(id);
                    Check(Hand.Payload==id,"Finding screw in tray");
                    Part hole = (id == Part.LeftScrew) == (pass == 0) ? Part.RightHole : Part.LeftHole;
                    Click(Seat(hole));
                    Rest();
                    Check(Game.Assembly.Screw(id).Hole == hole,"Returning a screw");
                    Turn(id,true,1.7f);
                    Rest();
                }
                Expect(RepairStage.Wind);
            }

            public void Regulate(int pass)
            {
                Click(Part.Key);
                Rest(.42f); Frame("09-Wind");
                Turn(Part.Arbor,true,4.5f);
                Expect(RepairStage.Wind);
                Check(Game.Spring.Tension < .6f,"Spring did not unwind after slip.");
                Turn(Part.Arbor,true,1.28f);
                Expect(RepairStage.Regulate);
                Rest();
                Click(Part.Driver);
                Rest(.42f); Frame("10-Timing");
                Vector2 start = At(Part.Adjuster);
                float travel = Mathf.Max(105,Screen.height*.34f) / Sequence.cameraRig.Sensitivity;
                Step(start,true,true);
                Check(Sequence.Active == Part.Adjuster,"Unable to grab regulator");
                Step(start + Vector2.right*travel,held:true);
                Check(Game.Balance.Offset > 0,"Fast adjustment");
                Step(start + Vector2.right*travel*.77f,held:true);
                Step(last,up:true);
                Rest(4);
                Expect(RepairStage.Close);
                Check(Game.Balance.Locked && Game.Balance.Beats > 4,"Locked beat");
            }

            public void Finish()
            {
                Rest(1.5f);
                var seconds = Sequence.watch.hands.seconds;
                var before = seconds.rotation;
                Click(Part.Cover);
                Expect(RepairStage.Closing);
                Rest(2.4f);
                Check(Quaternion.Angle(before,seconds.rotation) >= 2,"Seconds hand did not advance");
                Expect(RepairStage.Complete);
                Check(!Sequence.watch.lid.Open,"Repaired watch was packed open");
            }

            public void EndScreen()
            {
                Frame("13-End");
                Check(manager.ui.duration.text.Contains(Shift.Day.Revenue.ToString()),"Localized end time");
                Check(manager.State == Session.Finished && manager.ui.end.alpha > .9f,"End screen");
                manager.ui.credits.onClick.Invoke();
                Check(manager.ui.creditPanel.activeInHierarchy,"Credits");
                Frame("15-Credits");
                manager.ui.closeCredits.onClick.Invoke();
            }
        }
    }
}
