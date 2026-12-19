using UnityEngine;

namespace LastMinute
{
    // An optional one-shot gesture, independent of the order and repair timer.
    public sealed class AshtrayController : MonoBehaviour
    {
        public Interactable target;
        public Transform stub;
        public Renderer ember, smoke;
        public GameObject ashes;
        [System.NonSerialized] public AudioManager sound;
        public bool Out { get; private set; }

        MaterialPropertyBlock block;
        static readonly int Heat = Shader.PropertyToID("_EmissionColor");
        static readonly int Age = Shader.PropertyToID("_Age");
        static readonly int Dissolve = Shader.PropertyToID("_Dissolve");
        float age, pressed;
        Vector3 start;
        Quaternion rest;

        public void Extinguish()
        {
            if (Out) return;
            Out = true;
            if (sound) sound.At(VisitSound.Extinguish,stub.position,.81f);
            start = stub.localPosition;
            rest = stub.localRotation;
            target.contact.enabled = false;
        }

        public void Step(float dt)
        {
            if (pressed >= 1.65f) return;
            block ??= new MaterialPropertyBlock();
            age += dt;
            if (Out)
            {
                pressed += dt;
                // Pin the burning end into the ash, twist, then let the paper fall.
                float push = Mathf.SmoothStep(0,1,pressed/.19f);
                float settle = Mathf.SmoothStep(0,1,(pressed-.32f)/.31f);
                float grind = Mathf.Sin(pressed*32) * push * (1-settle);
                stub.localPosition = Vector3.Lerp(start,new Vector3(-.055f,.13f,.051f),push)
                    + new Vector3(.039f*grind,.051f*settle,0);
                stub.localRotation = Quaternion.Slerp(rest,
                    Quaternion.Euler(0,-38 + grind*18,0) * Quaternion.Euler(34 + settle*54,0,0),push);
                stub.localScale = new Vector3(1,1-.16f*push,1);
                if (pressed > .19f && !ashes.activeSelf)
                {
                    ashes.SetActive(true);
                    ember.enabled = false;
                }
            }

            if (ember.enabled)
            {
                float glow = .85f + .18f*Mathf.Sin(age*4.2f) + .09f*Mathf.Sin(age*9.1f);
                block.Clear();
                block.SetColor(Heat, new Color(2.4f,.235f,.008f) * glow * (1-pressed/.20f));
                ember.SetPropertyBlock(block);
                block.Clear();
            }
            block.SetFloat(Age,age);
            block.SetFloat(Dissolve,Mathf.Clamp01((pressed-.16f)/1.49f));
            smoke.SetPropertyBlock(block);
            if (pressed >= 1.65f) smoke.enabled = false;
        }
    }
}
