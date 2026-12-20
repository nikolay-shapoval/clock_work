namespace LastMinute
{
    public enum RepairStage
    {
        Examine, Unlatch, Diagnose, Unfasten, LiftBridge, Extract, Replace,
        RefitBridge, Fasten, Wind, Regulate, Close, Closing, Complete
    }

    public enum Part
    {
        None, Watch, Note, Cover, Latch, Loupe, Driver, Tweezers, Key, Regulator,
        Tray, Bridge, LeftScrew, RightScrew, DamagedGear, SpareGear, Barrel,
        Centre, Transfer, Balance, Spindle, LeftHole, RightHole, Arbor, Adjuster,
        Remote, Power, VolumeDown, VolumeUp, ChannelDown, ChannelUp, Handle, Banknotes, Ashtray,
        Radio, RadioTuner, TVPower, TVTuner, TVVolume, TVCabinet, LampSwitch, Coffee,
        // Existing IDs above are serialized in the original prefabs.
        MatEdge, Ledger, Pen, Landing, Customer, Offer,
        Row1, Row2, Row3, Row4, Row5,
        Box1, Box2, Box3, Box4, Box5,
        Springs, Keys, Hands, Screws, Axles, Glass,
        PinSupply, KeySupply, HandSupply, ScrewSupply, AxleSupply, GlassSupply,
        // A single, replaceable set of targets for the work currently on the mat.
        Workpiece, FastenerA, FastenerB, Plate, Fault, Seat, Insert, Crystal, Crown,
        BezelLeft, BezelRight, Test, Strap, FastenerSeatA, FastenerSeatB
    }

    public enum Cue
    {
        Pick, Return, Paper, Open, Close, Find, Turn, Unseat, ScrewIn, Tink,
        Grip, Extract, Seat, Lift, Bridge, Ratchet, Slip, Lock, Trim, Tuned,
        Reject, Tick, Tock, Arrive, OnRate
    }
}
