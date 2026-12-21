using UnityEngine;

namespace LastMinute
{
    public enum JobStep
    {
        Inspect, TurnOver, Unscrew, LiftPlate, RemoveFault, Fetch, TakeSpare, Install,
        Press, ReturnPlate, Refit, FaceUp, FitStrap, Centre, LiftCrystal, CheckJam, TestHand,
        FetchGlass, TakeGlass, FitGlass, Seal, WindAlarm, Rhythm, SetAlarm, Prove, Ready
    }

    /// <summary>Physical anchors are immutable. Only the active kit registers hit
    /// targets with InteractionManager. Detached pieces stay with its own loose set.</summary>
    public abstract class RepairKit : MonoBehaviour
    {
        public Transform body, loose, insert, crystal, supplySeat, glassSeat;
        public Interactable[] targets;
        public JobStep StepId { get; protected set; } = JobStep.Inspect;
        public int Hits { get; protected set; }
        public int Misses { get; protected set; }
        public bool Done => StepId == JobStep.Ready;
        public bool Moving => moving || turning;
        public bool Holding => held;
        public virtual Part RequiredTool => Part.None;
        public virtual bool Locked => Moving || StepId == JobStep.Prove;
        public bool AtWork { get; private set; }
        public Transform Lock { get; protected set; }
        protected WorkOrder order;
        protected ToolController hand;
        protected AudioManager audioBank;
        internal RepairEffects effects;
        protected InteractionManager scene;
        protected WorkbenchCameraController rig;
        protected float age, timer;
        protected CustomerProfile Profile => order.Profile;
        protected Transform held;
        Transform moving, previousSeat;
        Vector3 from, startScale, seatOffset;
        Quaternion fromRotation, endRotation;
        float fraction, duration, spin, moveArc;
        bool turning;
        VisitSound contact;
        System.Action<Transform> onContact;
        JobStep movement;
        public virtual void Initialize(GameManager game)
        {
            hand = game.repair.hand;
            effects = game.repair.Effects;
            scene = game.repair.scene;
            rig = game.repair.cameraRig;
            audioBank = game.opening.sound;
            foreach (var target in targets)
                if (target.id == Part.Workpiece) target.feedback.strength = .13f;
            loose.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        public void Assign(WorkOrder record) => order = record;

        public void Activate(bool active)
        {
            AtWork = active;
            loose.gameObject.SetActive(active);
            if (!active)
            {
                PutBack();
                Lock = null;
                Suspend();
            }
        }

        public virtual void Suspend() { }
        public virtual void Present(float time, bool returning) { }
        public abstract bool Accepts(Part id);
        protected abstract void Click(Part id);
        protected abstract void Animate(float dt);
        protected virtual JobStep First => JobStep.TurnOver;
        protected virtual bool GuideWorkpiece => false;
        protected virtual bool Guide(Part id) => Accepts(id);
        protected virtual float GuideLight(Part id)
        {
            if (id == Part.Crown) return 1.16f+.28f*Mathf.Sin(age*4.2f);
            float light = .24f+.12f*Mathf.Sin(age*4.3f);
            // Timing games signal the valid moment themselves. Only brighten
            // a small, stationary next part when the player is still looking.
            if (id == Part.Workpiece || Locked || Holding ||
                StepId is JobStep.Centre or JobStep.Press or JobStep.Seal) return light;
            return light + Mathf.SmoothStep(0,.27f,(age-3f)/.7f);
        }
        protected virtual float CarryHeight => .62f;
        protected virtual float SpareRadius => .31f;

        internal float StockRadius(Transform part) => part == crystal ? .59f : SpareRadius;

        protected void Enter(JobStep next)
        {
            StepId = next;
            age = timer = 0;
            Lock = null;
        }

        public void Examine()
        {
            rig.DetailCentre = new Vector3(.52f,.22f,0);
            rig.To(ViewMode.Work);
            if (StepId == JobStep.Inspect)
            {
                audioBank.Play(VisitSound.Pick,.72f);
                Enter(First);
            }
        }

        public void ReturnStock(bool second) => Enter(second ? JobStep.FetchGlass : JobStep.Fetch);

        public Transform Collect(Drawer drawer)
        {
            bool second = drawer == Profile.secondSupply;
            Enter(second ? JobStep.TakeGlass : JobStep.TakeSpare);
            return second ? glassSeat : supplySeat;
        }

        protected void Take(Transform item, JobStep next)
        {
            held = item;
            previousSeat = item.parent;
            effects.Lift(item,StockRadius(item));
            Enter(next);
            audioBank.Play(VisitSound.SpringPin,.52f);
        }

        public virtual void PutBack()
        {
            if (!held) return;
            Enter(held == crystal ? JobStep.TakeGlass : JobStep.TakeSpare);
            Move(held,previousSeat,.22f);
        }

        protected void Move(Transform item, Transform end, float seconds = .36f, float turns = 0, float arc = .44f,
            Vector3 offset = default, System.Action<Transform> landed = null)
        {
            held = null;
            moving = item;
            onContact = landed;
            // Prompt updates are suspended in transit. Release the yellow tint
            // as soon as the part leaves its seat so the metal is visible.
            if (item.TryGetComponent<Interactable>(out var target)) target.feedback.Prompt = 0;
            if (StepId == JobStep.LiftPlate) effects.Lift(item,.71f);
            if (StepId == JobStep.LiftCrystal) effects.Lift(item,.59f);
            spin = turns * 360;
            from = item.position;
            fromRotation = item.rotation;
            item.SetParent(end,true);
            startScale = item.localScale;
            fraction = 0;
            duration = seconds;
            moveArc = arc;
            seatOffset = offset;
            movement = StepId;
            contact = StepId switch
            {
                JobStep.FitGlass or JobStep.LiftCrystal => VisitSound.GlassSeat,
                JobStep.FitStrap => VisitSound.Strap,
                JobStep.Unscrew or JobStep.RemoveFault => VisitSound.Tink,
                JobStep.Refit => VisitSound.Lock,
                JobStep.LiftPlate => VisitSound.BridgeLift,
                JobStep.ReturnPlate => VisitSound.BridgeSeat,
                _ => VisitSound.SpringPin
            };
            if (turns != 0) audioBank.Play(VisitSound.Screw,.69f);
        }

        protected void Flip(bool back)
        {
            turning = true;
            fromRotation = body.localRotation;
            endRotation = Quaternion.Euler(0,0,back ? 180 : 0);
            from = body.localPosition;
            fraction = 0;
            duration = .62f;
            audioBank.Play(VisitSound.Pick,.55f);
        }

        protected void Equip(Part tool)
        {
            if (hand.Tool != tool) hand.Equip(tool);
        }

        protected void Finish()
        {
            hand.ReturnAll();
            Enter(JobStep.Prove);
            audioBank.Play(VisitSound.Clasp);
        }

        public void Step(PointerFrame input, Part target, float dt)
        {
            if (Moving)
            {
                fraction += dt / duration;
                float t = Mathf.SmoothStep(0,1,fraction);
                if (turning)
                {
                    body.localPosition = from + Vector3.up*(.84f*Mathf.Sin(Mathf.PI*t));
                    body.localRotation = Quaternion.Slerp(fromRotation,endRotation,t);
                    if (t >= 1)
                    {
                        body.localPosition = from;
                        turning = false;
                        audioBank.At(VisitSound.SetDown,body.position,.73f);
                    }
                }
                else
                {
                    // Guide into the recess first. Keep a little downward speed
                    // at impact instead of easing to a halt above the seat.
                    bool seating = movement is JobStep.Install or JobStep.ReturnPlate or JobStep.FitGlass;
                    var end = moving.parent.TransformPoint(seatOffset);
                    var p = Vector3.Lerp(from,end,t);
                    if (seating) p.y = Mathf.Lerp(from.y,end.y,fraction*fraction);
                    p.y += moveArc*Mathf.Sin(t*Mathf.PI);
                    moving.SetPositionAndRotation(p,Quaternion.Slerp(fromRotation,moving.parent.rotation,t)*
                        Quaternion.Euler(0,spin*t,0));
                    moving.localScale = Vector3.Lerp(startScale,Vector3.one,t);
                    if (t >= 1)
                    {
                        moving.SetLocalPositionAndRotation(seatOffset,Quaternion.identity);
                        audioBank.At(contact,moving.position,.81f);
                        if (movement == JobStep.Install) effects.Glint(moving,SpareRadius);
                        if (movement == JobStep.FitGlass) effects.Glint(moving,.59f,.38f);
                        if (movement == JobStep.ReturnPlate) effects.Glint(moving,.71f,.29f,0,.7f);
                        onContact?.Invoke(moving);
                        onContact = null;
                        moving = null;
                    }
                }
                return;
            }
            age += dt;
            timer += dt;
            if (StepId != JobStep.Inspect) Animate(dt);
            else Present(age,false);
            if (held)
            {
                var point = scene.OnPlane(input.Position,CarryHeight);
                held.position = Vector3.Lerp(held.position,point,1-Mathf.Exp(-27*dt));
                Lock = held;
            }

            foreach (var targetPart in targets)
            {
                bool guide = (targetPart.id != Part.Workpiece || GuideWorkpiece) && Guide(targetPart.id);
                targetPart.feedback.Prompt = guide ? GuideLight(targetPart.id) : 0;
            }
            if (!input.Down || Locked || Done) return;
            if (target == Part.Workpiece && (StepId == JobStep.Inspect || rig.Mode != ViewMode.Work))
                Examine();
            else if ((target >= Part.Workpiece || target == Part.Tray) && Accepts(target)) Click(target);
        }
    }
}
