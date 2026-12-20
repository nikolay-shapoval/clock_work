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
        Sprite slideRight, slideLeft, steadyScale, needle, beat, socket, tapIcon;
        Image sliderNeedle;
        Image tap;
        Vector3 dialScale;
        bool catchCursor;
        RectTransform sliderSettle;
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
                socket = GestureGraphics.BeatMarker(false);
                beat = GestureGraphics.BeatMarker(true);
                sliderNeedle = Marker(cursor.transform,"Calibration needle",needle);
                sliderNeedle.rectTransform.sizeDelta = Vector2.one*6.8f;
                sliderNeedle.gameObject.SetActive(false);
                sliderSettle = (RectTransform)new GameObject("Calibration settling",typeof(RectTransform)).transform;
                sliderSettle.SetParent(cursor.transform,false);
                sliderSettle.anchorMin = Vector2.zero;
                sliderSettle.anchorMax = Vector2.one;
                sliderSettle.sizeDelta = Vector2.zero;
                for (int i=0;i<beatMarks.Length;i++)
                {
                    var mark = beatMarks[i] = Marker(sliderSettle,"Beat " + (i+1),socket);
                    var rect = mark.rectTransform;
                    rect.sizeDelta = Vector2.one*4;
                    rect.anchorMin = rect.anchorMax = new Vector2(.5f+GestureGraphics.BeatPosition(i),.5f);
                    rect.anchoredPosition = Vector2.zero;
                }
                sliderSettle.gameObject.SetActive(false);
                dialScale = dial.transform.localScale;
                tapIcon = GestureGraphics.Tap();
                tap = Marker(dial.transform,"Tap watch",tapIcon);
                tap.gameObject.SetActive(false);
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
            foreach (var sprite in new[] { slideRight, slideLeft, steadyScale, needle, beat, socket, tapIcon })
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
            if (catchCursor && icon == PointerIcon.Valid)
            {
                cursor.sprite = tapIcon;
                cursor.color = Color.white;
                mouse += new Vector2(7,-20)*(cursor.rectTransform.rect.width/64f*canvas.scaleFactor);
            }
            if (sliderNeedle.gameObject.activeSelf != sliding) sliderNeedle.gameObject.SetActive(sliding);
            bool settling = sliding && balance.InTune;
            if (sliderSettle.gameObject.activeSelf != settling) sliderSettle.gameObject.SetActive(settling);
            if (sliding)
            {
                sliderNeedle.rectTransform.anchoredPosition = Vector2.right*
                    (cursor.rectTransform.rect.width*GestureGraphics.SlidePosition(balance.Offset));
                sliderNeedle.color = balance.InTune ? mint : cream;
                sliderNeedle.rectTransform.localScale = Vector3.one*(settling ? 1 + .10f*DrawBeats(balance) : 1);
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
                mark.sprite = i < strikes ? beat : socket;
                mark.color = i < strikes ? mint : cream;
                mark.rectTransform.localScale = Vector3.one*(struck ? 1 + pulse*.18f : 1);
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

        public void CatchGuide(Vector2 centre, float radius, float remaining, bool aimed)
        {
            float scale = Mathf.Clamp(radius/(70*Mathf.Max(.1f,canvas.scaleFactor)),.8f,3.8f);
            dial.transform.localScale = dialScale*scale;
            TurnGuide(centre,remaining,true,null,false);
            arc.color = aimed ? mint : cream;
            catchCursor = aimed;
            // Inside the existing click target. On approach the real cursor
            // takes over, so the watch never shows two pointing hands.
            if (tap.gameObject.activeSelf == aimed) tap.gameObject.SetActive(!aimed);
            tap.rectTransform.sizeDelta = Vector2.one*(42/scale);
            tap.rectTransform.anchoredPosition = new Vector2(24,-46);
        }

        public void EndCatchGuide()
        {
            catchCursor = false;
            tap.gameObject.SetActive(false);
            dial.transform.localScale = dialScale;
            HideGuide();
        }

        public void AvoidCameraButton(bool visible)
        {
            ((RectTransform)prompt.transform).anchoredPosition = new Vector2(0,
                (compact ? 82 : 56)+(visible ? 34 : 0));
        }
    }
}
