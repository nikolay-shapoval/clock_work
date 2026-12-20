using UnityEngine;

namespace LastMinute
{
    /// <summary>Free movement is kinematic. A short, vertical, gravity-driven drop
    /// is followed by a return to the last confirmed seat. Parts cannot roll away.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DraggableObject : MonoBehaviour
    {
        public Transform home;
        public Rigidbody body;
        public SphereCollider stop;
        public Vector3 gripEuler;
        public float height = .68f;
        public bool IsHeld { get; private set; }
        public bool Returning { get; private set; }
        public float Approach => Returning ? Mathf.SmoothStep(0,1,returnTime) : 1f;
        public bool Dropping { get; private set; }
        public event System.Action<DraggableObject> Settled;
        System.Action<DraggableObject> onSeat;
        float returnTime, dropTime, returnRate, lift;
        Vector3 start;
        Quaternion startRotation;

        public void Grab()
        {
            onSeat = null;
            SetPhysics(false);
            IsHeld = true;
            Returning = false;
        }

        void SetPhysics(bool value)
        {
            if (!value && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            Dropping = value;
            body.isKinematic = !value;
            body.useGravity = value;
            stop.enabled = value;
        }

        public void Follow(Vector3 point, Quaternion attitude, float dt)
        {
            float k = 1f - Mathf.Exp(-36f * dt);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, point, k),
                Quaternion.Slerp(transform.rotation, attitude, k));
        }

        public void ReturnTo(Transform seat, bool drop = false, float seconds = 1f/4.8f, float arc = .08f,
            System.Action<DraggableObject> contact = null)
        {
            // The workpiece can still be tilted after any deposit. Follow the
            // destination's frame so parts in the tray stay on the bench, and
            // a replacement on a shaft always moves with the watch.
            if (home != seat) transform.SetParent(seat, true);
            home = seat;
            onSeat = contact;
            IsHeld = false;
            Returning = true;
            returnTime = 0;
            returnRate = 1/Mathf.Max(.01f,seconds);
            lift = arc;
            dropTime = .19f;
            start = transform.position;
            startRotation = transform.rotation;
            SetPhysics(drop);
        }

        public void Step(float dt)
        {
            if (!Returning || IsHeld) return;
            if (Dropping)
            {
                dropTime -= dt;
                if (dropTime > 0f && transform.position.y > .13f) return;
                SetPhysics(false);
                start = transform.position;
                startRotation = transform.rotation;
            }

            returnTime += dt * returnRate;
            float t = Approach;
            Vector3 p = Vector3.Lerp(start, home.position, t);
            if (onSeat != null)
            {
                // Align before landing. The last few millimetres have weight.
                float down = Mathf.Clamp01(returnTime);
                p.y = Mathf.Lerp(start.y,home.position.y,down*down) + 4*lift*down*(1-down);
            }
            else p.y += Mathf.Sin(t * Mathf.PI) * lift;
            transform.SetPositionAndRotation(p, Quaternion.Slerp(startRotation, home.rotation, t));
            if (returnTime >= 1f)
            {
                Returning = false;
                var contact = onSeat;
                onSeat = null;
                contact?.Invoke(this);
                Settled?.Invoke(this);
            }
        }
    }
}
