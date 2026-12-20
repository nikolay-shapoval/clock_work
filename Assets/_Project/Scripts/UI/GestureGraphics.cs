using UnityEngine;

namespace LastMinute
{
    internal static class GestureGraphics
    {
        const int Size = 128;
        const float Travel = 32, Target = 9, MarkSpacing = 13;
        static readonly Color Ink = new Color(.105f,.068f,.039f);
        static readonly Color Ivory = new Color(1,.92f,.73f);
        static readonly Color Brass = new Color(.84f,.70f,.47f);
        static readonly Color Enamel = new Color(.53f,.79f,.61f);

        // Make the small acceptable range readable on the cursor while keeping
        // the edges of its green band equal to the real calibration tolerance.
        public static float SlidePosition(float offset)
        {
            float distance = Mathf.Abs(offset);
            float x = distance <= CalibrationController.Tolerance
                ? Target * distance / CalibrationController.Tolerance
                : Mathf.Lerp(Target,Travel,Mathf.InverseLerp(CalibrationController.Tolerance,1,distance));
            return Mathf.Sign(offset)*x/Size;
        }

        // The engraved divisions become the beat markers when the rate settles.
        public static float BeatPosition(int index)
        {
            float delta = index - (CalibrationController.RequiredBeats - 1) * .5f;
            return Mathf.Sign(delta) * (14 + Mathf.Abs(delta)*MarkSpacing) / Size;
        }

        // The same fine rule stays in place as the leading chevron changes sides.
        public static Sprite Slide(int direction)
        {
            var pixels = new Color32[Size*Size];
            bool steady = direction == 0;
            float firstMark = BeatPosition(CalibrationController.RequiredBeats/2)*Size;
            for (int y=Size/2-14;y<Size/2+14;y++)
            for (int x=0;x<Size;x++)
            {
                float u = Mathf.Abs(x+.5f-Size*.5f);
                float v = Mathf.Abs(y+.5f-Size*.5f);
                bool lead = (x >= Size/2 ? 1 : -1) == direction;
                float edge = Mathf.Max(u-49,v-1);
                Color ink = lead ? Ivory : Brass;
                if (!steady)
                {
                    float reach = lead ? 11 : 8;
                    float chevron = Mathf.Max(Mathf.Abs(u+v*1.12f-49)*.666f-(lead ? 1.65f : 1f),
                        49-reach-u);
                    edge = Mathf.Min(edge,chevron);
                    float division = Mathf.Min(Mathf.Abs(u-firstMark),Mathf.Abs(u-firstMark-MarkSpacing));
                    edge = Mathf.Min(edge,Mathf.Max(division-.7f,v-2.7f));
                }
                // Slim end stops bound the true tolerance, including at a small UI scale.
                float stop = Mathf.Max(Mathf.Abs(u-Target)-.95f,v-4.8f);
                float band = Mathf.Max(u-Target,v-2.25f);
                edge = Mathf.Min(edge,Mathf.Min(stop,band));
                if (u <= Target+1) ink = Enamel;
                float opacity = steady ? Mathf.InverseLerp(49,37,u) : (lead || u < 37 ? 1 : .79f);
                pixels[y*Size+x] = Stroke(edge,ink,opacity);
            }
            return Icon("Regulator scale",pixels,Size);
        }

        // A single, device-neutral tap. The finger tip is at (25,52).
        public static Sprite Tap()
        {
            const int size = 64;
            var pixels = new Color32[size*size];
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                float Pill(float cx,float start,float end,float radius) =>
                    new Vector2(x-cx,y-Mathf.Clamp(y,start,end)).magnitude-radius;
                float hand = Pill(25,21,48,4.4f);
                hand = Mathf.Min(hand,Pill(33,18,33,4.4f));
                hand = Mathf.Min(hand,Pill(41,18,30,4.4f));
                hand = Mathf.Min(hand,Pill(49,20,27,4.25f));
                hand = Mathf.Min(hand,Pill(36,17,21,14));
                float thumb = Mathf.Clamp01(((x-12)*13+(y-28)*-14)/365f);
                hand = Mathf.Min(hand,new Vector2(x-12-thumb*13,y-28+thumb*14).magnitude-4.8f);
                float crease = Mathf.Min(Pill(29,25,34,1),Pill(37,23,32,1));
                crease = Mathf.Min(crease,Pill(45,22,29,1));
                pixels[y*size+x] = Stroke(Mathf.Max(hand,-crease)*.74f,Ivory,1);
            }
            return Icon("Tap",pixels,size);
        }

        public static Sprite SlideMarker()
        {
            const int size = 32;
            var pixels = new Color32[size*size];
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                float d = Mathf.Abs(x-15.5f)*1.22f+Mathf.Abs(y-15.5f);
                pixels[y*size+x] = Stroke((d-11)*.4f,Color.white,1);
            }
            return Icon("Calibration needle",pixels,size);
        }

        public static Sprite BeatMarker(bool filled)
        {
            const int size = 32;
            var pixels = new Color32[size*size];
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                float radius = new Vector2(x-15.5f,y-15.5f).magnitude;
                Color face = filled ? Color.white : Color.Lerp(Ink,Ivory,Mathf.Clamp01((radius-5.8f)*.5f));
                pixels[y*size+x] = Stroke((radius-10)*.44f,face,1);
            }
            return Icon(filled ? "Beat" : "Beat socket",pixels,size);
        }

        static Color Stroke(float edge, Color colour, float opacity)
        {
            Color result = Color.Lerp(Ink,colour,Mathf.Clamp01(.5f-edge));
            result.a = opacity*Mathf.Clamp01((2.3f-edge)*.52f);
            return result;
        }

        static Sprite Icon(string name, Color32[] pixels, int size)
        {
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false)
            {
                name = name, wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            var sprite = Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
