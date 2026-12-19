using System;

namespace LastMinute
{
    public enum GearState { Damaged, Empty, Replaced }

    /// <summary>A screw stays associated with its original tray recess, even if
    /// it is fitted to the opposite hole. A turn in progress survives a cancelled drag.</summary>
    public sealed class Fastener
    {
        public readonly Part Id;
        public Part Hole { get; private set; }
        public float Lift { get; private set; }
        public float Degrees { get; private set; }
        public bool InTray => Hole == Part.None;
        public bool Loose => Lift >= 1f;
        public bool Tight => Lift <= 0f;

        public Fastener(Part id, Part hole)
        {
            Id = id;
            Hole = hole;
        }

        internal void Store() => Hole = Part.None;
        internal void Place(Part hole) => Hole = hole;
        internal void Turn(float degrees, float fullTravel)
        {
            float before = Lift;
            Lift = Math.Clamp(before + degrees / fullTravel, 0f, 1f);
            Degrees += (Lift - before) * fullTravel;
        }
    }

    public sealed class WatchAssembly
    {
        public readonly Fastener Left = new Fastener(Part.LeftScrew, Part.LeftHole);
        public readonly Fastener Right = new Fastener(Part.RightScrew, Part.RightHole);
        public GearState Gear { get; internal set; } = GearState.Damaged;
        public bool BridgeInstalled { get; internal set; } = true;
        public bool ScrewsStored => Left.InTray && Right.InTray;
        public bool Secured => Left.Tight && Right.Tight && !Left.InTray && !Right.InTray;
        public bool ReadyToWind => Secured && BridgeInstalled && Gear == GearState.Replaced;

        public Fastener Screw(Part id) => id == Left.Id ? Left : id == Right.Id ? Right : null;

        public bool Vacant(Part hole) => (hole == Part.LeftHole || hole == Part.RightHole)
            && Left.Hole != hole && Right.Hole != hole;
    }
}
