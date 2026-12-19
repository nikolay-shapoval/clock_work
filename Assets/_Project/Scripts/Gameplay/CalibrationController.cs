using System;

namespace LastMinute
{
    /// <summary>The same beat drives the escapement and the calibration indicator.</summary>
    public sealed class CalibrationController
    {
        public const float BeatRate = 2f;
        public const float Tolerance = .075f;
        public const float SettleSeconds = 3.5f;
        public float Offset { get; private set; } = -.77f;
        public float StableSeconds { get; private set; }
        public bool InTune => Math.Abs(Offset) <= Tolerance;
        public bool Locked { get; private set; }
        public double Beats { get; private set; }
        public double ReferenceBeats { get; private set; }
        public float Rate => BeatRate * (1f + Offset * .38f);

        public void Adjust(float amount)
        {
            if (Locked) return;
            Offset = Math.Clamp(Offset + amount, -1f, 1f);
            if (!InTune) StableSeconds = 0f;
        }

        public bool Advance(float dt)
        {
            int previous = (int)Beats;
            ReferenceBeats += dt * BeatRate;
            Beats += dt * Rate;
            if (InTune && !Locked)
            {
                StableSeconds += dt;
                if (StableSeconds >= SettleSeconds)
                {
                    Offset = 0f;
                    Locked = true;
                }
            }
            return (int)Beats != previous;
        }
    }
}
