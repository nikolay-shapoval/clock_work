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
        int removed;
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
            StepId == JobStep.Press ? Part.Driver : Part.None;

        void Display(float t, bool testing)
        {
            int m = (16*60 + 38 + (int)(order.ServiceTime/60)) % (24*60);
            if (m != minute) { time.text = $"{m/60:00} {m%60:00}"; minute = m; }
            bool connected = testing || Mathf.Repeat(t,2.1f) < .84f || Mathf.Repeat(t,.91f)<.084f;
            if (digits.activeSelf != connected) digits.SetActive(connected);
            colon.SetActive(Mathf.Repeat(t,1)<.5f);
        }

        public override void Present(float time, bool returning) => Display(time,returning);

        public override bool Accepts(Part id)
        {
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
            switch (StepId)
            {
                case JobStep.TurnOver:
                    Flip(true);
                    Enter(JobStep.Unscrew);
                    break;
                case JobStep.Unscrew:
                case JobStep.Refit:
                    BeginBolt(id == Part.FastenerA ? 0 : 1,StepId == JobStep.Unscrew);
                    break;
                case JobStep.LiftPlate:
                    Move(lid,lidTray);
                    Enter(JobStep.RemoveFault);
                    break;
                case JobStep.RemoveFault:
                    BeginBolt(2,true);
                    break;
                case JobStep.TakeSpare: Take(insert,JobStep.Install); break;
                case JobStep.Install:
                    Move(insert,mount);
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
                    if (Hits >= Profile.presses)
                    {
                        hand.ReturnAll();
                        Enter(JobStep.ReturnPlate);
                        audioBank.Play(VisitSound.Clasp);
                    }
                    break;
                case JobStep.ReturnPlate:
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
            if (StepId == JobStep.Press)
            {
                Lock = insert;
                if (timer > Profile.period && !eased && Hits > 0)
                {
                    Hits--;
                    eased = true;
                    Misses++;
                    insert.localRotation = Quaternion.Euler(0,Hits*74,0);
                    if (hand.Tool == Part.Driver) hand.Roll += 74;
                    audioBank.Play(VisitSound.Reject,.56f);
                }
            }
            float looseFraction = 1f-Hits/(float)Profile.presses;
            if (insert.parent == mount) insert.localPosition = Vector3.up*(looseFraction*.109f);
            clamp.localRotation = Quaternion.Euler(0,0,looseFraction*(2.5f+1.6f*Mathf.Cos(age*6)));
            Display(order.ServiceTime,Hits == Profile.presses);
            if (StepId == JobStep.Prove && age >= 2.45f) Enter(JobStep.Ready);
        }

        Transform Bolt => activeBolt == 2 ? ruined : bolts[activeBolt];
        Transform BoltSeat => activeBolt == 2 ? mount : capSeats[activeBolt];
        Transform BoltTray => activeBolt == 2 ? scrap : inTray[activeBolt];

        void BeginBolt(int index, bool remove)
        {
            Equip(Part.Driver);
            activeBolt = index;
            removingBolt = remove;
            boltTime = 0;
            tooth = 0;
            toolRoll = hand.Roll;
            var bolt = Bolt;
            boltStart = bolt.position;
            boltRotation = bolt.rotation;
            bolt.SetParent(remove ? BoltTray : BoltSeat,true);
            boltScale = bolt.localScale;
            Lock = bolt;
        }

        void AnimateBolt(float dt)
        {
            const float contact = .15f, turnDuration = .64f, carryDuration = .43f;
            boltTime += dt;
            Equip(Part.Driver);
            var bolt = Bolt;
            var seat = BoltSeat;
            var tray = BoltTray;
            Lock = bolt;
            float turnStart = removingBolt ? contact : contact+carryDuration;
            float carryStart = removingBolt ? contact+turnDuration : contact;
            float turning = Mathf.SmoothStep(0,1,(boltTime-turnStart)/turnDuration);
            float carry = Mathf.SmoothStep(0,1,(boltTime-carryStart)/carryDuration);
            var raised = seat.position+seat.up*.14f;

            if (removingBolt)
            {
                var unseated = Vector3.Lerp(boltStart,raised,turning);
                bolt.position = Vector3.Lerp(unseated,tray.position,carry)+Vector3.up*(.45f*Mathf.Sin(carry*Mathf.PI));
                bolt.rotation = Quaternion.Slerp(boltRotation*Quaternion.Euler(0,-720*turning,0),tray.rotation,carry);
            }
            else
            {
                bolt.position = Vector3.Lerp(boltStart,raised,carry)+Vector3.up*(.45f*Mathf.Sin(carry*Mathf.PI));
                bolt.position = Vector3.Lerp(bolt.position,seat.position,turning);
                bolt.rotation = Quaternion.Slerp(boltRotation,seat.rotation,carry)*Quaternion.Euler(0,720*turning,0);
            }
            bolt.localScale = Vector3.Lerp(boltScale,Vector3.one,carry);
            hand.Roll = toolRoll+(removingBolt ? -720 : 720)*turning;
            int currentTooth = Mathf.FloorToInt(turning*5);
            if (currentTooth > tooth)
            {
                tooth = currentTooth;
                audioBank.At((tooth & 1)==0 ? VisitSound.Turn : VisitSound.TurnAlt,bolt.position,.83f);
            }
            if (boltTime < contact+turnDuration+carryDuration) return;

            bolt.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            bolt.localScale = Vector3.one;
            audioBank.At(removingBolt ? VisitSound.Tink : VisitSound.Lock,bolt.position,.8f);
            int index = activeBolt;
            activeBolt = -1;
            Lock = null;
            if (index == 2)
            {
                hand.ReturnAll();
                order.Diagnose();
                Enter(JobStep.Fetch);
                return;
            }
            removed ^= 1 << index;
            if (removed == 3 || removed == 0)
            {
                hand.ReturnAll();
                Enter(removingBolt ? JobStep.LiftPlate : JobStep.FaceUp);
            }
        }
    }
}
