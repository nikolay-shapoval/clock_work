using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastMinute
{
    // One clock for the repair bench. Both the metal reflections and the short
    // drawn marks follow their original parts through inspection and camera pans.
    sealed class RepairEffects
    {
        static readonly int Origin = Shader.PropertyToID("_ContactOrigin");
        static readonly int Sweep = Shader.PropertyToID("_ContactSweep");
        static readonly int Life = Shader.PropertyToID("_Life");
        static readonly int Rim = Shader.PropertyToID("_Rim");

        struct Reflection
        {
            public MeshRenderer Surface;
            public Transform Part;
            public float Age, Duration, Radius, Strength;
            public bool Reverse;
        }
        struct Mark
        {
            public MeshRenderer Surface;
            public Transform Part;
            public Vector3 Point;
            public Quaternion Direction;
            public float Age, Length, RimWidth;
        }

        readonly List<MeshRenderer> faces = new(24);
        readonly List<Reflection> reflections = new(36);
        readonly MaterialPropertyBlock block = new();
        readonly Mark[] marks = new Mark[6];
        readonly Mesh quad;
        readonly Material ink;
        int next;

        public RepairEffects(Transform parent)
        {
            var sheet = Resources.Load<Texture2D>("Contact strokes");
            ink = new Material(Resources.Load<Shader>("Contact accent"));
            if (sheet)
            {
                ink.SetTexture("_Sheet",sheet);
                ink.SetFloat("_Drawn",1);
            }
            quad = new Mesh
            {
                name = "Stroke from contact",
                vertices = new[] {new Vector3(-.5f,0,-.03f), new Vector3(.5f,0,-.03f),
                                  new Vector3(-.5f,0,.94f), new Vector3(.5f,0,.94f)},
                triangles = new[] {0,2,1,1,2,3}
            };
            for (int i=0;i<marks.Length;i++)
            {
                var obj = new GameObject("Contact stroke");
                obj.transform.SetParent(parent,false);
                obj.AddComponent<MeshFilter>().sharedMesh = quad;
                var surface = obj.AddComponent<MeshRenderer>();
                surface.shadowCastingMode = ShadowCastingMode.Off;
                surface.receiveShadows = false;
                surface.sharedMaterial = ink;
                surface.enabled = false;
                marks[i].Surface = surface;
            }
        }

        public void Dispose()
        {
            Object.Destroy(quad);
            Object.Destroy(ink);
        }

        // Radius and point are in part space. Only pass a single moving part,
        // never the assembled watch or a tray containing unrelated pieces.
        public void Glint(Transform part, float radius, float duration = .24f, float delay = 0,
            float strength = 1, bool reverse = false)
        {
            part.GetComponentsInChildren(false,faces);
            foreach (var face in faces)
            {
                if (!face.sharedMaterial || !face.sharedMaterial.HasProperty(Origin)) continue;
                var value = new Reflection { Surface=face, Part=part, Radius=radius, Duration=duration,
                    Age=-delay, Strength=strength, Reverse=reverse };
                int index = reflections.Count-1;
                while (index >= 0 && reflections[index].Surface != face) index--;
                if (index >= 0) reflections[index] = value;
                else reflections.Add(value);
            }
            faces.Clear();
        }

        // A softer reflection travels the opposite way when metal or glass leaves its seat.
        public void Lift(Transform part, float radius) =>
            Glint(part,radius,radius > .5f ? .27f : .19f,strength:.74f,reverse:true);

        public void Snap(Transform part, Vector3 point, Vector3 outward, float length = .16f) =>
            Stroke(part,point,Quaternion.LookRotation(outward,Vector3.up),length,0);

        // On a spinning head the reflection follows the axis, not the slot. Keep
        // it on the exposed side of the rim, clear of the screwdriver handle.
        public void Turn(Transform part, float radius, float height, bool clockwise)
        {
            float size = radius / .55f;
            float width = Mathf.Clamp(.005f/size,.009f,.034f);
            Stroke(part,Vector3.up*height,Quaternion.FromToRotation(Vector3.up,part.up),
                size,clockwise ? width : -width);
        }

        void Stroke(Transform part, Vector3 point, Quaternion rotation, float length, float rimWidth)
        {
            ref Mark mark = ref marks[next];
            next = (next+1)%marks.Length;
            mark.Part = part;
            mark.Point = point;
            mark.Direction = rotation;
            mark.Length = length;
            mark.RimWidth = rimWidth;
            mark.Age = 0;
            mark.Surface.enabled = true;
        }

        public void Fastener(Transform screw, bool tightened)
        {
            Glint(screw,.084f,.16f);
            if (tightened) Snap(screw,new Vector3(-.064f,.037f,.031f),new Vector3(-1,0,.52f),.14f);
        }

        public void TrayContact(Transform screw) =>
            Snap(screw,new Vector3(-.069f,.026f,.034f),new Vector3(-1,0,.65f),.105f);

        public void Step(float dt)
        {
            for (int i=reflections.Count-1;i>=0;i--)
            {
                var light = reflections[i];
                light.Age += dt;
                reflections[i] = light;
                if (light.Age < 0) continue;
                var face = light.Surface;
                if (!face) { reflections.RemoveAt(i); continue; }
                // Read back the live hover block so a flash never overwrites a prompt.
                face.GetPropertyBlock(block);
                float t = light.Age/light.Duration;
                var part = light.Part;
                if (t >= 1 || !part || !face.gameObject.activeInHierarchy)
                {
                    block.SetVector(Origin,Vector4.zero);
                    reflections.RemoveAt(i);
                }
                else
                {
                    Vector3 p = part.position;
                    Vector3 axis = part.TransformDirection(new Vector3(.8944f,0,-.4472f)) /
                        Mathf.Max(.001f,light.Radius*Mathf.Abs(part.lossyScale.x));
                    block.SetVector(Origin,new Vector4(p.x,p.y,p.z,light.Strength*Mathf.Sin(Mathf.PI*t)));
                    float travel = light.Reverse ? 1-t : t;
                    block.SetVector(Sweep,new Vector4(axis.x,axis.y,axis.z,travel*2.42f-1.16f));
                }
                face.SetPropertyBlock(block);
            }
            for (int i=0;i<marks.Length;i++)
            {
                ref Mark mark = ref marks[i];
                if (!mark.Surface.enabled) continue;
                var part = mark.Part;
                if (!part || !part.gameObject.activeInHierarchy || mark.Age >= .19f)
                {
                    mark.Surface.enabled = false;
                    mark.Part = null;
                    continue;
                }
                var pose = mark.Surface.transform;
                float t = mark.Age/.19f;
                var orientation = mark.RimWidth == 0 ? part.rotation*mark.Direction :
                    mark.Direction*Quaternion.Euler(0,-90+Mathf.Sign(mark.RimWidth)*(102*t-49),0);
                pose.SetPositionAndRotation(part.TransformPoint(mark.Point),orientation);
                pose.localScale = Vector3.one*(mark.Length*Mathf.Abs(part.lossyScale.x));
                block.Clear();
                block.SetFloat(Life,t);
                block.SetFloat(Rim,mark.RimWidth);
                mark.Surface.SetPropertyBlock(block);
                mark.Age += dt;
            }
        }
    }
}
