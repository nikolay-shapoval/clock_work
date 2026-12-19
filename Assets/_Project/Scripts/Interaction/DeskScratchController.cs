using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastMinute
{
    // Bounded mesh of short scratches on the exposed wood, kept for the session.
    public sealed class DeskScratchController : MonoBehaviour
    {
        public Material finish;
        public Transform Tip { get; private set; }
        public bool Active { get; private set; }
        public int Marks => vertices.Count/4;
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> indices = new List<int>();
        Mesh marks;
        AudioManager sound;
        Vector3 last;
        float scrapeTimer;
        bool stroke;
        const int MaxSegments = 640;

        public void Initialize(AudioManager bank)
        {
            sound = bank;
            var obj = new GameObject("Fresh scratches");
            obj.transform.SetParent(transform,false);
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            marks = new Mesh {name="Scratch marks"};
            marks.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh = marks;
            Tip = new GameObject("Scraping tip").transform;
            Tip.SetParent(transform,false);
        }

        bool ExposedWood(Vector3 point)
        {
            float x = Mathf.Abs(point.x), z = point.z;
            return x < 10.1f && z > -5.3f && z < 4.9f &&
                (z < -2.05f || (x > 6.7f && z < 1.1f) ||
                 (x > 3.3f && z < -1.6f && z > -2.05f));
        }

        public bool Scrape(PointerFrame input, InteractionManager scene, ToolController hand, Part focus,float dt)
        {
            Active = false;
            scrapeTimer = Mathf.Max(0,scrapeTimer-dt);
            if (hand.Tool != Part.Driver || hand.Payload != Part.None || !input.Held ||
                input.RightDown || focus != Part.None)
            {
                stroke = false;
                return false;
            }
            Vector3 point = scene.OnPlane(input.Position,.006f);
            if (!ExposedWood(point))
            {
                stroke = false;
                return false;
            }
            Active = true;
            Tip.position = point;
            if (stroke)
            {
                Vector3 delta = point-last;
                float length = delta.magnitude;
                if (length > .012f && length < .75f && ExposedWood((last+point)*.5f))
                {
                    AddSegment(last,point);
                    if (scrapeTimer <= 0)
                    {
                        sound.Play(VisitSound.Scrape,.37f);
                        scrapeTimer = .18f;
                    }
                }
            }
            last = point;
            stroke = true;
            return true;
        }

        public void Stop()
        {
            Active = stroke = false;
        }

        void AddSegment(Vector3 a,Vector3 b)
        {
            if (vertices.Count >= MaxSegments*4) return;
            Vector3 edge = Vector3.Cross(Vector3.up,(b-a).normalized)*.007f;
            int i = vertices.Count;
            vertices.Add(transform.InverseTransformPoint(a-edge));
            vertices.Add(transform.InverseTransformPoint(a+edge));
            vertices.Add(transform.InverseTransformPoint(b-edge));
            vertices.Add(transform.InverseTransformPoint(b+edge));
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
            indices.Add(i);indices.Add(i+3);indices.Add(i+1);
            marks.SetVertices(vertices);
            marks.SetTriangles(indices,0);
            marks.RecalculateNormals();
            marks.RecalculateBounds();
        }

        void OnDestroy() { if (marks) Destroy(marks); }
    }
}
