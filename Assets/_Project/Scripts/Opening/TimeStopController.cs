using UnityEngine;

namespace LastMinute
{
    // The visitor, snow and media stop. Only the player's view, pulse and
    // input follow the same unscaled catch clock, which stops in the menu.
    public sealed class TimeStopController : MonoBehaviour
    {
        public ParticleSystem dust;
        public TVController receiver;
        public bool Active { get; private set; }

        static readonly int Stillness = Shader.PropertyToID("_TLMStillness");
        static readonly float[] Beats = { .18f,.867f,1.46f,1.954f,2.351f };
        Camera lens;
        Interactable watch;
        AudioManager sound;
        HintUI hints;
        Vector3 eye, pivot, travel;
        Quaternion orientation, orbit;
        bool resumeDust, acquired;
        float weight, returnTime;
        int nextBeat;

        public void Initialize(InteractionManager scene, AudioManager audio, HintUI ui)
        {
            sound = audio;
            watch = scene[Part.Watch];
            lens = scene.view;
            hints = ui;
        }

        public void Freeze()
        {
            Active = true;
            receiver.Pause(true);
            resumeDust = dust && dust.isPlaying;
            if (resumeDust) dust.Pause();
            eye = lens.transform.position;
            orientation = lens.transform.rotation;
            pivot = watch.Centre;
            nextBeat = 0;
            acquired = false;
            weight = .73f;
            Shader.SetGlobalFloat(Stillness,weight);
        }

        public void FrameCatch(float age, bool aimed)
        {
            float u = Mathf.Clamp01(age / WatchThrowController.CatchTime);
            if (nextBeat < Beats.Length && age >= Beats[nextBeat])
            {
                nextBeat++;
                sound.Heartbeat(Mathf.SmoothStep(0,1,age/2.5f));
            }
            if (aimed && !acquired)
            {
                sound.At(VisitSound.Tink,pivot,.22f,.79f);
                acquired = true;
            }

            // A small weight shift around the line of sight keeps the point
            // under the cursor still, even with an off-axis mobile projection.
            float sway = Mathf.Sin(2*Mathf.PI*u)*Mathf.Sin(Mathf.PI*u);
            float advance = .032f*Mathf.SmoothStep(0,1,u);
            orbit = Quaternion.AngleAxis(.62f*sway,orientation*Vector3.up);
            travel = pivot + orbit*(eye-pivot)*(1-advance) - eye;
            lens.transform.SetPositionAndRotation(eye+travel,orbit*orientation);
            Vector2 centre = lens.WorldToScreenPoint(pivot);
            Vector2 edge = lens.WorldToScreenPoint(pivot+lens.transform.right*.85f);
            float radius = Vector2.Distance(centre,edge);
            watch.minimumRadius = Mathf.Max(69,radius/InteractionManager.UIScale);
            hints.CatchGuide(centre,radius,1-u,aimed);
        }

        public void Release()
        {
            Active = false;
            hints.EndCatchGuide();
            if (resumeDust && dust) dust.Play();
            receiver.Pause(false);
            returnTime = 0;
        }

        public void Step(float dt)
        {
            if (!Active && weight <= 0) return;
            if (!Active)
            {
                // Apply the remaining offset to the normal camera rig's pose.
                returnTime += dt;
                float mix = 1-Mathf.SmoothStep(0,1,returnTime/.30f);
                var view = lens.transform;
                view.SetPositionAndRotation(view.position+travel*mix,
                    Quaternion.Slerp(Quaternion.identity,orbit,mix)*view.rotation);
            }
            weight = Mathf.MoveTowards(weight,Active ? 1 : 0,dt*(Active ? 3f : 2.4f));
            Shader.SetGlobalFloat(Stillness,weight);
        }

        void OnDisable()
        {
            if (weight != 0) Shader.SetGlobalFloat(Stillness,0);
        }
    }
}
