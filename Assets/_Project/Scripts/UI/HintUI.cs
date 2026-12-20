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
        float messageWidth, slideLift;
        Sprite slideRight, slideLeft, steadyScale, needle;
        Image sliderNeedle, sliderSettle;
        readonly Image[] beatMarks = new Image[CalibrationController.RequiredBeats];
        public bool ShowingSlide => sliderNeedle && sliderNeedle.gameObject.activeSelf;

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
            if (!sliderNeedle)
            {
                slideRight = GestureGraphics.Slide(1);
                slideLeft = GestureGraphics.Slide(-1);
                steadyScale = GestureGraphics.Slide(0);
                needle = GestureGraphics.SlideMarker();
                sliderNeedle = Marker(cursor.transform,"Calibration needle",needle);
                sliderNeedle.rectTransform.sizeDelta = Vector2.one*8;
                sliderNeedle.gameObject.SetActive(false);
                sliderSettle = Marker(cursor.transform,"Calibration settling",null);
                sliderSettle.rectTransform.anchoredPosition = Vector2.down*6.6f;
                sliderSettle.rectTransform.sizeDelta = new Vector2(6f*beatMarks.Length,1);
                sliderSettle.color = new Color(.15f,.08f,.025f,.92f);
                for (int i=0;i<beatMarks.Length;i++)
                {
                    var mark = beatMarks[i] = Marker(sliderSettle.transform,"Beat " + (i+1),needle);
                    mark.rectTransform.sizeDelta = Vector2.one*5.5f;
                    mark.rectTransform.anchoredPosition = Vector2.right*(i-(beatMarks.Length-1)*.5f)*6;
                }
                sliderSettle.gameObject.SetActive(false);
            }
            WorkshopLanguage.Changed += Refresh;
            Refresh();
        }

        static Image Marker(Transform parent, string name, Sprite sprite)
        {
            var image = new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false);
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        void OnDisable() => WorkshopLanguage.Changed -= Refresh;

        void OnDestroy()
        {
            foreach (var sprite in new[] { slideRight, slideLeft, steadyScale, needle })
            {
                if (!sprite) continue;
                Destroy(sprite.texture);
                Destroy(sprite);
            }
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
            if (sliderNeedle) sliderNeedle.gameObject.SetActive(false);
            if (sliderSettle) sliderSettle.gameObject.SetActive(false);
            turnPlate.gameObject.SetActive(false);
        }

        public void DrawPointer(Vector2 mouse, PointerIcon icon, string text, float dt, float clearance,
            Rect face, CalibrationController balance = null, bool touch = false, bool adjusting = false)
        {
            remaining = Mathf.Max(0, remaining - dt);
            prompt.alpha = Mathf.MoveTowards(prompt.alpha, Mathf.Clamp01(remaining * 2.5f), dt * 5);
            pointer.alpha = 1;
            cursor.sprite = icon == PointerIcon.Slide ? Direction(balance) : cursors[(int)icon];
            cursor.color = icon == PointerIcon.Slide ? Color.white :
                icon == PointerIcon.Valid ? mint : icon == PointerIcon.Invalid ? red : cream;
            bool sliding = icon == PointerIcon.Slide && balance != null;
            cursor.rectTransform.localScale = Vector3.one*(icon == PointerIcon.Slide ? 3.25f : 1);
            if (sliderNeedle.gameObject.activeSelf != sliding) sliderNeedle.gameObject.SetActive(sliding);
            bool settling = sliding && balance.InTune;
            if (sliderSettle.gameObject.activeSelf != settling) sliderSettle.gameObject.SetActive(settling);
            if (sliding)
            {
                sliderNeedle.rectTransform.anchoredPosition = Vector2.right*
                    (cursor.rectTransform.rect.width*GestureGraphics.SlidePosition(balance.Offset));
                sliderNeedle.color = balance.InTune ? mint : red;
                sliderNeedle.rectTransform.localScale = Vector3.one*(settling ? 1 + .26f*DrawBeats(balance) : 1);
                // Clear the handle once the tip is engaged. Hover still points
                // at the exact screw, and the touch indicator clears the finger.
                slideLift = Mathf.MoveTowards(slideLift,adjusting || settling ? 44 : 0,dt*480);
                mouse.y += (touch ? 62 : slideLift)*canvas.scaleFactor;
                float margin = cursor.rectTransform.rect.width*1.65f*canvas.scaleFactor*pointer.transform.localScale.x;
                mouse.x = Mathf.Clamp(mouse.x,margin,Mathf.Max(margin,Screen.width-margin));
                float height = margin*.44f;
                mouse.y = Mathf.Clamp(mouse.y,height,Mathf.Max(height,Screen.height-height));
            }
            else slideLift = 0;
            pointer.transform.position = mouse;
            // Object affordances are conveyed through the cursor and world highlights.
            // Keep the subtitle banner exclusively for visitor dialogue.
            tooltip.alpha = 0;
        }

        Sprite Direction(CalibrationController balance) =>
            balance == null || balance.InTune ? steadyScale : balance.Offset < 0 ? slideRight : slideLeft;

        float DrawBeats(CalibrationController balance)
        {
            int strikes = balance.SettledBeats;
            float pulse = CalibrationUI.BeatPulse(balance);
            for (int i=0;i<beatMarks.Length;i++)
            {
                var mark = beatMarks[i];
                bool struck = i == strikes-1 || balance.Locked;
                mark.color = i < strikes ? mint : new Color(.62f,.47f,.29f);
                mark.rectTransform.localScale = Vector3.one*(struck ? 1 + pulse*.38f : 1);
            }
            return pulse;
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

        public void AvoidCameraButton(bool visible)
        {
            ((RectTransform)prompt.transform).anchoredPosition = new Vector2(0,
                (compact ? 82 : 56)+(visible ? 34 : 0));
        }
    }
}
