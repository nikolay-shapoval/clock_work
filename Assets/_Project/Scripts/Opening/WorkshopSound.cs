using UnityEngine;

namespace LastMinute
{
    public sealed partial class AudioManager
    {
        bool driverTooth, windingTooth;

        public void WallBeat(bool high, Vector3 position)
        {
            if (!Ready || (owner.State != Session.Arrival && owner.State != Session.Playing) || owner.opening.Catching)
                return;
            // Keep the escapement on the bench readable during calibration.
            float gain = owner.opening.Listening || owner.Game.Stage == RepairStage.Regulate ? .035f : .26f;
            At(high ? VisitSound.WallTick : VisitSound.WallTock,position,gain);
        }

        void PickTool(Part tool)
        {
            var item = owner.repair.scene[tool];
            var sound = tool == Part.Tweezers ? VisitSound.Tweezer : VisitSound.Pick;
            At(sound,item.Centre,.86f,tool == Part.Loupe ? .78f : tool == Part.Key ? 1.18f : 1);
            item.movable.Settled -= ReturnTool;
            item.movable.Settled += ReturnTool;
        }

        void ReturnTool(DraggableObject item)
        {
            item.Settled -= ReturnTool;
            At(VisitSound.ToolDown,item.transform.position,.64f);
        }

        void RepairSound(Cue cue, float pitch)
        {
            var sound = cue switch
            {
                Cue.Pick => VisitSound.Pick,
                Cue.Return => VisitSound.ToolDown,
                Cue.Paper => VisitSound.SlipPaper,
                Cue.Open => VisitSound.CoverOpen,
                Cue.Close => VisitSound.CoverClose,
                Cue.Find => VisitSound.Trim,
                Cue.Turn => (driverTooth = !driverTooth) ? VisitSound.Turn : VisitSound.TurnAlt,
                Cue.Unseat => VisitSound.Unseat,
                Cue.ScrewIn => VisitSound.ScrewIn,
                Cue.Tink => VisitSound.Tink,
                Cue.Grip => VisitSound.Tweezer,
                Cue.Extract => VisitSound.GearLift,
                Cue.Seat => VisitSound.GearSeat,
                Cue.Lift => VisitSound.BridgeLift,
                Cue.Bridge => VisitSound.BridgeSeat,
                Cue.Ratchet => (windingTooth = !windingTooth) ? VisitSound.Ratchet : VisitSound.RatchetAlt,
                Cue.Slip => VisitSound.Slip,
                Cue.Lock or Cue.OnRate => VisitSound.Lock,
                Cue.Trim => VisitSound.Trim,
                Cue.Tuned => VisitSound.Clasp,
                Cue.Reject => VisitSound.Reject,
                Cue.Tick => VisitSound.Tick,
                Cue.Tock => VisitSound.Tock,
                Cue.Arrive => VisitSound.SetDown,
                _ => throw new System.ArgumentOutOfRangeException(nameof(cue))
            };
            float gain = cue switch
            {
                Cue.Tick or Cue.Tock => owner.Game.Stage == RepairStage.Regulate ? 1f : .82f,
                Cue.Turn or Cue.Ratchet => .68f,
                Cue.Find => .49f,
                Cue.OnRate => .74f,
                Cue.Tuned => .90f,
                Cue.Return => .28f,
                _ => .95f
            };
            var position = cue == Cue.Tink ? owner.repair.scene[Part.Tray].Centre : owner.repair.watch.transform.position;
            At(sound,position,gain,pitch);
        }
    }
}
