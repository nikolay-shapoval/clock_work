using UnityEngine;

namespace LastMinute
{
    public sealed class WatchCoverController : MonoBehaviour
    {
        public Transform hinge;
        public Transform latch;
        public GameObject dustShield;
        public float Amount { get; private set; }
        public bool Moving => Amount > 0f && Amount < 1f;
        public bool Open => Amount > .995f;
        public bool JustClosed { get; private set; }

        public void Step(RepairStage stage, float dt)
        {
            bool open = stage >= RepairStage.Diagnose && stage <= RepairStage.Close;
            const float rate = 1.65f;
            // The final latch transient in CoverClose.wav is 558 ms into the clip.
            const float rebound = 1f - .558f*rate;
            float previous = Amount;
            Amount = Mathf.MoveTowards(Amount, open ? 1f : 0f, dt * rate);
            JustClosed = !open && previous > rebound && Amount <= rebound;
            float k = Mathf.SmoothStep(0, 1, Amount);
            if (!open)
            {
                // Brass meets the stop, then the latch takes up a small rebound.
                float t = Mathf.Clamp01((1-Amount)/(1-rebound));
                k = 1-t*t*(2-t);
                if (Amount < rebound) k = .005f*Mathf.Sin(Amount/rebound*Mathf.PI);
            }
            hinge.localRotation = Quaternion.Euler(0, 0, k * 166f);
            latch.localRotation = Quaternion.Euler(0, 0, -Mathf.Sin(Amount * Mathf.PI) * 38f);
        }
    }
}
