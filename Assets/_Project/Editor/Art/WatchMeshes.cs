using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastMinute.EditorBuild
{
    /// <summary>All rotational forms use a vertical Y axis. Positive angles run
    /// clockwise from twelve o'clock, with the tabletop in the XZ plane.</summary>
    internal sealed class WatchMeshes
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> indices = new List<int>();
        const float Tau = Mathf.PI * 2;
        public static Vector3 Radial(float a, float radius, float y = 0) =>
            new Vector3(Mathf.Sin(a) * radius, y, Mathf.Cos(a) * radius);

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int offset = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            uv.Add(new Vector2(a.x, a.z)); uv.Add(new Vector2(b.x, b.z));
            uv.Add(new Vector2(c.x, c.z)); uv.Add(new Vector2(d.x, d.z));
            Quad(offset, offset + 1, offset + 2, offset + 3);
        }

        void Quad(int a, int b, int c, int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(a); indices.Add(c); indices.Add(d);
        }

        Mesh Finish()
        {
            var mesh = new Mesh { indexFormat = vertices.Count > 65534 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }

        // Green glass blown over a low, elongated mould. Shared rings keep
        // the reflection continuous around the ends and across the crown.
        public static Mesh LampShade()
        {
            var model = new WatchMeshes();
            const int columns = 64, rows = 17;
            for (int j = 0; j <= rows; j++)
            {
                float t = (j / (float)rows) * Mathf.PI * .5f;
                float y = -.255f + .652f * Mathf.Sin(t);
                float arc = Mathf.Max(.001f, Mathf.Cos(t));
                float radius = .55f * arc;
                float shoulder = .273f * Mathf.Pow(arc,.23f);
                for (int i = 0; i < columns; i++)
                {
                    float a = (i + .5f) * Tau / columns;
                    float x = Mathf.Sin(a) * radius + shoulder * Mathf.Sign(Mathf.Sin(a));
                    model.vertices.Add(new Vector3(x, y, Mathf.Cos(a) * radius));
                    model.uv.Add(new Vector2(i/(float)columns,j/(float)rows));
                    if (j == 0) continue;
                    int v = j * columns + i;
                    int q = j * columns + (i+1) % columns;
                    model.Quad(v-columns,q-columns,q,v);
                }
            }
            for (int i = 1; i < columns-1; i++)
            {
                model.indices.Add(rows*columns);
                model.indices.Add(rows*columns+i);
                model.indices.Add(rows*columns+i+1);
            }
            return model.Finish();
        }

        public static Mesh FlatDisc(int n)
        {
            var model = new WatchMeshes();
            for (int i = 0; i < n; ++i)
            {
                model.vertices.Add(Radial(i*Tau/n, 1));
                model.uv.Add(Vector2.zero);
                if (i < 2) continue;
                model.indices.Add(0);
                model.indices.Add(i-1);
                model.indices.Add(i);
            }
            return model.Finish();
        }

        public static Mesh Lathe(int segments, params Vector2[] contour)
        {
            var model = new WatchMeshes();
            model.Revolve(segments, contour);
            return model.Finish();
        }

        void Revolve(int n, params Vector2[] profile)
        {
            for (int k = 0; k < profile.Length; k++)
            {
                Vector2 p = profile[k], q = profile[(k + 1) % profile.Length];
                if (Mathf.Max(p.x, q.x) <= 0) continue;
                int start = vertices.Count;
                for (int s = 0; s < n; s++)
                {
                    float a = Tau * s / n;
                    var a0 = Radial(a, p.x, p.y);
                    var a1 = Radial(a, q.x, q.y);
                    vertices.Add(a0);
                    vertices.Add(a1);
                    bool cap = Mathf.Abs(p.y - q.y) < .00005f;
                    uv.Add(cap ? new Vector2(a0.x, a0.z) : new Vector2((float)s / n, p.y));
                    uv.Add(cap ? new Vector2(a1.x, a1.z) : new Vector2((float)s / n, q.y));
                    int i = start + s * 2;
                    int next = start + ((s + 1) % n) * 2;
                    Quad(i, next, next + 1, i + 1);
                }
            }
        }

        public static Mesh Ring(float inner, float outer, float thickness, float edge, int n)
        {
            float h = thickness * .5f;
            float b = Mathf.Min(edge, Mathf.Min(h, (outer - inner) * .48f));
            if (inner <= .00001f)
                return Lathe(n, new Vector2(0, -h), new Vector2(outer-b,-h), new Vector2(outer,-h+b),
                    new Vector2(outer,h-b), new Vector2(outer-b,h), new Vector2(0,h));
            return Lathe(n, new Vector2(inner+b,-h), new Vector2(outer-b,-h), new Vector2(outer,-h+b),
                new Vector2(outer,h-b), new Vector2(outer-b,h), new Vector2(inner+b,h),
                new Vector2(inner,h-b), new Vector2(inner,-h+b));
        }

        public static Mesh Torus(float major, float minor, int n, int sides)
        {
            var contour = new Vector2[sides];
            for (int i = 0; i < sides; ++i)
            {
                float a = Tau * i / sides;
                contour[i] = new Vector2(major + minor * Mathf.Cos(a), minor * Mathf.Sin(a));
            }
            return Lathe(n, contour);
        }

        public static Mesh RoundedBox(Vector3 size, float rounding, float bevel, int divisions = 4)
        {
            var m = new WatchMeshes();
            float h = size.y * .5f;
            float r = Mathf.Min(rounding, Mathf.Min(size.x, size.z) * .499f);
            float b = Mathf.Min(Mathf.Min(r * .9f, h * .9f), bevel);
            int count = 4 * (divisions + 1);
            Vector3 Corner(int index, float inset, float level)
            {
                int k = index / (divisions + 1);
                float angle = (k + (index % (divisions + 1)) / (float)divisions) * Mathf.PI / 2;
                return new Vector3((k == 0 || k == 1 ? 1 : -1) * (size.x * .5f - r), level,
                                   (k == 3 || k == 0 ? 1 : -1) * (size.z * .5f - r))
                     + Radial(angle, r - inset);
            }
            for (int i = 0; i < count; i++)
            {
                int j = (i + 1) % count;
                Vector3 a = Corner(i, b, h), d = Corner(i, b, -h);
                Vector3 c = Corner(j, b, h), e = Corner(j, b, -h);
                Vector3 up0 = Corner(i, 0, h-b), up1 = Corner(j, 0, h-b);
                Vector3 low0 = Corner(i, 0, b-h), low1 = Corner(j, 0, b-h);
                m.Face(Vector3.up*h, a, c, Vector3.up*h);
                m.Face(Vector3.down*h, e, d, Vector3.down*h);
                m.Face(up0, up1, c, a);
                m.Face(low0, low1, up1, up0);
                m.Face(d, e, low1, low0);
            }
            return m.Finish();
        }

        // A lobed rim cut from a blank. The two broken teeth share a jagged
        // radial fracture through the rim. Each window between spokes is open.
        public static Mesh Gear(int teeth, int spokes, bool broken)
        {
            var m = new WatchMeshes();
            float root = 1 - Mathf.Min(.14f, 2.32f / teeth);
            float inner = root - .128f;
            float[] angles = { -.5f, -.33f, -.205f, -.165f, .165f, .205f, .33f, .5f };
            float[] heights = { 0, 0, .76f, 1, 1, .76f, 0, 0 };
            for (int i = 0; i < teeth; ++i)
            {
                float pitch = Tau / teeth;
                bool missing = broken && (i == teeth / 3 || i == teeth / 3 + 1);
                for (int j = 0; j < angles.Length - 1; ++j)
                {
                    bool split = broken && i == teeth / 3 && j == 3;
                    if (split) continue;
                    float a = (i + angles[j]) * pitch;
                    float b = (i + angles[j+1]) * pitch;
                    float p = missing ? root - .037f * Mathf.Abs(Mathf.Sin(j * 4)) : Mathf.Lerp(root, 1, heights[j]);
                    float q = missing ? root - .037f * Mathf.Abs(Mathf.Sin((j+1) * 4)) : Mathf.Lerp(root, 1, heights[j+1]);
                    float cut = .017f;
                    var pt = Radial(a,p-cut,.09f);
                    var qt = Radial(b,q-cut,.09f);
                    var pb = Radial(a,p,-.09f);
                    var qb = Radial(b,q,-.09f);
                    var pe = Radial(a,p,.065f);
                    var qe = Radial(b,q,.065f);
                    var it = Radial(a,inner,.09f);
                    var jt = Radial(b,inner,.09f);
                    var ib = Radial(a,inner,-.09f);
                    var jb = Radial(b,inner,-.09f);
                    m.Face(it,pt,qt,jt);
                    m.Face(ib,jb,qb,pb);
                    m.Face(pb,qb,qe,pe);
                    m.Face(pe,qe,qt,pt);
                    m.Face(jb,ib,it,jt);
                    if (broken && i == teeth / 3 && j == 2) m.Face(jb,jt,qt,qb);
                    if (broken && i == teeth / 3 && j == 4) m.Face(ib,pb,pt,it);
                }
            }
            for (int i = 0; i < spokes; ++i)
            {
                float a = Tau * i / spokes;
                var left = Radial(a - .32f, .195f, .06f);
                var right = Radial(a + .32f, .195f, .06f);
                var outerL = Radial(a - .058f, inner+.035f, .06f);
                var outerR = Radial(a + .058f, inner+.035f, .06f);
                m.Prism(left, outerL, outerR, right, .12f);
            }
            m.Revolve(32, new Vector2(.105f,-.13f), new Vector2(.234f,-.13f), new Vector2(.234f,.095f),
                new Vector2(.214f,.128f), new Vector2(.105f,.128f));
            return m.Finish();
        }

        void Prism(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float depth)
        {
            Vector3 v = Vector3.up * depth;
            Face(a,b,c,d);
            Face(d-v,c-v,b-v,a-v);
            Face(a-v,b-v,b,a); Face(b-v,c-v,c,b);
            Face(c-v,d-v,d,c); Face(d-v,a-v,a,d);
        }

        public static Mesh Hand(float length, float width)
        {
            var m = new WatchMeshes();
            float[] at = { -.18f, -.155f, .08f, .26f, .62f, .72f, .85f, 1f };
            float[] widths = { .19f, .46f, .36f, .27f, .23f, .82f, .39f, .02f };
            Vector3 Side(int i, float sign) => new Vector3(widths[i] * width * sign, .008f, length * at[i]);
            for (int i = 1; i < at.Length; i++)
                m.Prism(Side(i-1,-1), Side(i,-1), Side(i,1), Side(i-1,1), .014f);
            return m.Finish();
        }

        public static Mesh Tube(Vector3[] points, float radius, int sides)
        {
            var m = new WatchMeshes();
            Vector3 reference = Vector3.up;
            for (int i = 0; i < points.Length; ++i)
            {
                var tangent = (points[Mathf.Min(points.Length - 1, i+1)] - points[Mathf.Max(0, i-1)]).normalized;
                if (Mathf.Abs(Vector3.Dot(reference,tangent)) > .999f) reference = Vector3.right;
                Vector3 across = Vector3.Cross(tangent, reference).normalized;
                reference = Vector3.Cross(across, tangent).normalized;
                for (int s = 0; s < sides; s++)
                {
                    float a = Tau * s / sides;
                    m.vertices.Add(points[i] + (reference*Mathf.Cos(a) + across*Mathf.Sin(a)) * radius);
                    m.uv.Add(new Vector2(s/(float)sides, i/(float)points.Length));
                    if (i == 0) continue;
                    int j = i*sides + s;
                    int k = i*sides + (s+1)%sides;
                    m.Quad(j-sides,k-sides,k,j);
                }
            }
            return m.Finish();
        }

        public static Mesh Spring(float inner, float outer, float turns, float height, float gauge)
        {
            int count = Mathf.CeilToInt(40*turns);
            Vector3[] points = new Vector3[count+1];
            for (int i = 0; i <= count; ++i)
            {
                float t = i/(float)count;
                points[i] = Radial(Tau*turns*t, Mathf.Lerp(inner,outer,t), t*height);
            }
            return Tube(points, gauge, 6);
        }
    }
}
