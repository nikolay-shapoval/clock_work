using System;

namespace LastMinute
{
    /// <summary>The authoritative repair state. Scene objects only present committed
    /// changes. A rejected placement leaves the part at its last valid location.</summary>
    public sealed class GameProgressManager
    {
        public RepairStage Stage { get; private set; } = RepairStage.Examine;
        public readonly WatchAssembly Assembly = new WatchAssembly();
        public readonly WindingController Spring = new WindingController();
        public readonly CalibrationController Balance = new CalibrationController();
        public readonly RepairStatistics Statistics = new RepairStatistics();
        public event Action<RepairStage> StageChanged;
        public event Action<bool> Tick;
        public float StageTime { get; private set; }
        // Keep the fourth strike visible while the screwdriver lifts away.
        public bool ConfirmingRate => Stage == RepairStage.Close && StageTime < .32f;
        public bool ShowingRate => Stage == RepairStage.Regulate || ConfirmingRate;
        public bool Loosening => Stage == RepairStage.Diagnose || Stage == RepairStage.Unfasten;

        void Enter(RepairStage next)
        {
            Stage = next;
            StageTime = 0f;
            StageChanged?.Invoke(next);
        }

        public void Step(float dt)
        {
            StageTime += dt;
            if (Stage < RepairStage.Closing) Statistics.CountTime(dt);
            if (!Spring.Running) return;
            if (Balance.Advance(dt)) Tick?.Invoke(((int)Balance.Beats & 1) == 0);
            if (Stage == RepairStage.Regulate && Balance.Locked) Enter(RepairStage.Close);
        }

        public bool Examine(Part id)
        {
            if (id == Part.Watch && Stage == RepairStage.Examine)
                Enter(RepairStage.Unlatch);
            else if (id == Part.Latch && Stage == RepairStage.Unlatch)
                Enter(RepairStage.Diagnose);
            else if (id == Part.DamagedGear && Stage == RepairStage.Diagnose)
                Enter(RepairStage.Unfasten);
            else if ((id == Part.Cover || id == Part.Latch) && Stage == RepairStage.Close)
                Enter(RepairStage.Closing);
            else return false;
            return true;
        }

        public bool Turn(Part id, float degrees)
        {
            Fastener screw = Assembly.Screw(id);
            if (screw == null || screw.InTray || degrees <= 0f) return false;
            if (Loosening && !screw.Loose)
            {
                screw.Turn(degrees, 610f);
                if (screw.Loose && Stage == RepairStage.Diagnose) Enter(RepairStage.Unfasten);
                return screw.Loose;
            }
            if (Stage != RepairStage.Fasten || screw.Tight) return false;
            screw.Turn(-degrees, 420f);
            if (Assembly.Secured) Enter(RepairStage.Wind);
            return screw.Tight;
        }

        public bool Allows(Part id, Part target)
        {
            Fastener screw = Assembly.Screw(id);
            switch (Stage)
            {
                case RepairStage.Unfasten:
                    return screw != null && screw.Loose && !screw.InTray && target == Part.Tray;
                case RepairStage.LiftBridge:
                    return id == Part.Bridge && target == Part.Tray && Assembly.ScrewsStored;
                case RepairStage.Extract:
                    return id == Part.DamagedGear && target == Part.Tray && !Assembly.BridgeInstalled;
                case RepairStage.Replace:
                    return id == Part.SpareGear && target == Part.Spindle && Assembly.Gear == GearState.Empty;
                case RepairStage.RefitBridge:
                    return id == Part.Bridge && target == Part.Bridge && Assembly.Gear == GearState.Replaced;
                case RepairStage.Fasten:
                    return screw != null && screw.InTray && Assembly.Vacant(target) && Assembly.BridgeInstalled;
                default: return false;
            }
        }

        public bool Place(Part id, Part target)
        {
            if (!Allows(id, target)) return false;
            switch (Stage)
            {
                case RepairStage.Unfasten:
                    Assembly.Screw(id).Store();
                    if (Assembly.ScrewsStored) Enter(RepairStage.LiftBridge);
                    break;
                case RepairStage.LiftBridge:
                    Assembly.BridgeInstalled = false;
                    Enter(RepairStage.Extract);
                    break;
                case RepairStage.Extract:
                    Assembly.Gear = GearState.Empty;
                    Enter(RepairStage.Replace);
                    break;
                case RepairStage.Replace:
                    Assembly.Gear = GearState.Replaced;
                    Enter(RepairStage.RefitBridge);
                    break;
                case RepairStage.RefitBridge:
                    Assembly.BridgeInstalled = true;
                    Enter(RepairStage.Fasten);
                    break;
                case RepairStage.Fasten:
                    Assembly.Screw(id).Place(target);
                    break;
            }
            return true;
        }

        public void Wind(float degrees)
        {
            if (Stage == RepairStage.Wind && Assembly.ReadyToWind) Spring.Advance(degrees);
        }

        public bool ReleaseKey()
        {
            if (Stage != RepairStage.Wind || !Assembly.ReadyToWind || !Spring.Release()) return false;
            Enter(RepairStage.Regulate);
            return true;
        }

        public void Adjust(float change)
        {
            if (Stage == RepairStage.Regulate) Balance.Adjust(change);
        }

        public void End()
        {
            if (Stage == RepairStage.Closing) Enter(RepairStage.Complete);
        }
    }
}
