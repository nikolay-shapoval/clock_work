using UnityEngine;

namespace LastMinute
{
    /// <summary>Ignore travel across the centre, teleports and radial movement.
    /// Sample screen-space angles so distance, perspective and DPI do not change a turn.</summary>
    public sealed class CircularMotion
    {
        bool tracking;
        float lastAngle;
        public void Reset() => tracking = false;

        public float Sample(Vector2 position, Vector2 centre, float deadZone)
        {
            Vector2 radial = position - centre;
            if (radial.sqrMagnitude < deadZone * deadZone)
            {
                Reset();
                return 0;
            }
            float angle = Mathf.Atan2(radial.y, radial.x) * Mathf.Rad2Deg;
            float delta = tracking ? Mathf.DeltaAngle(lastAngle, angle) : 0;
            lastAngle = angle;
            tracking = true;
            return Mathf.Abs(delta) < 100f ? delta : 0;
        }
    }
}
