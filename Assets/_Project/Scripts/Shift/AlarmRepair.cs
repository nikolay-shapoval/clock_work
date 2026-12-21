using UnityEngine;

namespace LastMinute
{
    public sealed class AlarmRepair : RepairKit
    {
        public Transform broken, scrap, square, hammer, marker, alarm, setting, seconds, testPin;
        public float Error { get; private set; }
        public float Tolerance => Mathf.Min(.32f,Profile.tolerance+.04f+Mathf.Max(0,Misses-1)*.025f);
        public bool Beat => StepId == JobStep.Rhythm && Error <= Tolerance && beatIndex > lastHit;
        int beatIndex, lastHit;
        bool ringing;
        Transform windingContact;
        Vector3 settingRest;
        Quaternion settingRotation;
        Quaternion lastStrikePose;
        protected override float CarryHeight => 1.17f;
        public override Part RequiredTool => StepId == JobStep.WindAlarm ? Part.Key : Part.None;
        public override bool Locked => base.Locked || ringing;

        public override void Initialize(GameManager game)
        {
            base.Initialize(game);
            settingRest = setting.localPosition;
            settingRotation = setting.localRotation;
            if (marker) marker.gameObject.SetActive(false);
            var target = System.Array.Find(targets,item => item.id == Part.Test);
            // The moving striker is the actual click target; its old timing
            // disc was visually detached from the lever.
            var focus = new GameObject("Striker contact").transform;
            focus.SetParent(hammer,false);
            focus.localPosition = new Vector3(0,.061f,.32f);
            target.focus = focus;
            target.feedback.surfaces = hammer.GetComponentsInChildren<MeshRenderer>(true);
        }

        public override void Suspend()
        {
            if (StepId == JobStep.Rhythm) RestartBeat();
        }

        void RestartBeat()
        {
            age = timer = 0;
            beatIndex = lastHit = 0;
            Error = float.PositiveInfinity;
        }

        public override void Present(float time, bool returning)
        {
            seconds.localRotation = Quaternion.Euler(0,Mathf.Floor(time)*6,0);
            if (!returning) broken.localRotation = Quaternion.Euler(0,144*time,0);
        }

        public override bool Accepts(Part id) => StepId switch
        {
            JobStep.TurnOver or JobStep.FaceUp => id == Part.Workpiece,
            JobStep.RemoveFault => id == Part.Fault,
            JobStep.TakeSpare => id == Part.Insert,
            JobStep.Install => id == Part.Seat,
            JobStep.WindAlarm => id == Part.Insert && !ringing,
            JobStep.Rhythm => id == Part.Test,
            JobStep.SetAlarm => id == Part.Crown,
            _ => false
        };

        protected override bool GuideWorkpiece => StepId == JobStep.FaceUp;
        protected override bool Guide(Part id) => StepId == JobStep.Rhythm ? id == Part.Test : Accepts(id);
        protected override float GuideLight(Part id)
        {
            if (StepId == JobStep.Rhythm && id == Part.Test)
                return Beat ? .94f : .19f;
            if (StepId == JobStep.WindAlarm && id == Part.Insert) return .52f;
            return base.GuideLight(id);
        }

        protected override void Click(Part id)
        {
            switch (StepId)
            {
                case JobStep.TurnOver:
                    Flip(true);
                    Enter(JobStep.RemoveFault);
                    break;
                case JobStep.RemoveFault:
                    order.Diagnose();
                    hand.ReturnAll();
                    effects.Lift(broken,.33f);
                    Move(broken,scrap,.53f,1,.76f);
                    Enter(JobStep.Fetch);
                    break;
                case JobStep.TakeSpare: Take(insert,JobStep.Install); break;
                case JobStep.Install:
                    Move(insert,square,.49f,arc:.72f);
                    Enter(JobStep.WindAlarm);
                    break;
                case JobStep.WindAlarm:
                    Equip(Part.Key);
                    if (!windingContact)
                    {
                        windingContact = new GameObject("Winding contact").transform;
                        windingContact.SetParent(square,false);
                        windingContact.localPosition = Vector3.up*.103f;
                    }
                    Lock = windingContact;
                    timer = 0;
                    ringing = true;
                    audioBank.Play(VisitSound.Ratchet);
                    break;
                case JobStep.Rhythm:
                    if (!Beat)
                    {
                        Misses++;
                        audioBank.Play(VisitSound.Reject,.53f);
                        return;
                    }
                    lastHit = beatIndex;
                    Hits++;
                    timer = 0;
                    effects.Snap(hammer,new Vector3(.082f,.135f,.515f),new Vector3(1,0,.44f),.205f);
                    effects.Glint(hammer,.38f,.17f);
                    audioBank.Play(VisitSound.Chime,.76f);
                    if (Hits == Profile.presses)
                    {
                        lastStrikePose = hammer.localRotation;
                        Enter(JobStep.FaceUp);
                    }
                    break;
                case JobStep.FaceUp:
                    Flip(false);
                    Enter(JobStep.SetAlarm);
                    break;
                case JobStep.SetAlarm:
                    setting.localPosition = settingRest;
                    setting.localRotation = settingRotation;
                    effects.Glint(setting,.115f,.28f);
                    Finish();
                    break;
            }
        }

        protected override void Animate(float dt)
        {
            seconds.localRotation = Quaternion.Euler(0,Mathf.Floor(order.ServiceTime)*6,0);
            if (StepId == JobStep.RemoveFault)
                broken.localRotation = Quaternion.Euler(0,78*age+33*Mathf.Sin(5*age),0);
            if (StepId == JobStep.WindAlarm && ringing)
            {
                Equip(Part.Key);
                Lock = windingContact;
                float t = Mathf.SmoothStep(0,1,timer/.85f);
                insert.localRotation = Quaternion.Euler(0,720*t,0);
                hand.Roll = 720*t;
                float previous = Mathf.SmoothStep(0,1,(timer-dt)/.85f);
                if ((previous < .125f && t >= .125f) || (previous < .625f && t >= .625f))
                    effects.Glint(insert,.33f,.21f);
                if (Mathf.FloorToInt(timer*12) != Mathf.FloorToInt((timer-dt)*12))
                    audioBank.At(VisitSound.RatchetAlt,insert.position,.7f,.76f+.55f*t);
                if (t >= 1)
                {
                    ringing = false;
                    effects.Glint(insert,.32f);
                    hand.ReturnAll();
                    Enter(JobStep.Rhythm);
                    RestartBeat();
                }
            }
            if (StepId == JobStep.Rhythm)
            {
                float cycles = age/Profile.period;
                beatIndex = Mathf.FloorToInt(cycles+.5f);
                if (Mathf.FloorToInt(cycles) != Mathf.FloorToInt((age-dt)/Profile.period))
                    audioBank.At(VisitSound.Tick,hammer.position,.92f,.86f);
                Error = Mathf.Abs(cycles-beatIndex)*Profile.period;
                float bounce = lastHit > 0 ? Mathf.Exp(-10*timer)*Mathf.Sin(31*timer) : 0;
                hammer.localRotation = Quaternion.Euler(0,Mathf.Cos(cycles*2*Mathf.PI)*33+13*bounce,0);
                testPin.localPosition = Vector3.up*(.051f*Hits);
            }
            if (StepId == JobStep.FaceUp)
            {
                // Keep the freed striker moving while the player inspects the
                // successful test, then turn the instrument over to set the time.
                float swing = 15*Mathf.Sin(age/Profile.period*2*Mathf.PI);
                hammer.localRotation = Quaternion.Slerp(lastStrikePose,Quaternion.Euler(0,swing,0),
                    Mathf.SmoothStep(0,1,age/.25f));
                int beat = Mathf.FloorToInt(age*2);
                if (beat != Mathf.FloorToInt((age-dt)*2))
                    audioBank.At((beat & 1)==0 ? VisitSound.Tick : VisitSound.Tock,body.position,.83f,.88f);
            }
            if (StepId == JobStep.SetAlarm)
            {
                // A light pull and twist around the stem, with a rest between turns.
                float t = Mathf.Clamp01(Mathf.Repeat(age,2.4f)/1.14f);
                float lift = Mathf.Sin(Mathf.PI*t);
                setting.localPosition = settingRest + Vector3.right*(.02f*lift*lift);
                setting.localRotation = settingRotation*Quaternion.AngleAxis(26f*lift*Mathf.Sin(t*2*Mathf.PI),Vector3.up);
            }
            if (StepId == JobStep.Prove)
            {
                float t = Mathf.SmoothStep(0,1,age/.84f);
                alarm.localRotation = Quaternion.Euler(0,136+64*t,0);
                setting.localRotation = Quaternion.Euler(360*t,0,90);
                if (age >= .85f && age-dt < .85f)
                {
                    effects.Glint(alarm,.63f,.28f);
                    audioBank.Play(VisitSound.Chime,.76f);
                    timer = 0;
                }
                if (age >= .85f)
                {
                    float ring = Mathf.Clamp01((2.1f-age)*4);
                    body.localRotation = Quaternion.Euler(0,0,1.3f*ring*Mathf.Sin(age*82));
                    hammer.localRotation = Quaternion.Euler(0,31*ring*Mathf.Sin(age*48),0);
                }
                if (age >= 2.58f) Enter(JobStep.Ready);
            }
        }
    }
}
