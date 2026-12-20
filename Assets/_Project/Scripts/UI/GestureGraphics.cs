using UnityEngine;

namespace LastMinute
{
    internal static class GestureGraphics
    {
        const float Travel = 34, Target = 9;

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

        // Make one sprite for each direction and a steady, capped scale
        // for the beat check. No texture updates while dragging.
        public static Sprite Slide(int direction)
        {
            const int size = 128;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false)
            {
                name = "Sideways gesture", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[size*size];
            var gold = new Color(1,.68f,.08f);
            var ivory = new Color(1,.96f,.75f);
            var brass = new Color(.66f,.49f,.28f);
            var green = new Color(.47f,1,.71f);
            bool steady = direction == 0;
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                var point = new Vector2(Mathf.Abs(x-63.5f),y-63.5f);
                bool lead = (x > 63.5f ? 1 : -1) == direction;
                float shaft = Segment(point,Vector2.zero,new Vector2(45,0));
                float upper = Segment(point,new Vector2(30,13),new Vector2(45,0));
                float lower = Segment(point,new Vector2(30,-13),new Vector2(45,0));
                float tip = steady ? (point-new Vector2(42,0)).magnitude : Mathf.Min(upper,lower);
                float weight = steady || lead ? 5.2f : 3.2f;
                float edge = Mathf.Min(shaft-6f,tip-weight);
                float light = Mathf.Clamp01(.40f+point.y*.034f);
                Color metal = steady ? Color.Lerp(green,ivory,light) :
                    lead ? Color.Lerp(gold,ivory,light) : Color.Lerp(brass,ivory,light*.4f);
                var color = Color.Lerp(new Color(.12f,.079f,.037f),metal,Mathf.Clamp01(.5f-edge));
                color.a = Mathf.Clamp01(3.2f-edge);
                float height = Mathf.Abs(point.y);
                if (point.x <= Travel && height < 5f)
                {
                    Color track = point.x <= Target ? new Color(.15f,.7f,.40f) : new Color(.20f,.127f,.065f);
                    if (Mathf.Abs(point.x-Target)<1) track = green;
                    if (point.x > Target && point.x%7 < 1 && height > 2) track = brass;
                    color = Color.Lerp(color,track,Mathf.Clamp01(5f-height));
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
