using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastMinute
{
    public sealed class HintUI : MonoBehaviour
    {
        public Canvas canvas;
        public CanvasGroup prompt, tooltip, pointer, dial;
        public TextMeshProUGUI hint, caption, turnLabel;
        public Image cursor, arc;
        public RectTransform wash, turnPlate;
        public Sprite[] cursors;
        public Color cream = new Color(1,.94f,.74f);
        public Color mint = new Color(.68f,1,.78f);
        public Color red = new Color(1,.59f,.42f);
        float remaining;
        string dialogue;
        Line local;
        bool compact;
        float messageWidth;
        Sprite slide;

        public void Layout(float width, bool narrow)
        {
            compact = narrow;
            messageWidth = Mathf.Min(width-76,1360);
            var anchor = (RectTransform)prompt.transform;
            anchor.anchorMin = anchor.anchorMax = new Vector2(.5f,0);
            anchor.anchoredPosition = new Vector2(0,compact ? 82 : 56);
            hint.textWrappingMode = narrow ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            hint.rectTransform.sizeDelta = new Vector2(messageWidth,compact ? 132 : 48);
            SetMessage();
        }

        void OnEnable()
        {
            if (!slide) slide = GestureGraphics.Slide();
            WorkshopLanguage.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => WorkshopLanguage.Changed -= Refresh;

        void OnDestroy()
        {
            if (!slide) return;
            Destroy(slide.texture);
            Destroy(slide);
        }

        void Refresh()
        {
            SetMessage();
        }

        void SetMessage()
        {
            hint.text = local.Empty ? WorkshopLanguage.Translate(dialogue) : local.Text;
            hint.fontSize = compact ? 31 : 28;
            float available = messageWidth > 0 ? messageWidth : 1360;
            if (!compact && hint.preferredWidth > available) hint.fontSize *= available / hint.preferredWidth;
            wash.sizeDelta = new Vector2(Mathf.Min(available,hint.preferredWidth) + 175,
                Mathf.Max(51,hint.preferredHeight + 20));
        }

        public void Speak(string message, float seconds = 4f)
        {
            local = default;
            dialogue = message;
            SetMessage();
            remaining = seconds;
        }

        public void Speak(Line line, float seconds = 4f)
        {
            local = line;
            dialogue = null;
            SetMessage();
            remaining = seconds;
        }

        public void Clear()
        {
            remaining = 0;
            local = default;
            dialogue = null;
            hint.text = caption.text = "";
            prompt.alpha = tooltip.alpha = dial.alpha = pointer.alpha = 0;
            turnPlate.gameObject.SetActive(false);
        }

        public void DrawPointer(Vector2 mouse, PointerIcon icon, string text, float dt, float clearance, Rect face)
        {
            remaining = Mathf.Max(0, remaining - dt);
            prompt.alpha = Mathf.MoveTowards(prompt.alpha, Mathf.Clamp01(remaining * 2.5f), dt * 5);
            pointer.alpha = 1;
            cursor.sprite = icon == PointerIcon.Slide ? slide : cursors[(int)icon];
            cursor.color = icon == PointerIcon.Slide ? Color.white :
                icon == PointerIcon.Valid ? mint : icon == PointerIcon.Invalid ? red : cream;
            cursor.rectTransform.localScale = Vector3.one*(icon == PointerIcon.Slide ? 2.55f : 1);
            pointer.transform.position = mouse;
            // Object affordances are conveyed through the cursor and world highlights.
            // Keep the subtitle banner exclusively for visitor dialogue.
            tooltip.alpha = 0;
        }

        public void TurnGuide(Vector2 position, float fraction, bool clockwise, string text, bool warning)
        {
            dial.transform.position = position;
            dial.alpha = 1;
            arc.fillClockwise = clockwise;
            arc.fillAmount = fraction;
            arc.color = warning ? red : fraction > .995f ? mint : cream;
            turnPlate.gameObject.SetActive(false);
        }

        public void HideGuide() => dial.alpha = 0;
    }
}
