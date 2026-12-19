using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastMinute
{
    public sealed class WorkshopUI : MonoBehaviour
    {
        public CanvasGroup veil, opening, pause, end, title;
        public GameObject hints;
        public Button resume, restart, about, playAgain, begin, credits, closeCredits;
        public Slider volume, sensitivity;
        public TextMeshProUGUI duration;
        public GameObject creditPanel, results;
        public Button[] ContactLinks { get; private set; }
        public LanguageSelector language;
        RectTransform sliderFocus;
        AudioManager sound;
        bool paused;
        float nextTick;
        public bool ShowingCredits => creditPanel.activeInHierarchy;
        string time;
        int served, revenue;

        void OnEnable() => WorkshopLanguage.Changed += Refresh;
        void OnDisable() => WorkshopLanguage.Changed -= Refresh;

        public void Initialize(GameManager game, float volumeValue, float sensitivityValue)
        {
            sound = game.opening.sound;
            CreateContactLinks();
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                if (button != resume) button.onClick.AddListener(Click);
                button.gameObject.AddComponent<MenuFocusSound>().ui = this;
            }
            resume.onClick.AddListener(game.Resume);
            restart.onClick.AddListener(game.Restart);
            playAgain.onClick.AddListener(game.Restart);
            about.onClick.AddListener(() => ShowCredits(true));
            begin.onClick.AddListener(game.Begin);
            volume.SetValueWithoutNotify(volumeValue);
            sensitivity.SetValueWithoutNotify(sensitivityValue);
            volume.onValueChanged.AddListener(game.SetVolume);
            sensitivity.onValueChanged.AddListener(game.SetSensitivity);
            volume.onValueChanged.AddListener(SettingTick);
            sensitivity.onValueChanged.AddListener(SettingTick);
            credits.onClick.AddListener(() => ShowCredits(true));
            closeCredits.onClick.AddListener(() => ShowCredits(false));
            opening.alpha = end.alpha = 0;
        }

        void Click()
        {
            nextTick = Time.unscaledTime+.14f;
            sound.Menu(VisitSound.Plastic,.72f);
        }

        public void FocusTick()
        {
            if (Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime+.085f;
            sound.Menu(VisitSound.Tick,.41f,1.08f);
        }

        void SettingTick(float value)
        {
            if (Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime+.085f;
            sound.Menu(VisitSound.Dial,.67f,Mathf.Lerp(.86f,1.18f,Mathf.Clamp01(value)));
        }

        void ShowCredits(bool show)
        {
            FocusSetting(null);
            if (paused)
            {
                pause.gameObject.SetActive(!show);
                end.alpha = show ? 1 : 0;
                end.gameObject.SetActive(show);
            }
            results.SetActive(!show);
            creditPanel.SetActive(show);
            (show ? closeCredits : paused ? about : credits).Select();
        }

        void CreateContactLinks()
        {
            var line = creditPanel.transform.Find("Line two").GetComponent<TMP_Text>();
            var font = line.font;
            var summary = Instantiate(line,creditPanel.transform);
            summary.name = "Workshop setting";
            summary.rectTransform.anchoredPosition = new Vector2(0,170);
            var caption = summary.GetComponent<TranslatedText>();
            caption.english = "19 December 2003  ·  A shift in a watch repair shop";
            caption.originalSize = 20;
            creditPanel.transform.Find("Title").GetComponent<RectTransform>().anchoredPosition = new Vector2(0,224);
            ContactLinks = new[]
            {
                Contact("linkedin.com/in/nickolay-shapoval-60a272b2/",
                    "https://www.linkedin.com/in/nickolay-shapoval-60a272b2/",-34,font),
                Contact("Telegram  @nickolashapoval","https://t.me/nickolashapoval",-79,font),
                Contact("duh-jent@throughdecay.com","mailto:duh-jent@throughdecay.com",-124,font)
            };
        }

        Button Contact(string caption,string url,float y,TMP_FontAsset font)
        {
            var link = new GameObject(caption,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));
            var area = (RectTransform)link.transform;
            area.SetParent(creditPanel.transform,false);
            area.sizeDelta = new Vector2(620,43);
            area.anchoredPosition = new Vector2(0,y);
            var background = link.GetComponent<Image>();
            var button = link.GetComponent<Button>();
            button.targetGraphic = background;
            var colours = button.colors;
            colours.normalColor = new Color(1,.73f,.33f,0);
            colours.highlightedColor = new Color(1,.73f,.33f,.14f);
            colours.pressedColor = new Color(1,.73f,.33f,.25f);
            colours.selectedColor = colours.highlightedColor;
            button.colors = colours;

            var text = new GameObject("Address",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            var rect = text.rectTransform;
            rect.SetParent(area,false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12,0);
            rect.offsetMax = new Vector2(-12,0);
            text.text = caption;
            text.font = font;
            text.fontSize = 21;
            text.color = new Color(.93f,.77f,.48f);
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = FontStyles.Underline;
            text.raycastTarget = false;
            button.onClick.AddListener(() => Application.OpenURL(url));
            return button;
        }

        // A 14-pixel slider thumb alone barely changes colour when selected.
        // Frame the entire row when navigating without a mouse.
        public void FocusSetting(Selectable current)
        {
            if (!(current is Slider))
            {
                if (sliderFocus && sliderFocus.gameObject.activeSelf) sliderFocus.gameObject.SetActive(false);
                return;
            }
            if (!sliderFocus)
            {
                var frame = new GameObject("Selected setting",typeof(RectTransform),typeof(CanvasRenderer),typeof(AtelierGraphic));
                var border = frame.GetComponent<AtelierGraphic>();
                border.motif = AtelierGraphic.Motif.Panel;
                border.color = new Color(.93f,.73f,.39f,.55f);
                border.raycastTarget = false;
                sliderFocus = border.rectTransform;
                sliderFocus.sizeDelta = new Vector2(482,42);
            }
            if (sliderFocus.parent != current.transform.parent)
            {
                sliderFocus.SetParent(current.transform.parent,false);
                sliderFocus.anchoredPosition = new Vector2(-24,0);
                sliderFocus.SetAsFirstSibling();
            }
            if (!sliderFocus.gameObject.activeSelf) sliderFocus.gameObject.SetActive(true);
        }

        public void Display(Session mode)
        {
            FocusSetting(null);
            paused = mode == Session.Paused;
            creditPanel.SetActive(false);
            results.SetActive(true);
            language.Show(mode == Session.Title || mode == Session.Paused || mode == Session.Finished);
            pause.gameObject.SetActive(mode == Session.Paused);
            end.gameObject.SetActive(mode == Session.Finished);
            title.gameObject.SetActive(mode == Session.Title);
            opening.gameObject.SetActive(mode == Session.Arrival);
            hints.SetActive(mode == Session.Playing || mode == Session.Arrival);
            // Arrival owns its initial fade. Resuming at the window must not cover the scene.
            if (mode != Session.Ending && mode != Session.Arrival)
                Darken(mode == Session.Finished || mode == Session.Reloading ? 1 : 0);
        }

        public void Darken(float amount) => veil.alpha = amount;

        public void SetTime(RepairStatistics statistics)
        {
            time = statistics.Duration;
            Refresh();
        }

        public void SetShift(int orders, int total, float seconds)
        {
            served = orders;
            revenue = total;
            time = $"{(int)seconds / 60:00}:{(int)seconds % 60:00}";
            Refresh();
        }

        void Refresh()
        {
            if (served > 0)
            {
                duration.fontSize = 23;
                duration.text = WorkshopLanguage.Russian ?
                    $"Выдано {served}     ·     {revenue} руб.     ·     {time}" :
                    $"Collected {served}     ·     {revenue} RUB     ·     {time}";
            }
            else if (time != null) duration.text = WorkshopLanguage.Translate("REPAIR TIME") + "     " + time;
        }
    }
}
