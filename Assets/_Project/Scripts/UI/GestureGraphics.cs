using UnityEngine;

namespace LastMinute
{
    internal static class GestureGraphics
    {
        const float Travel = 34, Target = 7;

        // Make the small acceptable range readable on the cursor while keeping
        // the edges of its green band equal to the real calibration tolerance.
        public static float SlidePosition(float offset)
        {
            float distance = Mathf.Abs(offset);
            float x = distance <= CalibrationController.Tolerance
                ? Target * distance / CalibrationController.Tolerance
                : Mathf.Lerp(Target,Travel,Mathf.InverseLerp(CalibrationController.Tolerance,1,distance));
            return Mathf.Sign(offset)*x/128;
        }

        public static Sprite Slide()
        {
            const int size = 128;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false)
            {
                name = "Sideways gesture", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[size*size];
            var gold = new Color(1,.79f,.24f);
            var ivory = new Color(1,.96f,.75f);
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                var point = new Vector2(Mathf.Abs(x-63.5f),y-63.5f);
                float shaft = Segment(point,new Vector2(0,0),new Vector2(45,0));
                float upper = Segment(point,new Vector2(30,13),new Vector2(45,0));
                float lower = Segment(point,new Vector2(30,-13),new Vector2(45,0));
                float distance = Mathf.Min(shaft,Mathf.Min(upper,lower));
                float outline = Mathf.Clamp01(7.5f-distance);
                float fill = Mathf.Clamp01(4.5f-distance);
                var color = Color.Lerp(new Color(.12f,.079f,.037f),Color.Lerp(gold,ivory,
                    Mathf.Clamp01(.60f+point.y*.026f)),fill);
                color.a = Mathf.Max(fill,outline*.9f);
                if (point.x <= Travel && Mathf.Abs(point.y) < 4)
                {
                    var track = point.x <= Target ? new Color(.36f,.88f,.51f) : new Color(.24f,.16f,.068f);
                    color = Color.Lerp(color,track,Mathf.Clamp01(4-Mathf.Abs(point.y)));
                }
                pixels[y*size+x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            var sprite = Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        public static Sprite SlideMarker()
        {
            const int size = 32;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false)
            {
                name = "Calibration needle", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[size*size];
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                float d = Mathf.Abs(x-15.5f)*1.3f+Mathf.Abs(y-15.5f);
                float fill = Mathf.Clamp01(12-d);
                var colour = Color.Lerp(new Color(.11f,.065f,.025f),Color.white,fill);
                colour.a = Mathf.Clamp01(15-d);
                pixels[y*size+x] = colour;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            var sprite = Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        static float Segment(Vector2 p,Vector2 a,Vector2 b)
        {
            var direction = b-a;
            float t = Mathf.Clamp01(Vector2.Dot(p-a,direction)/direction.sqrMagnitude);
            return Vector2.Distance(p,a+direction*t);
        }
    }
}
