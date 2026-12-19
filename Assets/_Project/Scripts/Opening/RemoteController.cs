using UnityEngine;

namespace LastMinute
{
    public sealed class RemoteController : MonoBehaviour
    {
        public DraggableObject body;
        public Transform[] caps;
        public Transform shelf;
        public TVController receiver;
        public bool Held => body.IsHeld;
        public bool TapToLift { get; set; }
        Vector2 start;
        Vector2 offset;
        bool moving;
        int button = -1;
        float depression;
        Vector3 rest;

        public static bool IsRemote(Part id) => id >= Part.Remote && id <= Part.ChannelUp;

        public void PutAway()
        {
            moving = false;
            body.ReturnTo(shelf);
        }

        void SetDown(DraggableObject remote)
        {
            remote.Settled -= SetDown;
            receiver.sound.At(VisitSound.ToolDown,remote.transform.position,.49f,.74f);
        }

        public void Step(PointerFrame input, Camera camera, Part hit, float dt)
        {
            if (input.RightDown || (input.Down && !IsRemote(hit)))
            {
                moving = false;
                if (Held) body.ReturnTo(body.home);
            }

            if (input.Down && IsRemote(hit))
            {
                if (hit != Part.Remote && (Held || !TapToLift))
                {
                    if (button >= 0) caps[button].localPosition = rest;
                    button = (int)hit-(int)Part.Power;
                    rest = caps[button].localPosition;
                    depression = .165f;
                    receiver.Press(hit);
                }
                if (!Held)
                {
                    if (hit == Part.Remote || TapToLift)
                        receiver.sound.At(VisitSound.Plastic,body.transform.position,.42f,.77f);
                    body.Settled -= SetDown;
                    body.Settled += SetDown;
                    body.Grab();
                    offset = Vector2.zero;
                }
                else if (hit == Part.Remote)
                {
                    moving = true;
                    start = input.Position;
                }
            }

            if (moving)
            {
                offset += new Vector2(input.Delta.x/Screen.width,input.Delta.y/Screen.height);
                offset.x = Mathf.Clamp(offset.x,-.093f,.078f);
                offset.y = Mathf.Clamp(offset.y,-.038f,.088f);
                if (input.Up || !input.Held)
                {
                    moving = false;
                    if ((input.Position-start).magnitude < 6*InteractionManager.UIScale) body.ReturnTo(body.home);
                }
            }

            if (Held)
            {
                // Keep the five raised buttons in reach without covering the hatch.
                float range = Mathf.Max(5.1f, 2.64f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f));
                bool narrow = camera.aspect < .91f;
                if (narrow) range = 3.48f/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
                var point = camera.ViewportToWorldPoint(new Vector3((narrow ? .727f : .787f)+offset.x,.276f+offset.y,range));
                var pose = camera.transform.rotation * Quaternion.Euler(-73,2,6);
                body.Follow(point,pose,dt*.35f);
            }

            if (button >= 0)
            {
                depression = Mathf.Max(0,depression-dt);
                caps[button].localPosition = rest - Vector3.up*(.031f*Mathf.Sin(depression/.165f*Mathf.PI));
                if (depression <= 0) button = -1;
            }
        }
    }
}
