using UnityEngine;

namespace LastMinute
{
    /// <summary>Immutable identity. The same record is used by the paper row, box and both visits.</summary>
    public sealed class WorkOrder
    {
        public readonly int Slot;
        public readonly string Number;
        public readonly CustomerProfile Profile;
        public Client Client => Profile.client;
        public bool Pocket => Client == Client.Gagik;
        public RepairKit Kit => Profile.kit;
        public bool Known { get; private set; }
        public bool Recorded { get; private set; }
        public bool Ready { get; private set; }
        public bool Paid { get; private set; }
        public bool Delivered { get; private set; }
        public bool Diagnosed { get; private set; }
        public bool SecondFault { get; private set; }
        public bool WheelRemoved { get; private set; }
        public bool HasSpare { get; private set; }
        public bool HasSecond { get; private set; }
        public bool CrystalRemoved { get; private set; }
        public bool CrystalReplaced { get; private set; }
        public Handoff Outcome { get; private set; }
        public ViewMode View = ViewMode.Bench;
        public float Zoom;
        public float ServiceTime;
        public event System.Action Changed;

        public WorkOrder(CustomerProfile profile, int slot)
        {
            Profile = profile;
            Slot = slot;
            Number = (48 + slot).ToString("000");
            Known = profile.advance;
        }

        public void Identify() => Known = true;
        public void Record(Handoff outcome)
        {
            if (Recorded || !Known || (Profile.advance && !Paid)) return;
            Recorded = true;
            Outcome = Pocket ? outcome : Handoff.Pending;
            Changed?.Invoke();
        }

        public void Diagnose(bool second = false)
        {
            if (Diagnosed && (!second || SecondFault)) return;
            Diagnosed = true;
            SecondFault |= second;
            Changed?.Invoke();
        }

        public void NeedWheel()
        {
            WheelRemoved = true;
            Diagnose();
        }

        public void RemoveCrystal()
        {
            CrystalRemoved = true;
            Changed?.Invoke();
        }

        public void ReplaceCrystal()
        {
            CrystalReplaced = true;
            Changed?.Invoke();
        }

        public Drawer Required
        {
            get
            {
                if (!Recorded || Ready) return Drawer.None;
                if (Pocket)
                {
                    if (CrystalRemoved && !HasSecond) return Drawer.Glass;
                    return WheelRemoved && !HasSpare ? Profile.supply : Drawer.None;
                }
                if (Kit.StepId == JobStep.Fetch && !HasSpare) return Profile.supply;
                if (Kit.StepId == JobStep.FetchGlass && !HasSecond) return Profile.secondSupply;
                return Drawer.None;
            }
        }

        public bool Take(Drawer kind)
        {
            if (kind == Drawer.None || Required != kind) return false;
            if (kind == Profile.supply) HasSpare = true;
            else HasSecond = true;
            return true;
        }

        public bool ReturnStock(Drawer drawer, RepairStage pocketStep)
        {
            if (!Recorded || Ready) return false;
            if (drawer == Profile.supply && HasSpare &&
                (Pocket ? pocketStep == RepairStage.Replace : Kit.StepId == JobStep.TakeSpare))
            {
                HasSpare = false;
                if (!Pocket) Kit.ReturnStock(false);
                return true;
            }
            if (Pocket && drawer == Drawer.Glass && HasSecond && !CrystalReplaced)
            {
                HasSecond = false;
                return true;
            }
            if (!Pocket && drawer == Profile.secondSupply && HasSecond && Kit.StepId == JobStep.TakeGlass)
            {
                HasSecond = false;
                Kit.ReturnStock(true);
                return true;
            }
            return false;
        }

        public void Complete()
        {
            if (!Recorded || Ready) return;
            Ready = true;
            Changed?.Invoke();
        }

        public bool Pay()
        {
            if (Paid || !(Profile.advance || Ready)) return false;
            Paid = true;
            Changed?.Invoke();
            return true;
        }

        public bool Deliver()
        {
            if (!Paid || !Ready || Delivered) return false;
            Delivered = true;
            Changed?.Invoke();
            return true;
        }
    }
}
