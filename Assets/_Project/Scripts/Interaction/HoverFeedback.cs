using UnityEngine;

namespace LastMinute
{
    public sealed class HoverFeedback : MonoBehaviour
    {
        public Renderer[] surfaces;
        [Range(.05f,1f)] public float strength = 1;
        static readonly int Highlight = Shader.PropertyToID("_Highlight");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        float value, lastPrompt;
        public float Prompt { get; set; }

        public void Step(bool hover, float dt)
        {
            float next = Mathf.MoveTowards(value, hover ? strength : 0f, dt * 9f);
            if (next == value && Prompt == lastPrompt) return;
            lastPrompt = Prompt;
            value = next;
            block ??= new MaterialPropertyBlock();
            block.SetFloat(Highlight, value + Prompt * .44f);
            block.SetColor(Emission, new Color(.18f, .099f, .027f) * value +
                new Color(.97f,.71f,.018f) * Prompt);
            foreach (Renderer surface in surfaces)
            {
                if (surface != null) surface.SetPropertyBlock(value <= 0f && Prompt <= 0f ? null : block);
            }
        }
    }
}
