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
            bool moving = screw.movable.IsHeld || screw.movable.Returning;
            float height = model.InTray || moving ? 0f : model.Lift * .133f;
            head.localPosition = new Vector3(0, height, 0);
            head.localRotation = Quaternion.Euler(0, slotAngle - model.Degrees, 0);
        }
    }
}
