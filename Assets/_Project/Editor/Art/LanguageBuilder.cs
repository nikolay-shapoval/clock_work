using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        static void Translate(TMP_Text text, float maxWidth)
        {
            if (!WorkshopLanguage.HasTranslation(text.text)) return;
            var line = text.gameObject.AddComponent<TranslatedText>();
            line.label = text;
            line.english = text.text;
            line.originalSize = text.fontSize;
            line.limit = maxWidth;
        }

        LanguageSelector Languages(Transform parent)
        {
            var area = Rect(parent,"Language",130,46,-116,-66);
            area.anchorMin = area.anchorMax = Vector2.one;
            ImageOf(area,"140F0CDD");
            var choice = area.gameObject.AddComponent<LanguageSelector>();
            var left = Rect(area,"RU",60,46,-30,0);
            var right = Rect(area,"EN",60,46,30,0);
            choice.russian = LanguageButton(left);
            choice.english = LanguageButton(right);
            choice.ruText = Text(left,"Russian","RU",sans,21,0,1,"FFE7BC",4,58);
            choice.enText = Text(right,"English","EN",sans,21,0,1,"FFE7BC",4,58);
            ImageOf(Rect(area,"Divider",1,17,0,0),"C8A77666");
            choice.underline = Rect(area,"Selected language",27,1.7f,0,-15);
            ImageOf(choice.underline,"E7BE78");
            return choice;
        }

        static Button LanguageButton(RectTransform rect)
        {
            var plate = ImageOf(rect,"FFFFFF");
            plate.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            var colours = button.colors;
            colours.normalColor = colours.selectedColor = Color.clear;
            colours.highlightedColor = Colour("E7BB662D");
            colours.pressedColor = Colour("E7BB6655");
            button.colors = colours;
            return button;
        }
    }
}
