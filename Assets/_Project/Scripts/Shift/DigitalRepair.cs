using TMPro;
using UnityEngine;

namespace LastMinute
{
    public sealed class DigitalRepair : RepairKit
    {
        public Transform[] bolts, capSeats, inTray;
        public Transform lid, lidSeat, lidTray, ruined, scrap, mount, clamp;
        public GameObject digits, colon;
        public TextMeshPro time;
        const float ClampTravel = .109f;
        const float ClampRim = .096f;
        int removed, looseBolts;
        int carriedBolt = -1;
        bool carryingOut;
        readonly Transform[] raisedSeats = new Transform[3];
        readonly GameObject[] trayGuides = new GameObject[3], socketGuides = new GameObject[2];
        bool eased;
        int minute = -1;
        int activeBolt = -1;
        bool removingBolt;
        float boltTime, toolRoll;
        int tooth;
        Vector3 boltStart, boltScale;
        Quaternion boltRotation;
        public override bool Locked => base.Locked || activeBolt >= 0;
        public override Part RequiredTool => StepId == JobStep.Unscrew || StepId == JobStep.Refit ||
            StepId == JobStep.Press || StepId == JobStep.RemoveFault ? Part.Driver : Part.None;
        protected override float CarryHeight => carriedBolt >= 0 ? 1.02f : base.CarryHeight;
        protected override float SpareRadius => .085f;

        public override void Initialize(GameManager game)
        {
            base.Initialize(game);
            var mesh = game.repair.scene[Part.Cover].transform.Find("Crystal").GetComponent<MeshFilter>().sharedMesh;
            int count = targets.Length;
            System.Array.Resize(ref targets,count+2);
            for (int i=0;i<3;i++)
            {
                var socket = SocketOf(i);
                raisedSeats[i] = new GameObject("Loosened screw rest").transform;
                raisedSeats[i].SetParent(socket,false);
                raisedSeats[i].localPosition = Vector3.up*.14f;
                trayGuides[i] = TargetGlow.Create(TrayOf(i),mesh,Vector3.up*.012f,.106f);
                if (i==2) break;
                var point = new GameObject("Empty screw hole");
                point.transform.SetParent(socket,false);
                point.layer = InteractionManager.InteractionLayer;
                var collider = point.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.size = new Vector3(.32f,.16f,.32f);
                var target = point.AddComponent<Interactable>();
                target.id = Part.FastenerSeatA+i;
                target.focus = point.transform;
                target.contact = collider;
                target.priority = 6;
                target.minimumRadius = 35;
                target.feedback = point.AddComponent<HoverFeedback>();
                target.feedback.surfaces = System.Array.Empty<Renderer>();
                targets[count+i] = target;
                socketGuides[i] = TargetGlow.Create(point.transform,mesh,Vector3.up*.035f,.115f);
            }
        }

        Transform BoltOf(int index) => index == 2 ? ruined : bolts[index];
        Transform SocketOf(int index) => index == 2 ? mount : capSeats[index];
        Transform TrayOf(int index) => index == 2 ? scrap : inTray[index];

        void ShowBoltGuide()
        {
            for (int i=0;i<trayGuides.Length;i++)
                trayGuides[i].SetActive(carriedBolt == i && carryingOut);
            for (int i=0;i<socketGuides.Length;i++)
                socketGuides[i].SetActive(carriedBolt == i && !carryingOut);
        }

        public override void Suspend()
        {
            if (activeBolt < 0) return;
            var bolt = BoltOf(activeBolt);
            var home = removingBolt ? SocketOf(activeBolt) : TrayOf(activeBolt);
            bolt.SetParent(home,false);
            bolt.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            bolt.localScale = Vector3.one;
            activeBolt = -1;
            Lock = null;
            hand.ReturnAll();
        }

        public override void PutBack()
        {
            if (carriedBolt < 0) { base.PutBack(); return; }
            var home = carryingOut ? raisedSeats[carriedBolt] : TrayOf(carriedBolt);
            var bolt = held;
            carriedBolt = -1;
            ShowBoltGuide();
            Lock = null;
            hand.ReturnAll();
            if (AtWork) Move(bolt,home,.24f);
            else
            {
                held = null;
                bolt.SetParent(home,false);
                bolt.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                bolt.localScale = Vector3.one;
            }
        }

        void Display(float t, bool testing)
        {
            int m = (16*60 + 38 + (int)(order.ServiceTime/60)) % (24*60);
            if (m != minute) { time.text = $"{m/60:00} {m%60:00}"; minute = m; }
            bool connected = testing || Mathf.Repeat(t,2.1f) < .84f || Mathf.Repeat(t,.91f)<.084f;
            if (digits.activeSelf != connected) digits.SetActive(connected);
            colon.SetActive(Mathf.Repeat(t,1)<.5f);
        }

        public override void Present(float time, bool returning) => Display(time,returning);

        // The small steel back in the tray blends into the lining in the bench view.
        protected override float GuideLight(Part id) =>
            StepId == JobStep.ReturnPlate && id == Part.Plate
                ? 1.02f + .24f*Mathf.Sin(age*4.3f)
                : base.GuideLight(id);

        public override bool Accepts(Part id)
        {
            if (carriedBolt >= 0)
                return carryingOut ? id == Part.Tray : id == Part.FastenerSeatA+carriedBolt;
            int index = id == Part.FastenerA ? 0 : id == Part.FastenerB ? 1 : -1;
            return StepId switch
            {
                JobStep.TurnOver or JobStep.FaceUp => id == Part.Workpiece,
                JobStep.Unscrew => index >= 0 && (removed & (1<<index)) == 0,
                JobStep.Refit => index >= 0 && (removed & (1<<index)) != 0,
                JobStep.LiftPlate or JobStep.ReturnPlate => id == Part.Plate,
                JobStep.RemoveFault => id == Part.Fault,
                JobStep.TakeSpare or JobStep.Press => id == Part.Insert,
                JobStep.Install => id == Part.Seat,
                _ => false
            };
        }

        protected override void Click(Part id)
        {
            if (carriedBolt >= 0)
            {
                if (carryingOut) StoreBolt();
                else InstallBolt();
                return;
            }
            switch (StepId)
            {
                case JobStep.TurnOver:
                    Flip(true);
                    Enter(JobStep.Unscrew);
                    break;
                case JobStep.Unscrew:
                    Unscrew(id == Part.FastenerA ? 0 : 1);
                    break;
                case JobStep.Refit:
                    CarryBolt(id == Part.FastenerA ? 0 : 1,false);
                    break;
                case JobStep.LiftPlate:
                    Move(lid,lidTray);
                    Enter(JobStep.RemoveFault);
                    break;
                case JobStep.RemoveFault:
                    Unscrew(2);
                    break;
                case JobStep.TakeSpare: Take(insert,JobStep.Install); break;
                case JobStep.Install:
                    Move(insert,mount,offset:Vector3.up*ClampTravel);
                    Equip(Part.Driver);
                    Enter(JobStep.Press);
                    Lock = insert;
                    break;
                case JobStep.Press:
                    Equip(Part.Driver);
                    timer = 0;
                    eased = false;
                    Hits++;
                    audioBank.At((Hits & 1)==0 ? VisitSound.Turn : VisitSound.TurnAlt,insert.position,.98f,.84f+.057f*Hits);
                    insert.localRotation = Quaternion.Euler(0,Hits*74,0);
                    hand.Roll -= 74;
                    if (Hits < Profile.presses) effects.Turn(insert,ClampRim,.037f,true);
                    if (Hits >= Profile.presses)
                    {
                        effects.Glint(clamp,.79f,.25f);
                        effects.Snap(insert,new Vector3(.067f,.047f,0),Vector3.right,.15f);
                        hand.ReturnAll();
                        Enter(JobStep.ReturnPlate);
                        audioBank.Play(VisitSound.Clasp);
                    }
                    break;
                case JobStep.ReturnPlate:
                    scene[Part.Plate].feedback.Prompt = 0;
                    Move(lid,lidSeat);
                    Enter(JobStep.Refit);
                    break;
                case JobStep.FaceUp:
                    Flip(false);
                    Finish();
                    break;
            }
        }

        protected override void Animate(float dt)
        {
            if (activeBolt >= 0)
            {
                AnimateBolt(dt);
                return;
            }
            if (carriedBolt < 0 && StepId != JobStep.Press) Lock = null;
            if (StepId == JobStep.Press)
            {
                Lock = insert;
                if (timer > Profile.period && !eased && Hits > 0)
                {
                    Hits--;
                    eased = true;
                    Misses++;
                    insert.localRotation = Quaternion.Euler(0,Hits*74,0);
                    effects.Turn(insert,ClampRim,.037f,false);
                    if (hand.Tool == Part.Driver) hand.Roll += 74;
                    audioBank.Play(VisitSound.Reject,.56f);
                }
            }
            float looseFraction = 1f-Hits/(float)Profile.presses;
            if (insert.parent == mount) insert.localPosition = Vector3.up*(looseFraction*ClampTravel);
            float flex = Hits > 0 && StepId == JobStep.Press ?
                .94f*Mathf.Exp(-timer*16)*Mathf.Sin(timer*47) : 0;
            clamp.localRotation = Quaternion.Euler(0,0,looseFraction*(2.5f+1.6f*Mathf.Cos(age*6))-flex);
            Display(order.ServiceTime,Hits == Profile.presses);
            if (StepId == JobStep.Prove && age >= 2.45f) Enter(JobStep.Ready);
        }

        void Unscrew(int index)
        {
            if ((looseBolts & (1<<index)) != 0)
            {
                CarryBolt(index,true);
                return;
            }
            BeginBolt(index,true);
        }

        void CarryBolt(int index,bool outward)
        {
            Equip(Part.Driver);
            carriedBolt = index;
            carryingOut = outward;
            held = BoltOf(index);
            if (!outward) effects.Lift(held,.088f);
            Lock = held;
            ShowBoltGuide();
            audioBank.At(VisitSound.Tweezer,held.position,.47f);
        }

        void StoreBolt()
        {
            int index = carriedBolt;
            carriedBolt = -1;
            ShowBoltGuide();
            Move(held,TrayOf(index),.22f,0,.12f,landed:effects.TrayContact);
            Lock = null;
            if (index == 2)
            {
                hand.ReturnAll();
                order.Diagnose();
                Enter(JobStep.Fetch);
                return;
            }
            removed |= 1<<index;
            if (removed == 3)
            {
                hand.ReturnAll();
                Enter(JobStep.LiftPlate);
            }
        }

        void InstallBolt()
        {
            int index = carriedBolt;
            carriedBolt = -1;
            held = null;
            ShowBoltGuide();
            BeginBolt(index,false);
        }

        void BeginBolt(int index, bool remove)
        {
            Equip(Part.Driver);
            activeBolt = index;
            removingBolt = remove;
            boltTime = 0;
            tooth = 0;
            toolRoll = hand.Roll;
            var bolt = BoltOf(index);
            boltStart = bolt.position;
            boltRotation = bolt.rotation;
            bolt.SetParent(remove ? raisedSeats[index] : SocketOf(index),true);
            boltScale = bolt.localScale;
            Lock = bolt;
        }

        void AnimateBolt(float dt)
        {
            const float contact = .15f, turnDuration = .64f, seatDuration = .26f;
            boltTime += dt;
            Equip(Part.Driver);
            var bolt = BoltOf(activeBolt);
            var seat = SocketOf(activeBolt);
            Lock = bolt;
            float approach = removingBolt ? 1 : Mathf.SmoothStep(0,1,boltTime/seatDuration);
            float turning = Mathf.SmoothStep(0,1,(boltTime-(removingBolt ? contact : seatDuration))/turnDuration);
            var raised = raisedSeats[activeBolt].position;
            if (removingBolt)
            {
                bolt.position = Vector3.Lerp(boltStart,raised,turning);
                bolt.rotation = boltRotation*Quaternion.Euler(0,-720*turning,0);
            }
            else
            {
                bolt.position = Vector3.Lerp(boltStart,raised,approach)+Vector3.up*(.20f*Mathf.Sin(approach*Mathf.PI));
                bolt.position = Vector3.Lerp(bolt.position,seat.position,turning);
                bolt.rotation = Quaternion.Slerp(boltRotation,seat.rotation,approach)*Quaternion.Euler(0,720*turning,0);
            }
            bolt.localScale = Vector3.Lerp(boltScale,Vector3.one,approach);
            hand.Roll = toolRoll+(removingBolt ? -720 : 720)*turning;
            int currentTooth = Mathf.FloorToInt(turning*5);
            if (currentTooth > tooth)
            {
                if (tooth < 2 && currentTooth >= 2 && turning < 1)
                    effects.Turn(bolt,.088f,.042f,!removingBolt);
                tooth = currentTooth;
                audioBank.At((tooth & 1)==0 ? VisitSound.Turn : VisitSound.TurnAlt,bolt.position,.83f);
            }
            if (turning < 1) return;

            bolt.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            bolt.localScale = Vector3.one;
            effects.Fastener(bolt,!removingBolt);
            int index = activeBolt;
            activeBolt = -1;
            Lock = null;
            if (removingBolt)
            {
                looseBolts |= 1<<index;
                CarryBolt(index,true);
            }
            else
            {
                audioBank.At(VisitSound.Lock,bolt.position,.8f);
                removed &= ~(1<<index);
                looseBolts &= ~(1<<index);
                if (removed == 0)
                {
                    hand.ReturnAll();
                    Enter(JobStep.FaceUp);
                }
            }
        }
    }
}
