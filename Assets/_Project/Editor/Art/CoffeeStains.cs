using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        // Thin bands follow the turned porcelain profile. These are folded into
        // the existing coffee and sepia meshes when the bench is baked.
        static Mesh CoffeeStains(bool dark,bool saucer = false)
        {
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            float lift = dark ? .006f : .003f;
            void Strip(int n, Func<float,int,Vector3> edge)
            {
                for (int i=0;i<=n;++i)
                {
                    float t = (float)i/n;
                    int v = vertices.Count;
                    vertices.Add(edge(t,-1));
                    vertices.Add(edge(t,1));
                    if (i==0) continue;
                    indices.Add(v-2); indices.Add(v); indices.Add(v+1);
                    indices.Add(v-2); indices.Add(v+1); indices.Add(v-1);
                }
            }

            // Rings from previous fills, including a dark broken line just above the coffee.
            for (int k=0;k<2;k++)
            {
                Strip(96,(t,side) =>
                {
                    float a = t*2*Mathf.PI;
                    float weight = Mathf.Max(0,.71f+.39f*Mathf.Sin(7*a)+.24f*Mathf.Sin(17*a));
                    float y = .695f+.031f*k+.005f*Mathf.Sin(4*a+.42f*k) +
                        .003f*Mathf.Sin(27*a) - side*weight*(dark?.0025f:.014f);
                    float radius = y < .704f ? .396f+.148f*(y-.704f) : .396f+.105f*(y-.704f);
                    return WatchMeshes.Radial(a,radius-lift,y);
                });
            }

            // The outside narrows below the blue bands. A few rivulets merge
            // near the lip, then dry in uneven beads further down the cup.
            void Drip(float angle,float top,float length,float width)
            {
                Strip(length < .065f ? 5 : 20,(t,side) =>
                {
                    float y=top-t*length;
                    float radius= y>.713f ? .439f+.197f*(y-.713f) : y>.335f ?
                        .394f+.119f*(y-.335f) : .339f+.405f*(y-.199f);
                    float w = (.23f + .91f*Mathf.Pow(1-t,4) + .29f*Mathf.Exp(-300*(t-.93f)*(t-.93f)))
                        * Mathf.Clamp01((1-t)*28);
                    bool fleck = length < .065f;
                    if (fleck) w = .85f*Mathf.Sin(t*Mathf.PI);
                    float bend = fleck ? 0 : .57f*Mathf.Sin(t*8+angle) + t*1.1f;
                    float a = angle + bend + side*width*w*(dark?.30f:1);
                    return At(a,radius+lift,y);
                });
            }
            Drip(148,.765f,.174f,8.7f);
            Drip(157,.752f,.087f,4.7f);
            Drip(182,.763f,.438f,7.2f);
            Drip(189,.761f,.196f,3.8f);
            Drip(196,.768f,.113f,5.9f);
            Drip(213,.76f,.309f,4.2f);
            Drip(61,.758f,.363f,6.1f);
            var rng = new System.Random(271);
            for (int i=0;i<21;i++)
                Drip(rng.Next(120,226),.371f+.368f*(float)rng.NextDouble(),
                    .009f+.027f*(float)rng.NextDouble(),.7f+1.6f*(float)rng.NextDouble());

            int cupTriangles = indices.Count;
            // Offset saucer ring and small splashes left under the cup.
            Strip(92,(t,side) =>
            {
                float a = t*5.93f;
                float r=.371f+.023f*Mathf.Sin(3*a)+.038f*Mathf.Sin(a)-
                    side*(dark?.005f:.018f)*Mathf.Max(0,.56f+.55f*Mathf.Sin(6*a)+.25f*Mathf.Cos(29*a));
                return WatchMeshes.Radial(a,r,.071f+lift);
            });
            for(int j=0;j<14;j++)
            {
                float angle = rng.Next(103,254);
                float r = .432f+(float)rng.NextDouble()*.236f;
                float radius = (.01f+.026f*(float)rng.NextDouble())*(dark?.49f:1);
                Strip(9,(t,side) =>
                {
                    float x=t*2-1;
                    float d=r-side*radius*Mathf.Sqrt(1-x*x);
                    float y=d>.589f ? .094f+.43f*(d-.589f) : .071f+Mathf.Max(0,d-.461f)*.18f;
                    return At(angle+radius*x*167,d,y+lift);
                });
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(saucer ? indices.GetRange(cupTriangles,indices.Count-cupTriangles) : indices.GetRange(0,cupTriangles),0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
