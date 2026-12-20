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

        struct Reflection
        {
            public MeshRenderer Surface;
            public Transform Part;
            public float Age, Duration, Radius, Strength;
        }
        struct Mark
        {
            public MeshRenderer Surface;
            public Transform Part;
            public Vector3 Point;
            public Quaternion Direction;
            public float Age, Length;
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
        public void Glint(Transform part, float radius, float duration = .24f, float delay = 0, float strength = 1)
        {
            part.GetComponentsInChildren(false,faces);
            foreach (var face in faces)
            {
                if (!face.sharedMaterial || !face.sharedMaterial.HasProperty(Origin)) continue;
                var value = new Reflection { Surface=face, Part=part, Radius=radius, Duration=duration,
                    Age=-delay, Strength=strength };
                int index = reflections.Count-1;
                while (index >= 0 && reflections[index].Surface != face) index--;
                if (index >= 0) reflections[index] = value;
                else reflections.Add(value);
            }
            faces.Clear();
        }

        public void Snap(Transform part, Vector3 point, Vector3 outward, float length = .16f)
        {
            ref Mark mark = ref marks[next];
            next = (next+1)%marks.Length;
            mark.Part = part;
            mark.Point = point;
            mark.Direction = Quaternion.LookRotation(outward,Vector3.up);
            mark.Length = length;
            mark.Age = 0;
            mark.Surface.enabled = true;
        }

        public void Fastener(Transform screw, bool tightened)
        {
            Glint(screw,.084f,.16f);
            if (tightened) Snap(screw,new Vector3(-.064f,.037f,.031f),new Vector3(-1,0,.52f),.14f);
        }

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
                    block.SetVector(Sweep,new Vector4(axis.x,axis.y,axis.z,t*2.42f-1.16f));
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
                pose.SetPositionAndRotation(part.TransformPoint(mark.Point),part.rotation*mark.Direction);
                pose.localScale = Vector3.one*(mark.Length*Mathf.Abs(part.lossyScale.x));
                block.Clear();
                block.SetFloat(Life,mark.Age/.19f);
                mark.Surface.SetPropertyBlock(block);
                mark.Age += dt;
            }
        }
    }
}
