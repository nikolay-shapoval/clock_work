using TMPro;
using UnityEngine;

namespace LastMinute
{
    /// <summary>Generated binding for an inscription, dial label or menu caption.
    /// Hidden parts update on activation, including the inside of the hinged lid.</summary>
    public sealed class TranslatedText : MonoBehaviour
    {
        public TMP_Text label;
        [TextArea] public string english;
        public float originalSize, limit;

        void OnEnable()
        {
            WorkshopLanguage.Changed += Apply;
            Apply();
        }

        void OnDisable() => WorkshopLanguage.Changed -= Apply;

        void Apply()
        {
            label.text = WorkshopLanguage.Translate(english);
            label.fontSize = originalSize;
            if (!WorkshopLanguage.Russian || limit <= 0) return;
            float width = label.preferredWidth;
            if (width > limit) label.fontSize = originalSize * limit / width;
        }
    }
}
