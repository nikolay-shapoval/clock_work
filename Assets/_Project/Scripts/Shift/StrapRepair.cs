using UnityEngine;

namespace LastMinute
{
    public sealed class StrapRepair : RepairKit
    {
        public Transform tongue, oldPin, scrap, eyelet, seconds, ruler, pointer, notch, strapAnchor;
        public float Position { get; private set; }
        public float Window => Mathf.Min(.45f,Profile.tolerance+.038f*Mathf.Max(0,Misses-1));
        public bool Centred => Mathf.Abs(Position-.5f) <= Window*.5f;
        public override Part RequiredTool => StepId == JobStep.RemoveFault || StepId == JobStep.TakeSpare ?
            Part.Tweezers : Part.None;
        protected override JobStep First => JobStep.RemoveFault;

        public override bool Accepts(Part id) => StepId switch
        {
            JobStep.RemoveFault => id == Part.Fault,
            JobStep.TakeSpare => id == Part.Insert,
            JobStep.Install => id == Part.Seat,
            JobStep.FitStrap => id == Part.Strap,
            JobStep.Centre => id == Part.Test || id == Part.Strap,
            _ => false
        };

        bool NeedsTweezers => RequiredTool == Part.Tweezers && hand.Tool != Part.Tweezers;
        protected override bool Guide(Part id) => !NeedsTweezers &&
            (StepId == JobStep.Centre ? id == Part.Test && Centred : Accepts(id));
        protected override float GuideLight(Part id) =>
            id == Part.Fault || id == Part.Seat || id == Part.Insert
                ? .91f+.19f*Mathf.Sin(age*4.3f) : base.GuideLight(id);

        public override void Present(float time, bool returning) =>
            seconds.localRotation = Quaternion.Euler(0,Mathf.Floor(time)*6,0);

        protected override void Click(Part id)
        {
            // Keep the hit on the pin so it can't fall through to a camera gesture.
            // The player must pick up the tweezers before touching either pin.
            if (NeedsTweezers) return;
            switch (StepId)
            {
                case JobStep.RemoveFault:
                    effects.Lift(oldPin,.19f);
                    effects.Snap(strapAnchor,new Vector3(-.316f,.078f,0),Vector3.left,.13f);
                    Move(oldPin,scrap);
                    order.Diagnose();
                    Enter(JobStep.Fetch);
                    Lock = oldPin;
                    break;
                case JobStep.TakeSpare:
                    Take(insert,JobStep.Install);
                    break;
                case JobStep.Install:
                    Move(insert,eyelet);
                    Enter(JobStep.FitStrap);
                    Lock = insert;
                    break;
                case JobStep.FitStrap:
                    Move(tongue,strapAnchor,landed:OnStrapAligned);
                    ruler.gameObject.SetActive(true);
                    timer = 0;
                    Enter(JobStep.Centre);
                    break;
                case JobStep.Centre:
                    if (!Centred)
                    {
                        Misses++;
                        timer = 0;
                        audioBank.Play(VisitSound.Reject,.55f);
                        return;
                    }
                    Hits++;
                    ruler.gameObject.SetActive(false);
                    Finish();
                    break;
            }
        }

        void OnStrapAligned(Transform strap) => effects.Glint(insert,.3f,.17f,strength:.73f);

        protected override void Animate(float dt)
        {
            if ((StepId == JobStep.Fetch || StepId == JobStep.FitStrap) && Lock)
            {
                Lock = null;
                hand.ReturnAll();
            }
            Present(order.ServiceTime,false);
            if (StepId == JobStep.Centre)
            {
                Position = Mathf.PingPong(age/Profile.period,1);
                pointer.localPosition = new Vector3((Position-.5f)*1.12f,.038f,0);
                notch.localScale = new Vector3(Window,1,1);
                float rebound = Misses == 0 ? 0 : Mathf.Sin(Mathf.Min(1,timer/.36f)*Mathf.PI);
                tongue.localPosition = Vector3.back*(.09f+.142f*rebound);
            }
            if (StepId == JobStep.Prove)
            {
                tongue.localPosition = Vector3.back*(.09f*Mathf.Max(0,1-age*10));
                if (age >= .1f && age-dt < .1f)
                {
                    insert.localScale = new Vector3(1.16f,1,1);
                    audioBank.At(VisitSound.Strap,insert.position,.77f);
                    for (int side=-1;side<=1;side+=2)
                        effects.Snap(strapAnchor,new Vector3(.321f*side,.091f,-.018f),Vector3.right*side,.185f);
                }
                tongue.localScale = new Vector3(1,1,1+.046f*Mathf.Max(0,Mathf.Sin((age-.4f)*5.8f)));
                if (age > 1.65f)
                {
                    tongue.localScale = Vector3.one;
                    Enter(JobStep.Ready);
                }
            }
        }
    }
}
