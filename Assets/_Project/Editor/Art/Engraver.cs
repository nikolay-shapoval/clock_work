using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastMinute.EditorBuild
{
    /// <summary>Draw a set of short raised or incised strokes into one continuous
    /// index buffer. Used for dial printing, chased metal, stitches and technical sketches.</summary>
    internal sealed class Engraver
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> triangles = new List<int>();
        static Vector3 Rad(float a, float r) => WatchMeshes.Radial(a*Mathf.Deg2Rad,r);

        public void Stroke(float width, params Vector3[] line)
        {
            for (int i = 0; i < line.Length; ++i)
            {
                Vector3 tangent = (line[Mathf.Min(line.Length-1,i+1)]-line[Mathf.Max(0,i-1)]).normalized;
                Vector3 d = Vector3.Cross(Vector3.up,tangent) * (width*.5f);
                int a = vertices.Count;
                vertices.Add(line[i]-d);
                vertices.Add(line[i]+d);
                if (i == 0) continue;
                triangles.Add(a-2); triangles.Add(a); triangles.Add(a+1);
                triangles.Add(a-2); triangles.Add(a+1); triangles.Add(a-1);
            }
        }

        public void Curve(Func<float,Vector3> point, float width, int steps)
        {
            var line = new Vector3[steps+1];
            for (int i = 0; i <= steps; ++i) line[i] = point(i/(float)steps);
            Stroke(width,line);
        }

        public void Arc(float radius, float width, float start = 0, float end = 360,
            Vector3 centre = default, int steps = 112) =>
            Curve(t => centre + Rad(Mathf.Lerp(start,end,t),radius),width,steps);

        public void Ticks(float radius, float length, float width, int count, int interval = 1,
            Vector3 centre = default, float offset = 0)
        {
            for (int i = 0; i < count; ++i)
            {
                float a = i * 360f/count + offset;
                bool strong = i % interval == 0;
                Stroke(strong?width*1.55f:width, centre+Rad(a,radius-(strong?1.65f:1f)*length), centre+Rad(a,radius));
            }
        }

        public void Rosette(float radius, float amplitude, int lobes, int threads, float width, float phase = 0)
        {
            for (int i = 0; i < threads; ++i)
            {
                float a = i * 2*Mathf.PI/threads+phase;
                Curve(t => Rad(t*360,radius+amplitude*Mathf.Cos(t*2*Mathf.PI*lobes+a)),width,Mathf.Max(110,lobes*9));
            }
        }

        public void Frame(float w, float h, float corner, float weight, bool dashed = false)
        {
            var line = new List<Vector3>();
            for (int i = 0; i < 4; ++i)
            {
                var m = new Vector3(i < 2 ? w*.5f-corner : corner-w*.5f, 0,
                                     i == 0 || i == 3 ? h*.5f-corner : corner-h*.5f);
                for (int j = 0; j <= 10; j++) line.Add(m + Rad(i*90+j*9,corner));
            }
            line.Add(line[0]);
            if (!dashed) Stroke(weight,line.ToArray());
            else
            {
                float skip = 0;
                for (int i = 1; i < line.Count; ++i)
                {
                    Vector3 a = line[i-1], dir = (line[i]-a).normalized;
                    float length = Vector3.Distance(a,line[i]);
                    for (; skip < length; skip += .079f)
                        Stroke(weight,a+dir*skip,a+dir*(skip+.048f));
                    skip -= length;
                }
            }
        }

        public Mesh Finish()
        {
            Mesh mesh = new Mesh { indexFormat = vertices.Count > 65534 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    internal sealed partial class WorkshopBuilder
    {
        Transform Engrave(Transform origin, string id, string mat, Vector3 point, Action<Engraver> draw,
            Vector3 rotation = default)
        {
            Mesh mesh = Shape("Engraving " + id,() =>
            {
                var pen = new Engraver();
                draw(pen);
                return pen.Finish();
            });
            Transform t = Draw(origin,id,mesh,mat,point,rotation);
            t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        // Flatten only explicitly static decorations. Moving and selectable pieces
        // retain their own transforms, colliders, and material property blocks.
        void Fuse(Transform group, string key)
        {
            var leaves = group.GetComponentsInChildren<MeshFilter>()
                .Where(f => f.sharedMesh && !f.GetComponentInParent<TMPro.TMP_Text>()).ToArray();
            foreach (var set in leaves.GroupBy(m => m.GetComponent<MeshRenderer>().sharedMaterial))
            {
                Material material = set.Key;
                var instances = set.Select(m => new CombineInstance { mesh = m.sharedMesh,
                    transform = group.worldToLocalMatrix * m.transform.localToWorldMatrix }).ToArray();
                Mesh combined = Shape("Fused " + key + " " + material.name,() =>
                {
                    var result = new Mesh();
                    if (instances.Sum(item => item.mesh.vertexCount) > 65500) result.indexFormat = IndexFormat.UInt32;
                    result.CombineMeshes(instances,true,true,false);
                    result.RecalculateBounds();
                    return result;
                });
                Draw(group, material.name,combined,material.name);
            }
            foreach (var source in leaves)
            {
                if (!source) continue;
                if (source.transform.childCount == 0) Object.DestroyImmediate(source.gameObject);
                else
                {
                    Object.DestroyImmediate(source.GetComponent<MeshRenderer>());
                    Object.DestroyImmediate(source);
                }
            }
        }

        Transform Spun(Transform p, string key, string mat, Vector3 position, float[] section, Vector3 rotation = default, int n = 64)
        {
            return Draw(p,key,Shape("Turned " + key,() =>
            {
                var curve = new Vector2[section.Length/2];
                for (int i = 0; i < section.Length; i += 2) curve[i/2] = new Vector2(section[i],section[i+1]);
                return WatchMeshes.Lathe(n,curve);
            }),mat,position,rotation);
        }

        Transform Rod(Transform p, string key, string mat, float radius, params Vector3[] points) =>
            Draw(p,key,Shape("Rod " + key,() => WatchMeshes.Tube(points,radius,8)),mat);
    }
}
