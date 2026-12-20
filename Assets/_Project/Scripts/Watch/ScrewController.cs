using UnityEngine;

namespace LastMinute
{
    [System.Serializable]
    public sealed class ScrewController
    {
        public Interactable screw;
        public Transform head;
        public float slotAngle;

        public void Step(Fastener model)
        {
            float height = model.InTray || screw.movable.IsHeld ? 0f : model.Lift * .133f * screw.movable.Approach;
            head.localPosition = new Vector3(0, height, 0);
            head.localRotation = Quaternion.Euler(0, slotAngle - model.Degrees, 0);
        }
    }
}
