using UnityEngine;

namespace LastMinute
{
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class Interactable : MonoBehaviour
    {
        public Part id;
        public string label;
        public Collider contact;
        public Transform focus;
        public int priority;
        public float minimumRadius = 19f;
        public DraggableObject movable;
        public HoverFeedback feedback;

        public Vector3 Centre => focus != null ? focus.position : contact.bounds.center;
        public bool Available => isActiveAndEnabled && contact.enabled;
    }
}
