using UnityEngine;

namespace LastMinute
{
    // Physical controls use the same commands as the remote.
    public sealed class TelevisionControls : MonoBehaviour
    {
        public TVController receiver;
        public Transform channelKnob, volumeKnob, powerButton;
        Quaternion rest;
        Vector3 switchRest;
        const float ImpactDuration = .5f;
        float depression, shake, travel;
        Part turning;
        bool moved;
        int direction;

        void Awake()
        {
            rest = transform.localRotation;
            switchRest = powerButton.localPosition;
        }

        public static bool IsControl(Part part) => part == Part.TVPower ||
            part == Part.TVTuner || part == Part.TVVolume || part == Part.TVCabinet;

        void Turn(Part part, int sign)
        {
            receiver.Press(part == Part.TVTuner
                ? (sign > 0 ? Part.ChannelUp : Part.ChannelDown)
                : (sign > 0 ? Part.VolumeUp : Part.VolumeDown),true);
        }

        public bool Touch(PointerFrame input, Part focus, Camera camera)
        {
            if (input.RightDown) turning = Part.None;
            if (input.Down)
            {
                if (focus == Part.TVPower)
                {
                    depression = .2f;
                    receiver.Press(Part.Power,true);
                    return true;
                }
                if (focus == Part.TVCabinet)
                {
                    shake = ImpactDuration;
                    var ray = camera.ScreenPointToRay(input.Position);
                    var front = new Plane(-transform.forward,transform.TransformPoint(0,0,-1.1f));
                    receiver.Strike(front.Raycast(ray,out float d) ? transform.InverseTransformPoint(ray.GetPoint(d)).x : 0);
                    return true;
                }
                if (focus == Part.TVTuner || focus == Part.TVVolume)
                {
                    turning = focus;
                    travel = 0;
                    moved = false;
                    Transform knob = focus == Part.TVTuner ? channelKnob : volumeKnob;
                    direction = input.Position.x < camera.WorldToScreenPoint(knob.position).x ? -1 : 1;
                    return true;
                }
            }

            if (turning != Part.None)
            {
                if (input.Held)
                {
                    travel += input.Delta.x - input.Delta.y*.35f;
                    float detent = 21f * InteractionManager.UIScale;
                    if (Mathf.Abs(travel) >= detent)
                    {
                        int sign = travel > 0 ? 1 : -1;
                        Turn(turning,sign);
                        travel -= sign*detent;
                        moved = true;
                    }
                }
                if (input.Up || !input.Held)
                {
                    if (!moved && input.Up) Turn(turning,direction);
                    turning = Part.None;
                }
                return true;
            }

            if ((focus == Part.TVTuner || focus == Part.TVVolume) && input.Scroll != 0)
                Turn(focus,input.Scroll > 0 ? 1 : -1);
            return IsControl(focus);
        }

        public void Animate(float dt)
        {
            float count = Mathf.Max(1,receiver.channels.Length-1);
            float tuner = 120f - 240f*receiver.Index/count;
            float volume = 135f - 270f*receiver.Volume;
            float k = 1-Mathf.Exp(-16*dt);
            channelKnob.localRotation = Quaternion.Slerp(channelKnob.localRotation,Quaternion.Euler(0,0,tuner),k);
            volumeKnob.localRotation = Quaternion.Slerp(volumeKnob.localRotation,Quaternion.Euler(0,0,volume),k);
            depression = Mathf.Max(0,depression-dt);
            powerButton.localPosition = switchRest + Vector3.forward *
                (.013f*(receiver.Power ? 1 : 0) + .032f*Mathf.Sin(depression/.2f*Mathf.PI));
            if (shake > 0)
            {
                shake = Mathf.Max(0,shake-dt);
                // One heavy rock, then a smaller, faster vibration of the case.
                float t = ImpactDuration-shake;
                float decay = Mathf.Exp(-6.3f*t)*Mathf.Clamp01(shake/.12f);
                float rock = decay*Mathf.Sin(t*39);
                float rattle = decay*Mathf.Sin(t*81);
                transform.localRotation = rest*Quaternion.Euler(rock*3.4f,rock*2.7f,rattle*1.4f+rock*2.3f);
            }
            else transform.localRotation = rest;
        }
    }
}
