using UnityEngine;

namespace LastMinute
{
    public sealed class ServiceWindowController : MonoBehaviour
    {
        public Transform hinge, latch, glass;
        public HoverFeedback handle;
        public AudioManager sound;
        public bool LatchedOpen { get; private set; }
        public float Angle { get; private set; }
        public int Knocks { get; private set; }
        float elapsed, travel;
        bool closing, seated;

        VisitSound pattern;
        public void Knock(VisitSound soundPattern = VisitSound.Knock)
        {
            Knocks++;
            elapsed = 0;
            pattern = soundPattern;
            sound.Play(pattern,.91f);
        }

        public void Open()
        {
            if (LatchedOpen) return;
            LatchedOpen = true;
            travel = 0;
            handle.Prompt = 0;
            sound.Play(VisitSound.Hinge);
        }

        static float Impact(float t, float frequency)
        {
            return t < 0 || t > .46f ? 0 : Mathf.Cos(frequency*t) * Mathf.Exp(-10f*t);
        }

        public void Step(float dt)
        {
            if (Knocks == 0) return;
            elapsed += dt;
            bool waiting = !LatchedOpen;
            handle.Prompt = waiting ? .64f + .25f*Mathf.Cos(elapsed*4.8f) : 0;

            // The chosen pattern tracks its recorded taps. Glass rattles inside
            // the frame, while the much heavier hinge barely moves.
            float rattle = 0, swing = 0;
            if (LatchedOpen) travel += dt;
            if ((waiting || (!closing && travel < .13f)) && elapsed < 1.12f)
            {
                float residual = waiting ? 1 : 1-Mathf.SmoothStep(0,1,travel/.13f);
                rattle = residual*Impulses(73);
                swing = residual*Impulses(42);
            }

            // The heavy sash slows at the stop. Only the loose pane and pull
            // chatter as it seats. Wind and the street use the same eased angle.
            if (LatchedOpen)
            {
                float duration = closing ? .60f : .69f;
                float u = Mathf.SmoothStep(0,1,travel/duration);
                Angle = closing ? 1-u : u;
                float contact = travel-duration;
                if (contact >= 0)
                {
                    if (closing && !seated)
                    {
                        seated = true;
                        sound.Play(VisitSound.Latch,.67f);
                    }
                    float ring = Mathf.Sin(38*contact)*Mathf.Exp(-21*contact);
                    swing += (closing ? .28f : .87f)*ring;
                    rattle += (closing ? .57f : .23f)*ring;
                }
            }
            glass.localPosition = new Vector3(.075f*rattle,.055f*swing,-.026f*rattle);
            glass.localRotation = Quaternion.Euler(0,0,1.06f*rattle);
            hinge.localRotation = Quaternion.Euler(0,108f*Angle + swing*1.83f,0);
            // A short tug after the last tap, only on reminders. Fade it out
            // if the player takes the handle mid-motion.
            float tug = 0;
            if (Knocks > 1 && elapsed > 1.12f && elapsed < 2.12f && !closing)
            {
                float t = elapsed - 1.12f;
                float envelope = Mathf.Sin(t*Mathf.PI);
                tug = 6f*envelope*envelope*Mathf.Sin(t*2*Mathf.PI)*(1-Mathf.SmoothStep(0,1,travel/.13f));
            }
            latch.localRotation = Quaternion.Euler(0,0,rattle*5.7f + tug);
        }

        float Impulses(float hz)
        {
            float first = Impact(elapsed,hz);
            return pattern switch
            {
                VisitSound.SoftKnock => .68f*(first+Impact(elapsed-.32f,hz)),
                VisitSound.DriverKnock => first*1.15f+Impact(elapsed-.39f,hz)+Impact(elapsed-.54f,hz),
                VisitSound.DoubleKnock => first+Impact(elapsed-.65f,hz),
                VisitSound.HeavyKnock => 1.28f*first+1.1f*Impact(elapsed-.27f,hz),
                _ => first+1.14f*Impact(elapsed-.20f,hz)+Impact(elapsed-.48f,hz)
            };
        }

        public void ResetLatch()
        {
            Knocks = 0;
            travel = elapsed = Angle = 0;
            closing = seated = LatchedOpen = false;
            handle.Prompt = 0;
            hinge.localRotation = latch.localRotation = glass.localRotation = Quaternion.identity;
            glass.localPosition = Vector3.zero;
        }

        public void Shut()
        {
            if (!LatchedOpen || closing) return;
            sound.Play(VisitSound.HingeReturn,.84f);
            closing = true;
            travel = 0;
        }
    }
}
