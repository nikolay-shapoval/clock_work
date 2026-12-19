using UnityEngine;

namespace LastMinute
{
    [System.Serializable]
    public sealed class WatchHandController
    {
        public Transform hour, minute, seconds;

        public void Set(double beats)
        {
            float time = (float)(beats / CalibrationController.BeatRate);
            hour.localRotation = Quaternion.Euler(0, 299.5f + time / 120f, 0);
            minute.localRotation = Quaternion.Euler(0, 354f + time * .1f, 0);
            seconds.localRotation = Quaternion.Euler(0, 218f + (int)beats * 3, 0);
        }
    }
}
