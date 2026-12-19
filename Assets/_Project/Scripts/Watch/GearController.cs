using UnityEngine;

namespace LastMinute
{
    [System.Serializable]
    public sealed class GearController
    {
        public Transform wheel;
        public float degreesPerBeat;
        public float windingRatio;
        public float rest;

        public void Set(double beats, float turns)
        {
            float escapement = Mathf.SmoothStep(0, 1, Mathf.Clamp01((float)(beats % 1) * 5f));
            float advances = (int)beats + escapement;
            wheel.localRotation = Quaternion.Euler(0, rest + turns * 360f * windingRatio +
                                                     advances * degreesPerBeat, 0);
        }
    }
}
