using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        readonly Dictionary<Part, Interactable> items = new Dictionary<Part, Interactable>();
        readonly List<SnapPoint> placements = new List<SnapPoint>();
        readonly List<GearController> gears = new List<GearController>();
        readonly List<GameObject> marks = new List<GameObject>();
        GameManager game;
        RepairSequenceController sequence;
        InteractionManager interaction;
        ToolController tool;
        WorkbenchCameraController camera;
        PocketWatchController watch;
        Transform timepiece, innerCover;
        Transform tray, seats;
        CalibrationUI meter;

        internal void Assemble()
        {
            var root = Group(null, "The Last Minute");
            game = root.gameObject.AddComponent<GameManager>();
            sequence = root.gameObject.AddComponent<RepairSequenceController>();
            interaction = root.gameObject.AddComponent<InteractionManager>();
            tool = root.gameObject.AddComponent<ToolController>();
            tool.scene = interaction;
            game.repair = sequence;
            sequence.hand = tool;
            sequence.scene = interaction;
            SetCamera();
            SetLighting();
            Dust();
            MakeBench();
            MakeTools();
            MakeTray();
            MakeWatch();
            MakeMeter();
            SavePrefab(timepiece, "Watch/Pocket Watch");
            SavePrefab(tray, "Environment/Parts Tray");
            sequence.watch = watch;
            sequence.gauge = meter;
            camera.watch = timepiece;
            interaction.objects = items.Values.OrderBy(x => (int)x.id).ToArray();
            interaction.sockets = placements.ToArray();
            game.ui = MakeInterface();
            sequence.hints = game.ui.hints.GetComponent<HintUI>();
            SavePrefab(game.ui.transform, "UI/Workshop Interface");
        }

        static void SavePrefab(Transform root, string relative)
        {
            string path = Root + "/Prefabs/" + relative + ".prefab";
            PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, path, InteractionMode.AutomatedAction, out bool ok);
            if (!ok) throw new System.InvalidOperationException("Could not save " + path);
        }

        void SetCamera()
        {
            Transform t = Group(null, "Seated view");
            t.tag = "MainCamera";
            camera = t.gameObject.AddComponent<WorkbenchCameraController>();
            var lens = t.gameObject.AddComponent<Camera>();
            t.gameObject.AddComponent<AudioListener>();
            camera.lens = lens;
            sequence.cameraRig = camera;
            interaction.view = lens;
            lens.fieldOfView = 36;
            lens.nearClipPlane = .065f;
            lens.farClipPlane = 35;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Colour("35241B");
            lens.allowMSAA = true;
            var extra = lens.GetUniversalAdditionalCameraData();
            extra.requiresColorTexture = true;
            extra.renderShadows = true;
            camera.Step(3, RepairStage.Examine, false, false);
        }

        static Light Lamp(string name, LightType type, Vector3 at, Vector3 rotation, string colour, float intensity)
        {
            var light = Group(null, name, at, rotation).gameObject.AddComponent<Light>();
            light.type = type;
            light.color = Colour(colour);
            light.intensity = intensity;
            return light;
        }

        void SetLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Colour("BDC6CE");
            RenderSettings.ambientEquatorColor = Colour("939492");
            RenderSettings.ambientGroundColor = Colour("786451");
            var window = Lamp("Window light", LightType.Directional, P(-5,7,4), P(51,129,0), "FFF4DD", 1.27f);
            window.shadows = LightShadows.Soft;
            window.shadowStrength = .8f;
            window.shadowBias = .075f;
            window.shadowNormalBias = .18f;
            RenderSettings.sun = window;
            var desk = Lamp("Reading light", LightType.Point, P(1.55f,2.75f,.7f), default, "FFE4B3", 5.3f);
            desk.range = 6;
        }

        // Colliders describe the useful interaction footprint, independent of
        // the many pieces of decorative geometry making up each instrument.
        Interactable Hit(Transform t, Part id, string label, Vector3 centre, Vector3 size,
            int priority = 1, float minimum = 17, Transform target = null, Transform surfaces = null)
        {
            t.gameObject.layer = InteractionManager.InteractionLayer;
            var collider = t.gameObject.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = size;
            collider.center = centre;
            var a = t.gameObject.AddComponent<Interactable>();
            a.contact = collider;
            a.id = id;
            a.label = label;
            a.focus = target ? target : Group(t, "Contact", centre);
            a.minimumRadius = minimum;
            a.priority = priority;
            a.feedback = t.gameObject.AddComponent<HoverFeedback>();
            a.feedback.surfaces = (surfaces ? surfaces : t).GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.GetComponent<MeshFilter>() && !r.GetComponent<TMPro.TMP_Text>()).ToArray();
            items.Add(id, a);
            return a;
        }

        DraggableObject Movable(Interactable item, Transform home, float height, Vector3 grip = default)
        {
            var body = item.gameObject.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;
            body.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ |
                RigidbodyConstraints.FreezeRotation;
            body.mass = .04f;
            var part = item.gameObject.AddComponent<DraggableObject>();
            item.movable = part;
            part.body = body;
            part.home = home;
            part.height = height;
            part.gripEuler = grip;
            part.stop = item.gameObject.AddComponent<SphereCollider>();
            part.stop.radius = .068f;
            part.stop.enabled = false;
            return part;
        }

        SnapPoint Seat(Transform parent, Part carried, Part destination, Vector3 p,
            float reach, float previewSize, float tolerance = 180, float yaw = 0)
        {
            Transform seat = Group(parent, carried + " seat", p, P(0, yaw, 0));
            SnapPoint point = seat.gameObject.AddComponent<SnapPoint>();
            point.seat = seat;
            point.radius = reach;
            point.destination = destination;
            point.accepts = carried;
            point.angleTolerance = tolerance;
            point.preview = Wire(seat, "Seat preview", "Guide", Vector3.up * .075f, previewSize, .009f, 48).gameObject;
            point.preview.SetActive(false);
            placements.Add(point);
            return point;
        }
    }
}
