using UnityEngine;

namespace LastMinute
{
    /// <summary>A tool and the item at its tip move independently. No parenting to
    /// the camera, so perspective, rotation and a moving camera do not accumulate drift.</summary>
    public sealed class ToolController : MonoBehaviour
    {
        public InteractionManager scene;
        public Part Tool { get; private set; }
        public Part Payload { get; private set; }
        public event System.Action<Part> ToolPicked;
        public bool Busy => Tool != Part.None || Payload != Part.None;
        public Quaternion Orientation { get; private set; }
        public float Roll { get; set; }
        public Transform tongA, tongB;
        readonly System.Collections.Generic.Dictionary<Material,Material> opticalMaterials = new();
        float pressure;
        float yaw;

        public void PrepareLoupe()
        {
            // Draw the metal frame after URP has copied the opaque scene.
            // Otherwise the lens can pick up enlarged fragments of its own rim.
            foreach (var renderer in scene[Part.Loupe].GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i=0;i<materials.Length;i++)
                {
                    var source = materials[i];
                    if (!source || source.renderQueue > (int)UnityEngine.Rendering.RenderQueue.GeometryLast) continue;
                    if (!opticalMaterials.TryGetValue(source,out var frame))
                    {
                        frame = new Material(source) { renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent-10 };
                        opticalMaterials.Add(source,frame);
                    }
                    materials[i] = frame;
                }
                renderer.sharedMaterials = materials;
            }
            // Dial printing and lid inscriptions belong to the optical source
            // as well. Render the world-space ink before the opaque copy.
            foreach (var label in scene[Part.Watch].GetComponentsInChildren<TMPro.TextMeshPro>(true))
            {
                var source = label.fontSharedMaterial;
                if (!source) continue;
                if (!opticalMaterials.TryGetValue(source,out var ink))
                {
                    ink = new Material(source) { renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest+10 };
                    opticalMaterials.Add(source,ink);
                }
                label.fontSharedMaterial = ink;
            }
        }

        void OnDestroy()
        {
            foreach (var material in opticalMaterials.Values) Destroy(material);
        }

        public void Equip(Part id)
        {
            ReturnAll();
            Tool = id;
            Roll = yaw = 0;
            scene[Tool].movable.Grab();
            ToolPicked?.Invoke(Tool);
        }

        public void Lift(Part id)
        {
            Payload = id;
            DraggableObject part = scene[id].movable;
            Orientation = part.home.rotation;
            part.Grab();
        }

        public void Rotate(float degrees)
        {
            if (Payload != Part.None)
                Orientation = Quaternion.AngleAxis(degrees, Vector3.up) * Orientation;
            else if (Tool == Part.Driver || Tool == Part.Key) Roll += degrees;
            else yaw += degrees;
        }

        public void Step(Vector2 screen, Transform locked, SnapPoint preview, float dt,
            bool surfaceContact = false, float lean = 0)
        {
            float grip = Tool == Part.Tweezers && (Payload != Part.None || locked) ? 1f : 0f;
            pressure = Mathf.MoveTowards(pressure, grip, dt * 9);
            if (tongA && tongB)
            {
                tongA.localRotation = Quaternion.Euler(0, -pressure * 2, 0);
                tongB.localRotation = Quaternion.Euler(0, pressure * 2, 0);
            }
            Vector3 tip = default;
            if (Payload != Part.None)
            {
                DraggableObject item = scene[Payload].movable;
                Vector3 target = scene.OnPlane(screen, item.height);
                Quaternion pose = Orientation;
                if (preview)
                {
                    target = preview.Anchor.position + Vector3.up * .105f;
                    if (preview.Aligned(Orientation)) pose = preview.Anchor.rotation;
                }
                item.Follow(target, pose, dt);
                tip = item.transform.position + Vector3.up * .065f;
            }
            if (Tool == Part.None) return;
            DraggableObject tool = scene[Tool].movable;
            if (Payload == Part.None) tip = locked ? locked.position : scene.OnPlane(screen, tool.height);
            Quaternion rotation = Quaternion.AngleAxis(yaw, Vector3.up) *
                                  Quaternion.Euler(tool.gripEuler) * Quaternion.AngleAxis(Roll, Vector3.forward);
            // The handle yields under lateral pressure, pivoting about the fixed tip.
            if (lean != 0) rotation = Quaternion.AngleAxis(-lean,Vector3.forward) * rotation;
            tool.Follow(tip, rotation, dt);
            // A dragged tip has to meet the end of the freshly cut groove.
            if (surfaceContact) tool.transform.position = tip;
        }

        public void Deposit(Transform seat, bool drop = false, System.Action<DraggableObject> contact = null)
        {
            if (Payload == Part.None) return;
            scene[Payload].movable.ReturnTo(seat, drop, contact:contact);
            Payload = Part.None;
            scene.Preview(null);
        }

        public void ReturnAll(bool drop = false)
        {
            if (Payload != Part.None) Deposit(scene[Payload].movable.home, drop);
            if (Tool == Part.None) return;
            var held = scene[Tool].movable;
            held.ReturnTo(held.home);
            Tool = Part.None;
        }
    }
}
