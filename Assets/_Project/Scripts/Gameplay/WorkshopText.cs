namespace LastMinute
{
    public static class WorkshopText
    {
        public static string Instruction(GameProgressManager game)
        {
            switch (game.Stage)
            {
                case RepairStage.Examine: return "Examine the watch.";
                case RepairStage.Unlatch: return "Open the cover at the small brass latch.";
                case RepairStage.Diagnose: return "Take the magnifying glass. Examine the movement.";
                case RepairStage.Unfasten:
                    if (game.Assembly.Left.InTray || game.Assembly.Right.InTray)
                        return "Loosen the other screw.";
                    return "Take the screwdriver and loosen both screws.";
                case RepairStage.LiftBridge: return "Lift the retaining bridge into the parts tray.";
                case RepairStage.Extract: return "Use the tweezers to lift the damaged wheel.";
                case RepairStage.Replace: return "Fit the spare wheel to the empty shaft.";
                case RepairStage.RefitBridge: return "Seat the bridge on its two posts.";
                case RepairStage.Fasten: return "Use the screwdriver to return both screws and tighten them.";
                case RepairStage.Wind: return "Fit the winding key to the square arbor.";
                case RepairStage.Regulate: return "Take the screwdriver. Adjust the balance wheel.";
                case RepairStage.Close: return "The watch is running. Close the cover.";
                default: return "";
            }
        }

        public static string Observation(Part id)
        {
            switch (id)
            {
                case Part.Balance: return "The balance wheel appears intact.";
                case Part.Barrel: return "The spring is under tension.";
                case Part.Centre: return "The centre wheel turns freely.";
                case Part.Transfer: return "The gear teeth are worn but functional.";
                case Part.DamagedGear: return "A split rim. Two teeth are missing.";
                case Part.SpareGear: return "A sound wheel. Every tooth is present.";
                case Part.Bridge: return "A steel bridge holds the wheel in place.";
                case Part.RightScrew:
                case Part.LeftScrew: return "A slotted retaining screw.";
                default: return "";
            }
        }

        public static bool Suits(Part tool, RepairStage stage) => tool switch
        {
            Part.Driver => stage == RepairStage.Diagnose || stage == RepairStage.Unfasten || stage == RepairStage.Fasten || stage == RepairStage.Regulate,
            Part.Key => stage == RepairStage.Wind,
            Part.Tweezers => stage == RepairStage.LiftBridge || stage == RepairStage.Extract ||
                stage == RepairStage.Replace || stage == RepairStage.RefitBridge,
            Part.Loupe => true,
            _ => false
        };

        public static bool CanMagnify(Part id) => Wheel(id) || id == Part.SpareGear || Screw(id);
        public static bool Tool(Part id) => id >= Part.Loupe && id <= Part.Key;
        public static bool Screw(Part id) => id == Part.LeftScrew || id == Part.RightScrew;
        public static bool Wheel(Part id) => id == Part.DamagedGear || id == Part.Centre ||
            id == Part.Transfer || id == Part.Balance || id == Part.Barrel;
    }
}
