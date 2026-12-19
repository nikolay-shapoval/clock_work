using UnityEngine;

namespace LastMinute
{
    // GameManager keeps sampling the pointer. The opening stops advancing the
    // actors while these independent media and particle clocks are suspended.
    public sealed class TimeStopController : MonoBehaviour
    {
        public ParticleSystem dust;
        public TVController receiver;
        public bool Active { get; private set; }

        static readonly int Stillness = Shader.PropertyToID("_TLMStillness");
        bool resumeDust;
        float weight;

        public void Freeze()
        {
            Active = true;
            receiver.Pause(true);
            resumeDust = dust && dust.isPlaying;
            if (resumeDust) dust.Pause();
            weight = .73f;
            Shader.SetGlobalFloat(Stillness,weight);
        }

        public void Release()
        {
            Active = false;
            if (resumeDust && dust) dust.Play();
            receiver.Pause(false);
        }

        public void Step(float dt)
        {
            float target = Active ? 1 : 0;
            if (weight == target) return;
            weight = Mathf.MoveTowards(weight,target,dt*(Active ? 3f : 2.4f));
            Shader.SetGlobalFloat(Stillness,weight);
        }

        void OnDisable()
        {
            if (weight != 0) Shader.SetGlobalFloat(Stillness,0);
        }
    }
}
