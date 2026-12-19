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

        public void Step(RepairStage stage, float dt)
        {
            bool open = stage >= RepairStage.Diagnose && stage <= RepairStage.Close;
            Amount = Mathf.MoveTowards(Amount, open ? 1f : 0f, dt * 1.65f);
            float k = Mathf.SmoothStep(0, 1, Amount);
            hinge.localRotation = Quaternion.Euler(0, 0, k * 166f);
            latch.localRotation = Quaternion.Euler(0, 0, -Mathf.Sin(Amount * Mathf.PI) * 38f);
        }
    }
}
