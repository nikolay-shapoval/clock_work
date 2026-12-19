using UnityEngine;

namespace LastMinute
{
    public sealed class SnapPoint : MonoBehaviour
    {
        public Part destination;
        public Part accepts;
        public float radius = .24f;
        public float angleTolerance = 180f;
        public int symmetry = 1;
        public Transform seat;
        public GameObject preview;
        public Transform Anchor => seat != null ? seat : transform;

        public bool Accepts(Part part) => part == accepts ||
            (accepts == Part.LeftScrew && part == Part.RightScrew && destination != Part.Tray);

        public bool Aligned(Quaternion orientation) =>
            angleTolerance >= 180 || Mathf.Abs(AngularError(orientation)) <= angleTolerance;

        public float AngularError(Quaternion orientation)
        {
            float step = 360f / Mathf.Max(1, symmetry);
            Vector3 forward = Quaternion.Inverse(Anchor.rotation) * orientation * Vector3.forward;
            float angle = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            return Mathf.Repeat(angle + step * .5f, step) - step * .5f;
        }

        public bool InReach(Camera view, Vector2 screen)
        {
            Vector3 a = view.WorldToScreenPoint(Anchor.position);
            Vector3 b = view.WorldToScreenPoint(Anchor.position + view.transform.right * radius);
            float pixels = Mathf.Max(27f * InteractionManager.UIScale, Mathf.Abs(b.x - a.x));
            return a.z > 0 && ((Vector2)a - screen).sqrMagnitude <= pixels * pixels;
        }
    }
}
