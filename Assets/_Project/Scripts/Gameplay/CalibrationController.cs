using System;

namespace LastMinute
{
    /// <summary>The same beat drives the escapement and the calibration indicator.</summary>
    public sealed class CalibrationController
    {
        public const float BeatRate = 2f;
        public const float Tolerance = .075f;
        public const int RequiredBeats = 4;
        public const int Divisions = 13;
        const float InitialOffset = -.77f;
        float travel = InitialOffset;
        public float Offset { get; private set; } = InitialOffset;
        public float ScrewAngle => Offset * 85f;
        public float StableSeconds { get; private set; }
        public int SettledBeats { get; private set; }
        public bool InTune => Math.Abs(Offset) <= Tolerance;
        public bool Locked { get; private set; }
        public double Beats { get; private set; }
        public double ReferenceBeats { get; private set; }
        public float Rate => InTune ? BeatRate : BeatRate * (1f + Offset * .38f);

        public void Adjust(float amount)
        {
            if (Locked || amount == 0) return;
            // Apply the fine gearing to absolute travel so reversing a drag
            // retraces the same path, even with very different input frame rates.
            travel = Math.Clamp(travel + amount, -1f, 1f);
            float t = Math.Min(1f, Math.Abs(travel) / .32f);
            Offset = travel * (.38f + .62f * t * t * (3f - 2f * t));
            if (InTune) ReferenceBeats = Beats;
            else
            {
                StableSeconds = 0f;
                SettledBeats = 0;
            }
        }

        public bool Advance(float dt)
        {
            int previous = (int)Beats;
            Beats += dt * Rate;
            ReferenceBeats += dt * BeatRate;
            if (InTune && !Locked)
            {
                StableSeconds += dt;
                // Count real escapement strikes. Entering the band never
                // restarts the watch or synthesizes an extra tick.
                SettledBeats = Math.Min(RequiredBeats, SettledBeats + (int)Beats - previous);
                if (SettledBeats == RequiredBeats)
                {
                    Offset = 0f;
                    Locked = true;
                }
            }
            return (int)Beats != previous;
        }
    }
}
