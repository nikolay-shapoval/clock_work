using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastMinute
{
    /// <summary>Available at the bench and on every menu. During precision work
    /// the language controls stay in the pause menu, clear of the instruments.</summary>
    public sealed class LanguageSelector : MonoBehaviour
    {
        public Button russian, english;
        public TextMeshProUGUI ruText, enText;
        public RectTransform underline;

        void Awake()
        {
            russian.onClick.AddListener(() => WorkshopLanguage.Select(Language.Russian));
            english.onClick.AddListener(() => WorkshopLanguage.Select(Language.English));
        }

        void OnEnable()
        {
            WorkshopLanguage.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => WorkshopLanguage.Changed -= Refresh;

        void Refresh()
        {
            bool ru = WorkshopLanguage.Russian;
            var active = new Color(1, .905f, .671f);
            var inactive = new Color(.73f, .665f, .58f);
            ruText.color = ru ? active : inactive;
            enText.color = ru ? inactive : active;
            underline.anchoredPosition = new Vector2(ru ? -30 : 30, -15);
        }

        public void Show(bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        }

        public bool Contains(Vector2 pointer) => gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, pointer);
    }
}
