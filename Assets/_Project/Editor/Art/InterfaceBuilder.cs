using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Motif = LastMinute.AtelierGraphic.Motif;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        static RectTransform Rect(Transform parent, string name, float w, float h, float x, float y)
        {
            var rt = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent,false);
            rt.sizeDelta = new Vector2(w,h);
            rt.anchoredPosition = new Vector2(x,y);
            return rt;
        }

        static RectTransform Stretch(Transform parent, string name)
        {
            var rt = Rect(parent,name,0,0,0,0);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            return rt;
        }

        static Image ImageOf(Transform rt, string tint)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Colour(tint);
            img.raycastTarget = false;
            return img;
        }

        static CanvasGroup Shade(Transform parent, string name, string colour)
        {
            var t = Stretch(parent,name);
            ImageOf(t,colour);
            return t.gameObject.AddComponent<CanvasGroup>();
        }

        TextMeshProUGUI Text(Transform parent, string name, string content, TMP_FontAsset font,
            float size, float x, float y, string colour = "FFE9BE", float spacing = 0, float width = 1100)
        {
            var t = Rect(parent,name,width,size*1.7f,x,y).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.fontSize = size;
            t.color = Colour(colour);
            t.characterSpacing = spacing;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.text = content;
            Translate(t, Mathf.Min(width, 955));
            return t;
        }

        static AtelierGraphic Accent(RectTransform area, Motif motif, string tint)
        {
            var drawing = area.gameObject.AddComponent<AtelierGraphic>();
            drawing.raycastTarget = false;
            drawing.color = Colour(tint);
            drawing.motif = motif;
            drawing.SetVerticesDirty();
            return drawing;
        }

        static void Ornament(Transform parent, float watchHeight, float separator)
        {
            Accent(Stretch(parent,"Lamplight"),Motif.Vignette,"7D592E47");
            var border = Stretch(parent,"Gilt border");
            border.sizeDelta = new Vector2(-60,-60);
            Accent(border,Motif.Frame,"D4A86198");
            if (watchHeight != 0)
                Accent(Rect(parent,"Seal",130,130,0,watchHeight),Motif.Seal,"E1B873");
            Accent(Rect(parent,"Fleuron",378,12,0,separator),Motif.Divider,"DCAF6D");
        }

        Button MenuButton(Transform panel, string name, float y)
        {
            var rt = Rect(panel, name, 308, 50, 0,y);
            var bg = Accent(rt,Motif.Panel,"FFFFFF");
            bg.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            var colours = b.colors;
            colours.normalColor = Colour("C898535E");
            colours.highlightedColor = Colour("F5C77DD7");
            colours.pressedColor = Colour("FFE6A8F5");
            colours.selectedColor = colours.highlightedColor;
            b.colors = colours;
            Text(rt,"Caption",name,roman,27,0,1,"F8E7C5",1,253);
            return b;
        }

        Slider Setting(Transform p, string name, float y, float low, float high)
        {
            var rt = Rect(p,name,358,38,0,y);
            Text(rt,name,name,sans,17,-144,1,"E2C794",3,164);
            var rail = Rect(rt,"Rail",211,32,66,0);
            var hit = ImageOf(rail,"00000000");
            hit.raycastTarget = true;
            ImageOf(Rect(rail,"Track",211,3,0,0),"90704B");
            var slot = Rect(rail,"Travel",211,0,0,0);
            var knob = Rect(slot,"Knob",14,14,0,0);
            knob.localRotation = Quaternion.Euler(0,0,45);
            var fill = ImageOf(knob,"FFDB91");
            fill.raycastTarget = true;
            var slider = rail.gameObject.AddComponent<Slider>();
            slider.targetGraphic = fill;
            slider.minValue = low;
            slider.maxValue = high;
            slider.handleRect = knob;
            return slider;
        }

        WorkshopUI MakeInterface()
        {
            var root = Rect(null,"Workshop Interface",0,0,0,0);
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900);
            scaler.matchWidthOrHeight = 1;
            root.gameObject.AddComponent<GraphicRaycaster>();
            var menu = root.gameObject.AddComponent<WorkshopUI>();
            var input = Group(null,"Interface input");
            input.gameObject.AddComponent<EventSystem>();
            input.gameObject.AddComponent<InputSystemUIInputModule>();

            var guide = Stretch(root, "Interaction");
            menu.hints = guide.gameObject;
            var hud = guide.gameObject.AddComponent<HintUI>();
            hud.canvas = canvas;
            hud.prompt = Rect(guide,"Instruction",1,1,0,-394).gameObject.AddComponent<CanvasGroup>();
            hud.wash = Rect(hud.prompt.transform,"Wash",500,51,0,0);
            Accent(hud.wash,Motif.Wash,"120E0CD6");
            hud.hint = Text(hud.prompt.transform,"Hint","",roman,28,0,1,"FFEDCA");
            hud.tooltip = Rect(guide,"Hover",310,38,0,0).gameObject.AddComponent<CanvasGroup>();
            ImageOf(hud.tooltip.transform,"120E0CEB");
            var hem = Stretch(hud.tooltip.transform,"Gold hairline");
            hem.anchorMax = Vector2.right;
            hem.sizeDelta = new Vector2(0,1);
            ImageOf(hem,"EDBE766E");
            hud.caption = Text(hud.tooltip.transform,"Label","",sans,21,0,1,"FFEDCA");
            hud.pointer = Rect(guide,"Pointer",42,42,0,0).gameObject.AddComponent<CanvasGroup>();
            hud.cursor = ImageOf(hud.pointer.transform,"FFFFFF");
            hud.cursors = new Sprite[Enum.GetValues(typeof(PointerIcon)).Length];
            for (int i = 0; i < hud.cursors.Length; ++i) hud.cursors[i] = PointerSprite(i);
            hud.dial = Rect(guide,"Turn progress",146,146,0,0).gameObject.AddComponent<CanvasGroup>();
            var ring = PointerSprite(8);
            ImageOf(Stretch(hud.dial.transform,"Guide"),"100B08B8").sprite = ring;
            hud.arc = ImageOf(Stretch(hud.dial.transform,"Progress"),"FFE4A1");
            hud.arc.sprite = ring;
            hud.arc.type = Image.Type.Filled;
            hud.arc.fillMethod = Image.FillMethod.Radial360;
            hud.arc.fillOrigin = (int)Image.Origin360.Top;
            hud.turnPlate = Rect(hud.dial.transform,"Direction",183,28,0,-91);
            ImageOf(hud.turnPlate,"160E09D8");
            hud.turnLabel = Text(hud.turnPlate,"Gesture","",sans,16,0,0,"FFEAC0",6);
            hud.Clear();

            menu.veil = Shade(root,"Curtain","0D0C0A");
            menu.opening = Stretch(root,"Overture").gameObject.AddComponent<CanvasGroup>();
            Text(menu.opening.transform,"Title","THE LAST MINUTE",roman,55,0,10,"FBE4B3",10);
            Accent(Rect(menu.opening.transform,"Fleuron",307,12,0,-43),Motif.Divider,"DCB479");
            menu.title = Shade(root,"Title","0D0C0AF3");
            Ornament(menu.title.transform,192,-21);
            Text(menu.title.transform,"Title","THE LAST MINUTE",roman,66,0,45,"FBE4B3",10);
            menu.begin = MenuButton(menu.title.transform,"Take a seat",-105);

            menu.pause = Shade(root,"Pause","100D0BEB");
            Ornament(menu.pause.transform,0,185);
            var pause = menu.pause.transform;
            Text(pause,"Title","THE LAST MINUTE",roman,46,0,237,"FBE4B3",7);
            menu.resume = MenuButton(pause,"Resume",128);
            menu.volume = Setting(pause,"VOLUME",36,0,1);
            menu.sensitivity = Setting(pause,"SENSITIVITY",-10,.45f,2);
            menu.restart = MenuButton(pause,"Restart",-110);
            menu.back = MenuButton(pause,"Return to title",-177);

            menu.end = Shade(root,"End","0E100FFF");
            var results = Stretch(menu.end.transform,"Restored");
            menu.results = results.gameObject;
            Ornament(results,237,-96);
            Text(results,"Title","TIME, RESTORED.",roman,58,0,104,"FFE7AD",8);
            Text(results,"Thanks","Thank you for your work.",roman,32,0,31,"F7E9CD");
            menu.duration = Text(results,"Time","",sans,19,0,-44,"D6AD74",7);
            menu.playAgain = MenuButton(results,"Restart",-165);
            menu.credits = MenuButton(results,"Credits",-232);
            var credits = Stretch(menu.end.transform,"Colophon");
            menu.creditPanel = credits.gameObject;
            Ornament(credits,0,134);
            Text(credits,"Title","THE LAST MINUTE",roman,45,0,188,"FFE7AD",8);
            Text(credits,"Line one","A watchmaking miniature",roman,32,0,88);
            Text(credits,"Line two","Design, modelling and programming made with Codex in Unity 6",sans,22,0,26);
            Text(credits,"Fonts","EB Garamond    ·    Marck Script    ·    Alegreya Sans",sans,21,0,-69,"D6AD74");
            menu.closeCredits = MenuButton(credits,"Back",-192);

            menu.language = Languages(root);
            menu.language.Show(false);
            credits.gameObject.SetActive(false);
            menu.veil.alpha = 0;
            menu.opening.gameObject.SetActive(false);
            menu.title.gameObject.SetActive(false);
            menu.pause.gameObject.SetActive(false);
            menu.end.gameObject.SetActive(false);
            return menu;
        }

        static Sprite PointerSprite(int kind)
        {
            string path = Root + "/Art/Textures/Pointer " + kind + ".asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            bool created = !tex;
            int n = kind == 8 ? 192 : 64;
            if (!tex)
            {
                tex = new Texture2D(n,n,TextureFormat.RGBA32,false) {name = "Pointer " + kind, wrapMode = TextureWrapMode.Clamp};
                AssetDatabase.CreateAsset(tex,path);
            }
            float Distance(float x, float y)
            {
                float r = Mathf.Sqrt(x*x+y*y);
                float band = Mathf.Abs(r - 15) - 1.5f;
                switch (kind)
                {
                    case 0: return Mathf.Min(r-2.7f,Mathf.Abs(r-7)-.9f);
                    case 1: return Mathf.Min(Mathf.Abs(r-12)-1.4f,r-2.7f);
                    case 2: return Mathf.Min(band, Mathf.Max(Mathf.Min(Mathf.Abs(x),Mathf.Abs(y))-1.3f,r-7));
                    case 3: return Mathf.Min(Mathf.Abs(r-11)-1.3f,r-5);
                    case 4: return Mathf.Min(band,Mathf.Max(Mathf.Abs(y-Mathf.Abs(x+2)+5)-2,r-10));
                    case 5: return Mathf.Min(band,Mathf.Max(Mathf.Abs(Mathf.Abs(x)-Mathf.Abs(y))-2,r-8));
                    case 6: return Mathf.Min(Mathf.Abs(r-14)-1.7f, Mathf.Sqrt((x-14)*(x-14)+y*y)-5);
                    case 7: return Mathf.Max(Mathf.Min(Mathf.Abs(y)-1.5f, Mathf.Abs(Mathf.Abs(y)+Mathf.Abs(x)-20)-2),Mathf.Max(Mathf.Abs(y)-9,r-20));
                    default: return Mathf.Abs(r-88)-2.6f;
                }
            }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Distance(x-n*.5f+.5f,y-n*.5f+.5f);
                    float v = Mathf.Clamp01(.65f-d);
                    tex.SetPixel(x,y,new Color(v,v,v,Mathf.Clamp01(2.4f-d)));
                }
            tex.Apply();
            EditorUtility.SetDirty(tex);
            if (!created)
                foreach (var item in AssetDatabase.LoadAllAssetsAtPath(path)) if (item is Sprite s) return s;
            var sprite = Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            sprite.name = tex.name;
            AssetDatabase.AddObjectToAsset(sprite,tex);
            return sprite;
        }
    }
}
