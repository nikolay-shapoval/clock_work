using UnityEngine;
using UnityEngine.UI;

namespace LastMinute
{
    /// <summary>Small vector ornaments on a canvas. Geometry is rebuilt by uGUI
    /// only when the element changes dimensions, not during ordinary gameplay.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AtelierGraphic : Graphic
    {
        public enum Motif { Wash, Panel, Frame, Seal, Divider, Vignette }
        public Motif motif;
        public AtelierGraphic() => useLegacyMeshGeneration = false;
        VertexHelper mesh;
        Color gold;
        float w, h;

        protected override void OnPopulateMesh(VertexHelper target)
        {
            target.Clear();
            mesh = target;
            w = rectTransform.rect.width / 2;
            h = rectTransform.rect.height / 2;
            gold = color;
            if (w <= 0 || h <= 0) return;
            switch (motif)
            {
                case Motif.Wash: Wash(); break;
                case Motif.Panel: Panel(); break;
                case Motif.Frame: Frame(); break;
                case Motif.Seal: Seal(); break;
                case Motif.Divider: Divider(); break;
                case Motif.Vignette: Vignette(); break;
            }
            mesh = null;
        }

        static Color At(Color c, float a)
        {
            c.a *= a;
            return c;
        }

        static Vector2 Polar(float degrees, float radius)
        {
            float t = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(t), Mathf.Cos(t)) * radius;
        }

        void Quad(Vector2 p, Vector2 q, Vector2 r, Vector2 t, Color left, Color right)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(p, left, Vector2.zero);
            mesh.AddVert(q, left, Vector2.zero);
            mesh.AddVert(r, right, Vector2.zero);
            mesh.AddVert(t, right, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        void Line(Vector2 a, Vector2 b, float width = 1, float opacity = 1, float end = -1)
        {
            var n = Vector2.Perpendicular(b - a).normalized * (width * .5f);
            Quad(a - n, a + n, b + n, b - n, At(gold, opacity), At(gold, end < 0 ? opacity : end));
        }

        void Circle(Vector2 centre, float radius, float width, float opacity = 1, int count = 80)
        {
            var p = centre + Polar(0, radius);
            for (int i = 1; i <= count; i++)
            {
                var next = centre + Polar(360f / count * i, radius);
                Line(p, next, width, opacity);
                p = next;
            }
        }

        void Jewel(Vector2 p, float radius)
        {
            var x = Vector2.right * radius;
            var y = Vector2.up * radius;
            Quad(p - x, p + y, p + x, p - y, gold, At(gold,.68f));
        }

        // Curtains taper horizontally to keep the typography readable over
        // the wood without drawing an opaque bar across the work surface.
        void Wash()
        {
            var half = Vector2.up * h;
            float flat = Mathf.Max(1, w - 97);
            var a = Vector2.left * flat;
            var b = -a;
            Quad(a - half, a + half, b + half, b - half, gold, gold);
            Line(a, Vector2.left * w, 2 * h, 1, 0);
            Line(b, Vector2.right * w, 2 * h, 1, 0);
        }

        void Panel()
        {
            float bevel = Mathf.Min(8, h * .33f);
            Line(new Vector2(-w + bevel,0), new Vector2(w - bevel,0), 2*h, .29f);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 a = new Vector2(w * i, h - bevel);
                Vector2 b = new Vector2((w - bevel) * i, h);
                Quad(new Vector2(a.x,-a.y),a,b,new Vector2(b.x,-b.y),At(gold,.29f),At(gold,.29f));
                Line(a, new Vector2(a.x,-a.y), 1.35f);
                Line(b, a, 1.35f);
                Line(new Vector2(b.x,-b.y), new Vector2(a.x,-a.y), 1.35f);
                Line(b, Vector2.up * h, 1.1f, 1,.45f);
                Line(new Vector2(b.x,-b.y), Vector2.down * h, 1.1f,1,.45f);
                Jewel(new Vector2(i*(w-18),0),2.9f);
            }
        }

        void Seal()
        {
            float r = Mathf.Min(w,h) * .78f;
            var centre = Vector2.down * (r * .11f);
            Circle(centre + Vector2.up * (r * 1.18f), r * .195f, 1.5f, 1, 36);
            Line(centre+new Vector2(-r*.135f,r*1.016f),centre+new Vector2(r*.135f,r*1.016f),4);
            Circle(centre,r,1.5f);
            Circle(centre,r*.925f,.9f,.75f);
            Circle(centre,r*.69f,.8f,.54f);
            for (int i=0;i<60;i++)
            {
                bool hour = i % 5 == 0;
                Line(centre+Polar(i*6,r*.86f),centre+Polar(i*6,r*(hour ? .73f : .821f)),
                    hour ? 1.75f : .8f, hour ? 1 : .56f);
            }
            for (int j = 0; j < 12; j++)
            {
                Vector2 p = centre;
                for (int i = 1; i <= 22; i++)
                {
                    float t = i * Mathf.PI / 22;
                    var q = centre + Polar(j*30 + i*30/22f, Mathf.Sin(t)*r*.63f);
                    Line(p, q, .85f, .31f);
                    p = q;
                }
            }
            Line(centre, centre+Polar(-55,r*.56f), 2.5f);
            Line(centre, centre+Polar(2,r*.72f), 1.8f);
            Jewel(centre,4);
        }

        void Divider()
        {
            Jewel(Vector2.zero,4);
            for (int i = -1; i <= 1; i += 2)
            {
                var axis = Vector2.right * i;
                Circle(axis*12,1.9f,.9f,1,10);
                Line(axis*20,axis*w,1, .88f,0);
                Line(axis*19 + Vector2.down*3,axis*w*.49f+Vector2.down*3,.8f,.63f,0);
            }
        }

        void Frame()
        {
            for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
            {
                var corner = new Vector2(w*i,h*j);
                var x = Vector2.left*i;
                var y = Vector2.down*j;
                Line(corner,corner+x*w,1,.84f,.39f);
                Line(corner,corner+y*h,1,.84f,.39f);
                var inner = corner+x*6+y*6;
                Line(inner+x*16,inner+x*w*.44f,.9f,.81f,0);
                Line(inner+y*16,inner+y*h*.68f,.9f,.81f,0);
                Line(inner+x*16, inner+y*16,1,.78f);
                Jewel(inner+(x+y)*3,2.75f);
                Jewel(inner+(x+y)*13,1.85f);
            }
        }

        void Vignette()
        {
            const int segments = 64;
            const int steps = 9;
            for (int i = 0; i < segments; i++)
            {
                Vector2 u = Polar(360f*i/segments,1);
                Vector2 v = Polar(360f*(i+1)/segments,1);
                u.Scale(new Vector2(1.48f*w,1.48f*h));
                v.Scale(new Vector2(1.48f*w,1.48f*h));
                for (int j=0;j<steps;j++)
                {
                    float a=(float)j/steps, b=(float)(j+1)/steps;
                    Quad(u*a,v*a,v*b,u*b,At(gold,(1-a)*(1-a)),At(gold,(1-b)*(1-b)));
                }
            }
        }
    }
}
