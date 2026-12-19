using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastMinute
{
    public sealed class WorkshopUI : MonoBehaviour
    {
        public CanvasGroup veil, opening, pause, end, title;
        public GameObject hints;
        public Button resume, restart, back, playAgain, begin, credits, closeCredits;
        public Slider volume, sensitivity;
        public TextMeshProUGUI duration;
        public GameObject creditPanel, results;
        public LanguageSelector language;
        RectTransform sliderFocus;
        string time;
        int served, revenue;

        void OnEnable() => WorkshopLanguage.Changed += Refresh;
        void OnDisable() => WorkshopLanguage.Changed -= Refresh;

        public void Initialize(GameManager game, float volumeValue, float sensitivityValue)
        {
            resume.onClick.AddListener(game.Resume);
            restart.onClick.AddListener(game.Restart);
            playAgain.onClick.AddListener(game.Restart);
            back.onClick.AddListener(game.ReturnToTitle);
            begin.onClick.AddListener(game.Begin);
            volume.SetValueWithoutNotify(volumeValue);
            sensitivity.SetValueWithoutNotify(sensitivityValue);
            volume.onValueChanged.AddListener(game.SetVolume);
            sensitivity.onValueChanged.AddListener(game.SetSensitivity);
            credits.onClick.AddListener(() => ShowCredits(true));
            closeCredits.onClick.AddListener(() => ShowCredits(false));
            ShowCredits(false);
            opening.alpha = end.alpha = 0;
        }

        void ShowCredits(bool show)
        {
            results.SetActive(!show);
            creditPanel.SetActive(show);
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
