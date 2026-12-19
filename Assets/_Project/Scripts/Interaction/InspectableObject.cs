using UnityEngine;

namespace LastMinute
{
    /// <summary>Turn the workpiece on its pad. Its angle settles back to the
    /// indexed position when the player reaches for a tool.</summary>
    public sealed class InspectableObject : MonoBehaviour
    {
        public float maxYaw = 38;
        public float maxTilt = 12;
        public bool Dragging { get; private set; }
        Vector2 angles;
        Quaternion initial;
        Vector3 start;
        float lift;

        void Awake()
        {
            initial = transform.localRotation;
            start = transform.localPosition;
        }

        public void Begin() => Dragging = true;
        public void Release() => Dragging = false;
        public void Centre() => angles = Vector2.zero;

        public void Drag(Vector2 delta, float sensitivity)
        {
            if (!Dragging) return;
            angles += delta * (.28f * sensitivity / InteractionManager.UIScale);
            angles.x = Mathf.Clamp(angles.x, -maxYaw, maxYaw);
            angles.y = Mathf.Clamp(angles.y, -maxTilt, maxTilt);
        }

        public void Step(float dt, float arrival = 0f)
        {
            float k = 1f - Mathf.Exp(-14f * dt);
            lift = Mathf.Lerp(lift, (Dragging ? .1f : 0f) + Mathf.Abs(angles.y) * .019f, k);
            transform.localPosition = start + Vector3.up * (arrival + lift);
            transform.localRotation = Quaternion.Slerp(transform.localRotation,
                initial * Quaternion.Euler(-angles.y, angles.x, 0), k);
        }
    }
}
