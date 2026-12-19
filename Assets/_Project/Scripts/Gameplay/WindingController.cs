using System;

namespace LastMinute
{
    /// <summary>Integrate the angular displacement against a rising spring load.
    /// The ratchet preserves partial winds between gestures.</summary>
    public sealed class WindingController
    {
        public const float GreenStart = .73f;
        public const float GreenEnd = .93f;
        public float Tension { get; private set; } = .08f;
        public float Turns { get; private set; }
        public bool Slipped { get; private set; }
        public bool InRange => Tension >= GreenStart && Tension <= GreenEnd;
        public bool Running { get; private set; }

        public void Advance(float clockwiseDegrees)
        {
            if (Running || Slipped || clockwiseDegrees <= 0f) return;
            float turns = Math.Min(80f, clockwiseDegrees) / 360f;
            Turns += turns;
            Tension = Math.Min(1f, Tension + turns * (.34f - Tension * .13f));
            Slipped = Tension > GreenEnd;
        }

        public void Cancel()
        {
            if (Running) return;
            if (Slipped) Tension = .48f;
            else if (InRange) Tension = GreenStart - .065f;
            Slipped = false;
        }

        public bool Release()
        {
            if (Running) return true;
            if (Slipped) Cancel();
            else if (InRange) Running = true;
            return Running;
        }
    }
}
