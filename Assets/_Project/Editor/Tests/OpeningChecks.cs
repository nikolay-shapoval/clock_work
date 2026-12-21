using System.Collections;
using UnityEditor;
using UnityEngine;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        sealed partial class MousePath
        {
            public void SuspendedCatch(bool miss)
            {
                Window(Client.Gagik);
                WaitFor(VisitStage.Payment,7);
                Rest(.55f);
                Tap(Part.Banknotes,.01f);
                var watch = Scene[Part.Watch];
                float radius = watch.minimumRadius;
                WaitFor(VisitStage.Suspended,3);
                var centre = At(Part.Watch);
                float initial = watch.minimumRadius;
                var start = Rig.transform.position;
                var pose = watch.transform.position;
                var hand = Intro.visitor.toss.wrist.position;
                float snow = Shift.winter.Elapsed;
                float tv = Intro.television.SignalTime;
                var hud = Sequence.hints;
                Check(!hud.dial.transform.Find("Tap watch") && !hud.turnPlate.gameObject.activeSelf && hud.dial.alpha==1,
                    "The catch should show only the countdown ring");
                Shot("StillStart");
                int frames = 0;
                while (Intro.Catching && frames*Dt < 3.2f)
                {
                    bool aim = !miss && frames*Dt >= 1.2f;
                    bool press = miss ? frames == 16 : frames*Dt >= 2.87f;
                    Vector2 point = aim ? centre+Vector2.right*(initial*.72f*InteractionManager.UIScale) : Vector2.one*6;
                    Step(point,press,press);
                    frames++;
                    if (!Intro.Catching) break;
                    Check(Shift.winter.Elapsed==snow && Intro.television.Suspended &&
                        Intro.television.SignalTime==tv && watch.transform.position==pose &&
                        hand==Intro.visitor.toss.wrist.position,"The frozen workshop advanced");
                    Check(Vector2.Distance(centre,At(Part.Watch))<1 && watch.minimumRadius<=initial*1.04f,
                        "Catch target moved or zoom was excessive");
                    Check(!hud.turnPlate.gameObject.activeSelf && hud.arc.color==(aim ? hud.mint : hud.cream),
                        "Unexpected catch prompt or ring colour");
                    if (frames==Mathf.RoundToInt(.32f/Dt)) Shot("StillEarly");
                    if (frames==Mathf.RoundToInt(.94f/Dt))
                    {
                        Check(Vector3.Distance(start,Rig.transform.position)>.012f,"Missing slight movement");
                        Shot("StillMiddle");
                    }
                    if (!miss && frames==Mathf.RoundToInt(1.43f/Dt))
                    {
                        Check(Shift.Focus==Part.Watch && hud.cursor.sprite==hud.cursors[(int)PointerIcon.Valid],
                            "The catch must use the regular target cursor");
                        Shot("StillLocked");
                        var eye = Rig.transform.position;
                        float left = hud.arc.fillAmount;
                        Escape(); Rest(3.2f); Escape();
                        Check(eye==Rig.transform.position && left==hud.arc.fillAmount,"Pause consumed catch time");
                    }
                    if (frames==Mathf.RoundToInt(2.71f/Dt)) Shot("StillLate");
                }
                float played = frames*Dt;
                Debug.Log($"[TLM] Catch input window: {frames} frames, {played:F3} seconds active. Miss: {miss}");
                Check(miss ? Mathf.Abs(played-3)<=Dt+.001f : played>2.8f && played<3,
                    "Catch deadline or late input changed");
                Step(last,up:true);
                Check(hud.dial.alpha==0,"Catch cue still visible after release");
                Check(!Intro.stop.Active && !Intro.television.Suspended && watch.minimumRadius==radius &&
                    Intro.delivery.Outcome==(miss ? Handoff.DroppedAndDamaged : Handoff.CaughtCleanly),
                    "Catch target or release");
                Rest(.14f);
                Shot(miss ? "StillFalling" : "StillTaken");
                Rest(.86f);
                Check(Shift.winter.Elapsed>snow && Intro.television.SignalTime>tv &&
                    Shader.GetGlobalFloat("_TLMStillness")==0,
                    "Catch effect did not release");
                Write();
                Check(Current.Pocket && Intro.delivery.cracks.gameObject.activeSelf==miss,"Catch handoff");
                Debug.Log("[TLM] Frozen world, subtle sway, late click and handoff: "+Intro.delivery.Outcome);
            }

            void WaitFor(VisitStage goal, float seconds)
            {
                for (int i=0; i<seconds/Dt && manager.opening.Stage != goal; ++i) Step(last);
                Check(manager.opening.Stage == goal, $"Expected {goal}, reached {manager.opening.Stage} at {last}.");
            }

            void RemotePress(Part button)
            {
                var point = At(button);
                Step(point);
                Check(manager.opening.Focus == button, $"Missed {button} at {point}. Hit {manager.opening.Focus}.");
                Click(point);
                Rest(.32f);
            }

            IEnumerator WaitForPicture()
            {
                // Yield real player frames for asynchronous platform video decoding.
                var tv = manager.opening.television;
                double lastSample = EditorApplication.timeSinceStartup;
                double deadline = lastSample + 14;
                while (tv.Status != ReceptionState.Live && tv.Status != ReceptionState.Local &&
                       tv.Status != ReceptionState.Static && EditorApplication.timeSinceStartup < deadline)
                {
                    double now = EditorApplication.timeSinceStartup;
                    if (tv.Status == ReceptionState.Tuning || now-lastSample >= Dt)
                    {
                        Step(last);
                        lastSample = now;
                    }
                    EditorApplication.QueuePlayerLoopUpdate();
                    yield return null;
                }
                Check(tv.Status == ReceptionState.Local || tv.Status == ReceptionState.Live,
                    $"No decoded programme on {tv.Index+1}. Network {tv.Connection}, fallback {tv.Fallback}.");
                Rest(.36f);
            }

            public IEnumerator TVQuality()
            {
                var tv = Intro.television;
                Step(At(Part.TVCabinet));
                var wait = WaitForPicture();
                while (wait.MoveNext()) yield return wait.Current;
                int channel = tv.Index;
                float volume = tv.Volume;
                var levels = new[] {Reception.Weak,Reception.Good,Reception.NearLoss,
                    Reception.SevereInterference,Reception.VeryWeak};
                var interference = new[] {.43f,.10f,2.18f,1.48f,.89f};
                var high = new[] {230f,145f,690f,470f,340f};
                var low = new[] {3400f,4900f,1250f,1820f,2650f};
                var distortion = new[] {.055f,.018f,.59f,.36f,.18f};
                var speaker = Intro.sound.speaker;
                for (int i=0;i<levels.Length;i++)
                {
                    Tap(Part.TVCabinet,.58f);
                    Check(tv.Quality == levels[i] && tv.Index == channel && tv.Volume == volume,
                        "A cabinet strike did not cycle the five signals");
                    Check(Mathf.Approximately(tv.screen.material.GetFloat("_Signal"),interference[i]),
                        "CRT did not receive the selected signal strength");
                    Check(Mathf.Approximately(speaker.GetComponent<AudioHighPassFilter>().cutoffFrequency,high[i]) &&
                        Mathf.Approximately(speaker.GetComponent<AudioLowPassFilter>().cutoffFrequency,low[i]) &&
                        Mathf.Approximately(speaker.GetComponent<AudioDistortionFilter>().distortionLevel,distortion[i]),
                        "A cabinet strike did not change receiver sound");
                    Shot("TV-"+levels[i]);
                }
                Tap(Part.TVPower);
                Check(!tv.Power,"Cabinet power");
                Tap(Part.TVCabinet);
                Check(tv.Quality == Reception.VeryWeak,"An unpowered TV changed reception");
                Debug.Log("[TLM] Five CRT picture and audio reception levels, cabinet strikes and power checked.");
            }

            void CheckWallTime(OpeningSequenceController intro)
            {
                var wall = intro.GetComponentInChildren<WallTimeDisplay>();
                wall.Display(new System.DateTime(2026,3,31,15,0,32));
                Check(wall.weeks[2].text.Contains(">19<") && wall.heading.text=="19 DECEMBER 2003" &&
                    Vector3.Distance(wall.today.localPosition,new Vector3(.27f,WallTimeDisplay.WeekY(2),-.151f))<.001f,
                    "Friday 19 December 2003");
                Check(Mathf.Abs(wall.second.localEulerAngles.y-192)<.01f &&
                    Mathf.Abs(wall.minute.localEulerAngles.y-3.2f)<.01f &&
                    Mathf.Abs(wall.hour.localEulerAngles.y-90.267f)<.01f,"Wall clock hand angles");
                WorkshopLanguage.Select(Language.Russian,false);
                wall.Display(new System.DateTime(2028,12,31,23,59,59));
                Check(wall.heading.text=="19 ДЕКАБРЯ 2003" && wall.weeks[4].text.Contains(">31<") &&
                    wall.weeks[5].text.Length==0,"Russian calendar");
                wall.Display(new System.DateTime(2029,1,1));
                Check(wall.heading.text=="19 ДЕКАБРЯ 2003" && wall.weeks[0].text.Contains(">1<") &&
                    wall.hour.localRotation==Quaternion.identity && wall.minute.localRotation==Quaternion.identity &&
                    wall.second.localRotation==Quaternion.identity,"Local midnight keeps the workshop date");
                WorkshopLanguage.Select(Language.English,false);
                wall.Display(System.DateTime.Now);
            }

            // Exercise the real bench controls without relying on third-party
            // stations or turning an offline test into an outbound request.
            void CheckRadio()
            {
                var radio = Sequence.Radio;
                var presets = radio.stations;
                var volume = radio.Volume;
                Check(!radio.Power && !radio.speaker.isPlaying,"Radio starts off");
                radio.stations = new[] {new RadioStation {name="A"},new RadioStation {name="B"}};
                var power = At(Part.Radio);
                var tuner = At(Part.RadioTuner);
                Click(power);
                Check(radio.State==RadioState.NoSignal && radio.TVLevel==1,"Offline radio");
                Step(power,wheel:volume>.5f ? -1 : 1);
                Check(!Mathf.Approximately(volume,radio.Volume),"Volume knob");
                Step(power,wheel:volume>.5f ? 1 : -1);
                Click(tuner);
                Check(radio.Index==1 && radio.Power,"Next radio station");
                Step(tuner,wheel:-1);
                Check(radio.Index==0,"Previous radio station");
                Click(power);
                Check(!radio.Power && !radio.speaker.clip,"Radio release");
                radio.stations = presets;
            }

            public IEnumerator Opening(int pass)
            {
                WorkshopLanguage.Select(Language.English,false);
                var intro = manager.opening;
                var tv = intro.television;
                Check(manager.State == Session.Arrival && tv.Power && intro.Stage == VisitStage.Watching &&
                    !Sequence.watch.isActiveAndEnabled && !intro.payment.Accepted && !intro.ashtray.Out &&
                    intro.ashtray.target.Available && intro.ashtray.smoke.enabled,"Opening reset");
                if (pass==0) Check(!manager.AudioUnlocked,"Audio started before a gesture");
                var centre = new Vector2(Screen.width*.48f,Screen.height*.43f);
                Step(centre);
                if (pass==0 || pass==1)
                {
                    var wait=WaitForPicture();
                    while(wait.MoveNext()) yield return null;
                }
                Rest(1.02f);
                Frame("00-Workshop");
                if (pass==0)
                {
                    bool alreadyKnocking = intro.Waiting;
                    WaitFor(VisitStage.Knocking,9);
                    int beforeKnock = intro.hatch.Knocks;
                    if (alreadyKnocking)
                    {
                        for (int i=0;i<19/Dt && intro.hatch.Knocks==beforeKnock;i++) Step(last);
                        Check(intro.hatch.Knocks>beforeKnock,"Missing repeat");
                    }
                    int knocks = intro.hatch.Knocks;
                    Rest(.22f);
                    Check(intro.hatch.glass.localPosition.magnitude > .01f && intro.hatch.handle.Prompt > .35f,
                        "The glass or handle did not react to a knock");
                    Rest(11);
                    Check(intro.hatch.Knocks==knocks && intro.hatch.handle.Prompt > .35f,"Premature retry");
                    for (int i=0;i<7.1f/Dt && intro.hatch.Knocks==knocks;i++) Step(last);
                    Check(intro.hatch.Knocks==knocks+1 && intro.hatch.Angle<.01f,"Retry knock");
                    Rest(1.46f);
                    Check(Quaternion.Angle(intro.hatch.latch.localRotation,Quaternion.identity)>2 &&
                        intro.hatch.Angle == 0,"No handle tug after a reminder");
                    Frame("ReminderGrip");
                    Rest(.82f);
                    Check(Quaternion.Angle(intro.hatch.latch.localRotation,Quaternion.identity)<.01f,
                        "Handle did not settle");
                    Rest(18.21f);
                    Check(intro.hatch.Knocks==knocks+2 || intro.hatch.Knocks==knocks+3,"Missing repeat");
                }

                if (pass==0)
                {
                    CheckWallTime(intro);
                    CheckRadio();
                    var ash = intro.ashtray;
                    var point = At(Part.Ashtray);
                    Step(point);
                    Check(intro.Focus == Part.Ashtray && !ash.Out,"Ashtray target");
                    Click(point);
                    Rest(.37f);
                    Check(ash.Out && !ash.ember.enabled && ash.smoke.enabled && ash.ashes.activeSelf,
                        "Ember fades before smoke");
                    Click(point);
                    Rest(1.42f);
                    Check(!ash.smoke.enabled && !ash.target.Available && !intro.Serving,
                        "Extinguishing the cigarette triggered a second action");
                    // Pick up by the unlabelled bottom grip.
                    Click(Scene.Project(intro.remote.body.transform.TransformPoint(new Vector3(0,.1f,-.863f))));
                    Rest(.57f);
                    Check(intro.remote.Held,"Remote pickup");
                    float volume=tv.Volume;
                    RemotePress(Part.VolumeUp);
                    Check(tv.Volume>volume,"Raised TV level");
                    Frame("00-Remote");
                    RemotePress(Part.VolumeDown);
                    Check(Mathf.Abs(tv.Volume-volume)<.001f,"Reduced TV level");
                    int previous=tv.Index;
                    RemotePress(Part.ChannelUp);
                    Check(previous!=tv.Index,"Next station");
                    var wait=WaitForPicture();
                    while(wait.MoveNext()) yield return null;
                    Frame("00-Channel");
                    RemotePress(Part.ChannelDown);
                    Check(previous==tv.Index,"Previous station");
                    // Isolated fixture for disabled slots, wraparound and loss
                    // of reception. Leave the user's assets untouched.
                    var stations = tv.channels;
                    var empty = ScriptableObject.CreateInstance<TVChannel>();
                    var disabled = ScriptableObject.CreateInstance<TVChannel>();
                    empty.station = "TEST";
                    disabled.available = false;
                    var list = new TVChannel[previous+3];
                    list[previous] = tv.Channel;
                    list[previous+1] = disabled;
                    list[previous+2] = empty;
                    tv.channels = list;
                    RemotePress(Part.ChannelUp);
                    Check(tv.Channel==empty && tv.Status==ReceptionState.Static,"Disabled channel or no signal");
                    RemotePress(Part.ChannelUp);
                    Check(tv.Index==previous,"Next channel did not wrap");
                    tv.channels = stations;
                    Object.Destroy(empty);
                    Object.Destroy(disabled);
                    RemotePress(Part.Power);
                    Check(!tv.Power && !tv.spill.enabled && tv.Status==ReceptionState.Off,"CRT shut down");
                    Frame("00-Off");
                    RemotePress(Part.Power);
                    Check(tv.Power && tv.spill.enabled && tv.Index==previous,"CRT resumed");
                    Debug.Log("[TLM] Five remote keys and local decoding verified");
                }
                if (pass==2) RemotePress(Part.Power);
                if (pass==1) Check(!intro.remote.Held,"Visitor must not need the remote");
                Escape();
                float clock=tv.SignalTime;
                Rest(.42f);
                Check(tv.SignalTime==clock && manager.State==Session.Paused,"Pause while watching");
                Escape();
                WaitFor(VisitStage.Knocking,9);
                if (pass==2) Check(!tv.Power,"Knock changed TV power");
                Frame("00-Knock");
                if (pass==1)
                    manager.Step(new PointerFrame(At(Part.Handle),Vector2.zero,activate:true),Dt);
                else
                    Click(At(Part.Handle));
                Check(intro.Stage==VisitStage.Opening && intro.hatch.LatchedOpen,"Window did not open by click or keyboard");
                WaitFor(VisitStage.Approach,2);
                Check(intro.hatch.handle.Prompt == 0,"Handle remains lit after opening");
                Rest(1.88f);
                Frame("00-Visitor");
                WaitFor(VisitStage.Payment,4);
                Rest(.6f);
                Frame("00-Offer");
                Click(At(Part.Banknotes));
                Check(intro.payment.Accepted,"Banknotes not accepted");
                WaitFor(VisitStage.Flight,2);
                Rest(.182f);
                Frame("00-Throw");
                WaitFor(VisitStage.Suspended,1);
                var pose=Sequence.watch.transform.position;
                var face=intro.visitor.head.position;
                clock=tv.SignalTime;
                Step(centre);
                Rest(.49f);
                Check(intro.stop.Active && tv.Suspended && tv.SignalTime==clock &&
                    Sequence.watch.transform.position==pose && intro.visitor.head.position==face,
                    "Time stop moved the scene");
                Check(Shader.GetGlobalFloat("_TLMStillness")>.95f,"Missing time stop colour change");
                Frame("00-Catch");
                if (pass==3) yield break;
                if (pass==0)
                {
                    Escape(); Rest(3.15f); Escape();
                    Check(intro.Catching && tv.Suspended,"Pause consumed the catch opportunity");
                }
                if (pass!=1)
                    Click(At(Part.Watch)+Vector2.right*(Screen.height*.069f));
                else
                {
                    Click(Vector2.one*6);
                    Rest(WatchThrowController.CatchTime-.73f);
                    Check(intro.Catching,"Catch expired early");
                    Rest(.39f);
                }
                Check(intro.Stage==VisitStage.Reaction && !intro.stop.Active && !tv.Suspended,
                    "World did not resume");
                Check(intro.delivery.Outcome==(pass==1 ? Handoff.DroppedAndDamaged : Handoff.CaughtCleanly),
                    "Wrong catch outcome");
                Rest(1.05f);
                Check(tv.SignalTime>clock && tv.Power==(pass!=2),"TV after catch");
                if (pass==1) Check(intro.visitor.Angry && intro.delivery.shards[0].gameObject.activeSelf,"Drop reaction");
                Frame("00-Response");
                Rest(1.72f); Frame("00-Farewell");
                Write();
                Check(manager.State==Session.Playing && intro.delivery.Landed && !intro.visitor.gameObject.activeSelf &&
                    intro.delivery.cracks.gameObject.activeSelf==(pass==1),"Watch handoff");
                Check(tv.Power==(pass!=2) && !tv.Suspended &&
                    Shader.GetGlobalFloat("_TLMStillness")==0,"Receiver state changed during handoff");
                Check(Game.Stage==RepairStage.Examine && Game.Statistics.Mistakes==0,
                    "The opening advanced the repair");
                Debug.Log($"[TLM] Opening pass {pass} {intro.delivery.Outcome}. Repair ready.");
            }
        }
    }
}
