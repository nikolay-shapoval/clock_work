using UnityEngine;
using UnityEngine.Rendering;

namespace LastMinute
{
    // One dynamic mesh for the whole shift. Each cut has a dark groove and
    // a narrow lip of lighter wood. Reuse the oldest segments when full.
    public sealed class DeskScratchController : MonoBehaviour
    {
        public Material finish;
        public Transform Tip { get; private set; }
        public bool Active { get; private set; }
        public int Marks { get; private set; }
        public event System.Action<Vector3,Vector3> CutMade;
        const int Capacity = 1024;
        readonly Vector3[] vertices = new Vector3[Capacity*6];
        Mesh marks;
        AudioManager sound;
        Vector3 last;
        float speed;
        int next;

        public void Initialize(AudioManager bank)
        {
            sound = bank;
            var obj = new GameObject("Fresh scratches");
            obj.transform.SetParent(transform,false);
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] {finish,finish};
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor",new Color(.285f,.154f,.077f));
            renderer.SetPropertyBlock(tint,0);
            tint.SetColor("_BaseColor",new Color(.92f,.692f,.412f));
            renderer.SetPropertyBlock(tint,1);

            marks = new Mesh {name="Scratch marks"};
            marks.MarkDynamic();
            marks.vertices = vertices;
            var normals = new Vector3[vertices.Length];
            for (int i=0;i<normals.Length;i++) normals[i] = Vector3.up;
            marks.normals = normals;
            marks.subMeshCount = 2;
            var indices = new int[vertices.Length];
            for (int side=0;side<2;side++)
            {
                for (int i=0;i<indices.Length;i+=6)
                {
                    int start = i+side;
                    indices[i] = start;
                    indices[i+1] = start+3;
                    indices[i+2] = start+4;
                    indices[i+3] = start;
                    indices[i+4] = start+4;
                    indices[i+5] = start+1;
                }
                marks.SetTriangles(indices,side,false);
            }
            marks.bounds = new Bounds(Vector3.zero,new Vector3(21,.15f,12));
            obj.AddComponent<MeshFilter>().sharedMesh = marks;
            Tip = new GameObject("Scraping tip").transform;
            Tip.SetParent(transform,false);
        }

        static bool ExposedWood(Vector3 point)
        {
            float x = Mathf.Abs(point.x), z = point.z;
            return x < 10.1f && z > -5.3f && z < 4.9f &&
                (z < -2.05f || (x > 6.7f && z < 1.1f) ||
                 (x > 3.3f && z < -1.6f && z >= -2.05f));
        }

        public bool Scrape(PointerFrame input, InteractionManager scene, ToolController hand, Part focus,float dt)
        {
            if (hand.Tool != Part.Driver || hand.Payload != Part.None || !input.Held ||
                input.RightDown || focus != Part.None)
            {
                Stop();
                return false;
            }
            Vector3 point = scene.OnPlane(input.Position,.006f);
            if (!ExposedWood(point))
            {
                Stop();
                return false;
            }
            Tip.position = point;
            if (!Active)
            {
                Active = true;
                last = point;
                return true;
            }

            float length = Vector3.Distance(last,point);
            float motion = 0;
            // Do not engrave camera drift, pointer warps or a line across the mat.
            if (input.Delta.sqrMagnitude < .0001f || length > 2.4f || !ExposedWood((last+point)*.5f))
                last = point;
            else if (length >= .004f)
            {
                motion = length/Mathf.Max(.001f,dt);
                float width = Mathf.Lerp(.008f,.014f,Mathf.Clamp01(motion/6));
                Cut(last,point,width);
                CutMade?.Invoke(last,point);
                last = point;
            }
            speed = Mathf.Lerp(speed,Mathf.Min(motion,10),1-Mathf.Exp(-dt*38));
            if (speed < .055f) speed = 0;
            sound.ScrapeWood(speed,dt);
            return true;
        }

        public void Stop()
        {
            if (!Active) return;
            Active = false;
            speed = 0;
            sound.ScrapeWood(0,0);
        }

        void Cut(Vector3 a,Vector3 b,float width)
        {
            Vector3 direction = (b-a).normalized;
            Vector3 edge = Vector3.Cross(Vector3.up,direction)*width;
            a -= direction*.003f;
            b += direction*.003f;
            int i = next*6;
            vertices[i] = transform.InverseTransformPoint(a-edge);
            vertices[i+1] = transform.InverseTransformPoint(a+edge*.28f);
            vertices[i+2] = transform.InverseTransformPoint(a+edge);
            vertices[i+3] = transform.InverseTransformPoint(b-edge);
            vertices[i+4] = transform.InverseTransformPoint(b+edge*.28f);
            vertices[i+5] = transform.InverseTransformPoint(b+edge);
            next = (next+1)%Capacity;
            Marks = Mathf.Min(Marks+1,Capacity);
            marks.SetVertices(vertices,0,vertices.Length,MeshUpdateFlags.DontRecalculateBounds);
        }

        void OnDestroy() { if (marks) Destroy(marks); }
    }
}
