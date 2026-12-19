using UnityEngine;

namespace LastMinute
{
    public sealed class DeskLampController : MonoBehaviour
    {
        public Transform rocker;
        public Renderer bulb;
        public bool Power { get; private set; } = true;
        public float Level { get; private set; } = 1;
        AudioManager sound;
        Light readingLight;
        MaterialPropertyBlock block;
        Color warm, emission;
        float intensity, wait, flicker;
        static readonly int Dim = Shader.PropertyToID("_TLMDeskLampDim");
        static readonly int Base = Shader.PropertyToID("_BaseColor");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        public void Initialize(AudioManager bank)
        {
            sound = bank;
            var lightObject = GameObject.Find("Reading light");
            if (lightObject) readingLight = lightObject.GetComponent<Light>();
            if (readingLight) intensity = readingLight.intensity*1.65f;
            block = new MaterialPropertyBlock();
            warm = bulb.sharedMaterial.GetColor(Base);
            emission = bulb.sharedMaterial.GetColor(Emission);
            wait = Random.Range(12f,28f);
            Apply(1);
        }

        public void Toggle()
        {
            Power = !Power;
            flicker = 0;
            wait = Random.Range(12f,28f);
            sound.At(VisitSound.Lamp,rocker.position,.82f,Power ? 1 : .9f);
        }

        public void Step(float dt)
        {
            rocker.localRotation = Quaternion.Slerp(rocker.localRotation,
                Quaternion.Euler(0,0,Power ? 11 : -11),1-Mathf.Exp(-25*dt));
            float target = Power ? 1 : 0;
            if (Power)
            {
                if (flicker <= 0)
                {
                    wait -= dt;
                    if (wait <= 0)
                    {
                        sound.At(VisitSound.Flicker,rocker.position,.36f);
                        flicker = Random.Range(.23f,.42f);
                        wait = Random.Range(16f,38f);
                    }
                }
                if (flicker > 0)
                {
                    flicker = Mathf.Max(0,flicker-dt);
                    if (flicker > 0) target = Mathf.Sin(flicker*85) > .25f ? .18f : .91f;
                }
            }

            // A single continuous light level keeps the rendered geometry and
            // all of its reflections in the same frame throughout a switch.
            float next = Mathf.MoveTowards(Level,target,dt*(flicker > 0 ? 32 : 6));
            if (next != Level) Apply(next);
        }

        void Apply(float level)
        {
            Level = level;
            Shader.SetGlobalFloat(Dim,1-level);
            if (readingLight) readingLight.intensity = intensity*level;
            block.SetColor(Base,Color.Lerp(new Color(.37f,.33f,.27f),warm,level));
            block.SetColor(Emission,emission*level);
            bulb.SetPropertyBlock(block);
        }

        void OnDestroy() => Shader.SetGlobalFloat(Dim,0);
    }
}
