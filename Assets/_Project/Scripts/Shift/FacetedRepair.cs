using UnityEngine;

namespace LastMinute
{
    public sealed class FacetedRepair : RepairKit
    {
        public Transform rim, rimSeat, rimTray, shattered, glassTray, bent, handTray, stem, spindle, crystalSeat;
        public Transform minutePin, left, right;
        public int LastSide { get; private set; }
        bool checking;
        public override Part RequiredTool => StepId == JobStep.RemoveFault ? Part.Tweezers : Part.None;
        public override bool Locked => base.Locked || checking;
        protected override JobStep First => JobStep.LiftPlate;
        protected override float SpareRadius => .46f;

        public override bool Accepts(Part id) => StepId switch
        {
            JobStep.LiftPlate => id == Part.Plate,
            JobStep.LiftCrystal => id == Part.Fault,
            JobStep.CheckJam or JobStep.TestHand => id == Part.Crown && !checking,
            JobStep.RemoveFault => id == Part.Test,
            JobStep.TakeSpare => id == Part.Insert,
            JobStep.TakeGlass => id == Part.Crystal,
            JobStep.Install or JobStep.FitGlass => id == Part.Seat,
            JobStep.ReturnPlate => id == Part.Plate,
            JobStep.Seal => id == Part.BezelLeft || id == Part.BezelRight,
            _ => false
        };

        protected override bool Guide(Part id)
        {
            if (StepId != JobStep.Seal) return Accepts(id);
            return (id == Part.BezelLeft && LastSide != -1) || (id == Part.BezelRight && LastSide != 1);
        }

        public override void Present(float time,bool returning)
        {
            if (returning) minutePin.localRotation = Quaternion.Euler(0,208+time*.1f,0);
            else minutePin.localRotation = Quaternion.Euler(0,179.1f+.8f*Mathf.Sin(11*time),0);
        }

        protected override void Click(Part id)
        {
            switch (StepId)
            {
                case JobStep.LiftPlate:
                    hand.ReturnAll();
                    order.Diagnose();
                    Move(rim,rimTray);
                    Enter(JobStep.LiftCrystal);
                    break;
                case JobStep.LiftCrystal:
                    Move(shattered,glassTray);
                    Enter(JobStep.CheckJam);
                    break;
                case JobStep.CheckJam:
                case JobStep.TestHand:
                    timer = 0;
                    checking = true;
                    effects.Glint(stem,.115f,.24f);
                    audioBank.Play(VisitSound.Screw);
                    break;
                case JobStep.RemoveFault:
                    Equip(Part.Tweezers);
                    effects.Lift(bent,.46f);
                    Move(bent,handTray);
                    Enter(JobStep.Fetch);
                    Lock = bent;
                    break;
                case JobStep.TakeSpare: Take(insert,JobStep.Install); break;
                case JobStep.Install:
                    Move(insert,spindle);
                    hand.ReturnAll();
                    Enter(JobStep.TestHand);
                    break;
                case JobStep.TakeGlass: Take(crystal,JobStep.FitGlass); break;
                case JobStep.FitGlass:
                    Move(crystal,crystalSeat);
                    Enter(JobStep.ReturnPlate);
                    break;
                case JobStep.ReturnPlate:
                    Move(rim,rimSeat);
                    Enter(JobStep.Seal);
                    break;
                case JobStep.Seal:
                    int side = id == Part.BezelLeft ? -1 : 1;
                    if (LastSide == side)
                    {
                        Misses++;
                        audioBank.Play(VisitSound.Reject,.49f);
                        break;
                    }
                    timer = 0;
                    LastSide = side;
                    Hits++;
                    effects.Snap(side < 0 ? left : right,new Vector3(.065f*side,.014f,0),Vector3.right*side,.143f);
                    audioBank.At(VisitSound.GlassSeat,rim.position+Vector3.right*(.62f*side),.75f,1+.065f*side);
                    if (Hits >= Profile.presses) Finish();
                    break;
            }
        }

        protected override void Animate(float dt)
        {
            if (StepId == JobStep.Fetch && Lock)
            {
                Lock = null;
                hand.ReturnAll();
            }
            if (checking)
            {
                bool bad = StepId == JobStep.CheckJam;
                float t = Mathf.SmoothStep(0,1,timer/(bad ? .96f : 1.35f));
                stem.localRotation = Quaternion.Euler(450*t,0,90);
                float angle = bad ? Mathf.Lerp(146,179,t)+Mathf.Sin(t*39)*t : 179+389*t;
                minutePin.localRotation = Quaternion.Euler(0,angle,0);
                if (t >= 1)
                {
                    checking = false;
                    if (bad)
                    {
                        order.Diagnose(true);
                        // The kink stops against the dial by the six o'clock index.
                        effects.Glint(bent,.46f,.19f);
                        effects.Snap(bent,new Vector3(-.04f,.014f,.468f),Vector3.right,.115f);
                    }
                    else effects.Glint(insert,.455f,.26f);
                    Enter(bad ? JobStep.RemoveFault : JobStep.FetchGlass);
                    audioBank.Play(bad ? VisitSound.Reject : VisitSound.SpringPin);
                }
            }
            else if (StepId == JobStep.CheckJam)
                minutePin.localRotation = Quaternion.Euler(0,Mathf.Lerp(179,146,Mathf.Clamp01(age*3)),0);
            else if (StepId == JobStep.RemoveFault) Present(age,false);

            if (StepId == JobStep.Seal || StepId == JobStep.Prove)
            {
                float travel = Mathf.SmoothStep(0,1,timer/(Profile.period*.38f));
                float lost = Hits > 0 ? 1-travel : 0;
                float fraction = (Profile.presses-Hits+lost)/Profile.presses;
                rim.localPosition = Vector3.up*(.14f*fraction);
                rim.localRotation = Quaternion.Euler(0,0,-LastSide*fraction*6*travel);
                if (StepId == JobStep.Prove)
                {
                    minutePin.localRotation = Quaternion.Euler(0,208+360*Mathf.SmoothStep(0,1,age/1.94f),0);
                    if (age >= 2.45f) Enter(JobStep.Ready);
                }
            }
        }
    }
}
