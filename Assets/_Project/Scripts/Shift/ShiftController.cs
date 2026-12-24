using System;
using UnityEngine;

namespace LastMinute
{
    /// <summary>Routes a single input sample and one tick to the counter, the
    /// active repair or the desk. A knock is a background event, never a camera cut.</summary>
    public sealed partial class ShiftController : MonoBehaviour
    {
        [Range(3,5)] public int orders = 3;
        [Tooltip("0 = random. Use a fixed non-zero seed to repeat a shift in the editor.")]
        public int seed;
        public CustomerProfile[] profiles;
        public OrderLedger ledger;
        public PartsCabinet cabinet;
        public WinterWindow winter;
        public ShiftSchedule Day { get; private set; }
        public OrderStorage Storage { get; private set; }
        public Part Focus { get; private set; }
        public bool StartedWork { get; private set; }
        public float Seconds { get; private set; }
        public bool Finished => ledger.Finished;
        GameManager manager;
        OpeningSequenceController opening;
        RepairSequenceController repair;
        WorkbenchCameraController cameraRig;
        InteractionManager scene;
        ToolController hand;
        WorkshopEffects effects;
        Predicate<Part> allowed;
        WorkOrder Active => Storage.Active;
        RepairKit Kit => Storage.Kit;
        bool DeskView => cameraRig.Mode == ViewMode.Room || cameraRig.Mode == ViewMode.Bench;
        bool ClosingPocket => Storage.Pocket && manager.Game.Stage == RepairStage.Closing;
        bool Closing => Day.Finished && opening.Finished;
        bool Motion => Storage.Busy || cabinet.Busy;
        float idle;
        float mediaLevel = 1;
        bool working;
        const string Last = "LastMinute.PreviousVisitor";

        public void Initialize(GameManager game)
        {
            manager = game;
            repair = game.repair;
            cameraRig = repair.cameraRig;
            hand = repair.hand;
            scene = repair.scene;
            opening = game.opening;
            allowed = MayTouch;
            orders = Mathf.Clamp(orders,3,5);
            foreach (var profile in profiles)
            {
                if (profile.client == Client.Gagik) repair.WindHoldSeconds = profile.period;
                if (profile.portrait) profile.portrait.gameObject.SetActive(false);
                if (profile.kit) profile.kit.Initialize(game);
            }
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool("LastMinute.ReplayActive",false))
            {
                orders = UnityEditor.SessionState.GetInt("LastMinute.ReplayCount",3);
                seed = UnityEditor.SessionState.GetInt("LastMinute.ReplaySeed",1);
            }
#endif
            Day = new ShiftSchedule(profiles,orders,
                seed == 0 ? Guid.NewGuid().GetHashCode() : seed,seed == 0 ? PlayerPrefs.GetInt(Last,-1) : -1,opening.firstKnock);
            winter.Initialize(opening,profiles);
            effects = new WorkshopEffects(transform,opening,repair.Scratches);
            ledger.Initialize(Day,cameraRig,opening.sound);
            repair.PrepareCrystal(game);
            cabinet.Initialize(game,profiles);
            Storage = new OrderStorage(game,ledger);
            var ruler = repair.Scratches.transform.Find("Worn ruler");
            if (ruler && ruler.TryGetComponent(out MeshRenderer edge))
                scene[Part.MatEdge].feedback.surfaces = new Renderer[]{ edge };
            scene[Part.Customer].feedback.surfaces = Array.Empty<Renderer>();
            scene[Part.Offer].feedback.surfaces = Array.Empty<Renderer>();
        }

        void OnDestroy() => effects?.Detach();

        public void Begin()
        {
            if (seed == 0)
            {
                PlayerPrefs.SetInt(Last,(int)Day.First);
                PlayerPrefs.Save();
            }
            manager.ui.Darken(1);
            opening.Begin();
        }

        public void Pause()
        {
            Storage.Suspend();
            repair.ReleaseGesture();
            repair.Radio.TrackKnob(default,false);
        }

        public void Step(PointerFrame input, float dt)
        {
            Seconds += dt;
            repair.Radio.TrackKnob(input,scene.DirectTouch);
            if (Seconds < 1.15f) manager.ui.Darken(1-Mathf.SmoothStep(0,1,Seconds/.92f));
            var hints = repair.hints;
            hints.HideGuide();
            bool wasCatching = opening.Catching;
            if (!wasCatching)
            {
                if (opening.Waiting) opening.KnockStep(dt);
                opening.hatch.Step(dt);
                winter.Step(dt);
                Storage.Step(dt);
                cabinet.Step(dt,opening.Serving || Motion || ledger.Open ? Drawer.None : Active?.Required ?? Drawer.None);
                ledger.Step(dt,opening.Choosing,opening.Chosen);
            }

            UpdateToolPrompts(dt);
            scene[Part.MatEdge].feedback.Prompt = opening.Waiting && cameraRig.Mode != ViewMode.Room ?
                .18f+.13f*Mathf.Cos(Day.Clock*4.8f) : 0;
            if (Closing)
            {
                if (!ledger.Signing && !ledger.Finished) ledger.Sign();
                Focus = Part.None;
                Present(input,dt);
            }
            else
            {
                if (!opening.Serving && !Motion && !ledger.Writing)
                {
                    if (input.Down || input.Held) idle = 0;
                    else idle += dt;
                    working = Active != null && !ClosingPocket && !ledger.Open && (idle < 4 ||
                        cameraRig.Mode == ViewMode.Watch || cameraRig.Mode == ViewMode.Work || hand.Busy);
                    Day.Advance(dt,working);
                    if (!opening.Waiting && Day.TryNext(out var visit)) opening.Call(visit);
                }

                if (Active != null && !opening.Serving && !Motion && (cameraRig.Mode == ViewMode.Watch ||
                    cameraRig.Mode == ViewMode.Work)) Storage.SaveView();
                gesture = repair.MidGesture || Kit && Kit.Locked || Storage.Pocket && repair.PartsSettling;
                var hit = (Motion || ClosingPocket) && !VisitorProps ? null : scene.Pick(input.Position,allowed);
                Focus = hit ? hit.id : Part.None;
                opening.Focus = Focus;
                var previousView = cameraRig.Mode;
                ViewGesture(input);
                if (opening.Serving)
                {
                    bool handled = VisitorDesk(input,dt);
                    opening.Step(handled ? new PointerFrame(input.Position,default) : input,dt);
                    if (opening.Finished) StartedWork = true;
                    Present(input,dt);
                }
                else if (Motion || (!ClosingPocket && TouchFurniture(input)))
                {
                    Present(input,dt);
                }
                else if (Storage.Pocket)
                {
                    if (working) Active.ServiceTime += dt;
                    manager.Game.Step(dt);
                    repair.Step(input,dt);
                    Focus = repair.Focus;
                    PocketStep(input);
                }
                else
                {
                    if (Kit)
                    {
                        Active.ServiceTime += dt;
                        Kit.Step(input,Focus,dt);
                    }
                    Workbench(input,dt);
                    Present(input,dt);
                    if (Kit && Kit.Done) Ready();
                }
                bool changedByBack = (input.RightDown || input.RightUp) && cameraRig.Mode != previousView;
                if (input.CameraButton || changedByBack)
                    opening.sound.Play(VisitSound.Plastic,.55f);
            }

            bool frozen = opening.Catching;
            if (!wasCatching && !frozen)
            {
                effects.Step(dt);
                repair.Effects.Step(dt);
                bool servicing = opening.Serving;
                // Leave room for the escapement without touching either volume dial.
                bool listening = !servicing && Storage.Pocket && manager.Game.ShowingRate &&
                    (repair.Active == Part.Adjuster || manager.Game.Balance.InTune);
                mediaLevel = Mathf.MoveTowards(mediaLevel,listening ? .19f : 1f,dt * (listening ? 3f : .9f));
                float television = opening.Listening ? .25f : servicing ? .65f : mediaLevel;
                float radio = opening.Listening ? .14f : servicing ? .33f : mediaLevel;
                opening.television.Step(dt,television*repair.Radio.TVLevel);
                repair.Radio.Step(dt,radio);
            }
            if (wasCatching != frozen) repair.Radio.Pause(frozen);
            opening.sound.Wind(opening.hatch.Angle,frozen,dt);
            opening.stop.Step(dt);
            if (manager.Controls.Touching && !hints.ShowingSlide ||
                (!manager.Controls.VirtualCursor && manager.ui.language.Contains(input.Position)))
                hints.pointer.alpha = 0;
        }

        void PocketStep(PointerFrame input)
        {
            var game = manager.Game;
            if (game.Stage == RepairStage.Unlatch && repair.Crystal.Pending)
                cabinet.Seek(Active,!input.Held && !repair.MidGesture);
            if (game.Stage == RepairStage.Unfasten && hand.Tool != Part.Driver &&
                !game.Assembly.Screw(Part.LeftScrew).Loose && !game.Assembly.Screw(Part.RightScrew).Loose)
                Active.Diagnose();
            if (game.Stage == RepairStage.Replace)
            {
                Active.NeedWheel();
                if (!input.Held && !Active.HasSpare)
                {
                    cabinet.Seek(Active,!repair.MidGesture);
                }
            }
            if (ClosingPocket && game.StageTime >= .72f && !repair.watch.lid.Moving && !repair.watch.lid.Open)
            {
                game.End();
                Ready();
            }
        }

        Part pendingPart;
        float pendingTime;

        void UpdateToolPrompts(float dt)
        {
            Part required = Part.None;
            Part detail = Part.None;
            bool unlatch = false;
            if (Active != null && !opening.Serving && !Motion && !ledger.Open && !cabinet.HasDrawer &&
                cameraRig.Mode != ViewMode.Boxes && !(opening.Waiting && cameraRig.Mode == ViewMode.Room) && !repair.Coffee.Drinking && !opening.remote.Held &&
                hand.Payload == Part.None)
            {
                if (Storage.Pocket)
                {
                    var stage = manager.Game.Stage;
                    unlatch = (stage == RepairStage.Unlatch && !repair.Crystal.Pending || stage == RepairStage.Close) && !hand.Busy;
                    required = stage switch
                    {
                        RepairStage.Unlatch when repair.Crystal.NeedsTweezers => Part.Tweezers,
                        RepairStage.Diagnose or RepairStage.Unfasten or RepairStage.Fasten or RepairStage.Regulate => Part.Driver,
                        RepairStage.Extract => Part.Tweezers,
                        // With an empty hand the bridge itself is the next target.
                        RepairStage.LiftBridge or RepairStage.RefitBridge when hand.Tool != Part.None => Part.Tweezers,
                        RepairStage.Replace when Active.HasSpare && hand.Tool is Part.Key or Part.Driver => Part.Tweezers,
                        RepairStage.Wind => Part.Key,
                        _ => Part.None
                    };
                    if (cameraRig.Mode != ViewMode.Room && !repair.MidGesture &&
                        (hand.Tool == required || stage == RepairStage.Replace && hand.Tool == Part.Tweezers))
                        detail = PocketDetail(stage);
                }
                else if (Kit && !Kit.Locked && !Kit.Holding) required = Kit.RequiredTool;
            }
            float pulse = .65f + .2f*Mathf.Sin(Seconds*4.2f);
            bool wrongTool = hand.Tool != Part.None && hand.Tool != Part.Loupe && hand.Tool != required;
            for (Part id = Part.Loupe; id <= Part.Key; id++)
            {
                var item = scene[id];
                bool needed = id == required && id != hand.Tool;
                item.feedback.Prompt = needed ? pulse + (wrongTool ? .42f : 0) : 0;
            }
            scene[Part.Latch].feedback.Prompt = unlatch ? pulse*1.35f : 0;
            // Hover can brighten the wheel immediately. The idle cue follows
            // the next actionable part, even if the player clicks elsewhere.
            scene[Part.DamagedGear].feedback.Prompt = 0;
            if (pendingPart != detail)
            {
                if (pendingPart != Part.None) scene[pendingPart].feedback.Prompt = 0;
                pendingPart = detail;
                pendingTime = 0;
            }
            if (detail != Part.None)
            {
                pendingTime += dt;
                scene[detail].feedback.Prompt = pulse*Mathf.SmoothStep(0,.85f,(pendingTime-3f)/.7f);
            }
            Storage.ShowQueue(Active == null && !opening.Serving && !Motion,pulse);
        }

        Part PocketDetail(RepairStage stage)
        {
            var left = manager.Game.Assembly.Left;
            var right = manager.Game.Assembly.Right;
            switch (stage)
            {
                case RepairStage.Diagnose:
                case RepairStage.Unfasten:
                    return left.InTray || !right.InTray && right.Lift > left.Lift ? right.Id : left.Id;
                case RepairStage.Fasten:
                    if (!left.InTray && !left.Tight) return left.Id;
                    if (!right.InTray && !right.Tight) return right.Id;
                    return left.InTray ? left.Id : right.Id;
                case RepairStage.LiftBridge:
                case RepairStage.RefitBridge:
                    return Part.Bridge;
                case RepairStage.Extract:
                    return Part.DamagedGear;
                case RepairStage.Replace when Active.HasSpare:
                    return Part.SpareGear;
                default:
                    return Part.None;
            }
        }

        void Ready()
        {
            Day.Ready(Active);
            cabinet.Forget();
            Storage.SwitchTo(null);
        }

        void Present(PointerFrame input, float dt)
        {
            var icon = Focus != Part.None ? PointerIcon.Inspect : PointerIcon.Default;
            if (Focus == Part.Offer || Focus == Part.Banknotes || Focus == Part.Pen ||
                Focus == Part.Driver || Focus == Part.Remote) icon = PointerIcon.Grab;
            if (opening.Catching && Focus == Part.Watch) icon = PointerIcon.Valid;
            if (repair.Scratches.Active) icon = PointerIcon.Hold;
            var locked = repair.Scratches.Active ? repair.Scratches.Tip : Kit && !opening.Serving ? Kit.Lock : null;
            hand.Step(input.Position,locked,null,dt,repair.Scratches.Active);
            scene.Step(opening.Catching ? Part.Watch : Focus,dt);
            if (!opening.Catching)
                cameraRig.Step(dt,Storage.Pocket ? manager.Game.Stage : RepairStage.Examine,hand.Busy,false);
            repair.hints.DrawPointer(input.Position,icon,null,dt,50,default);
        }
    }
}
