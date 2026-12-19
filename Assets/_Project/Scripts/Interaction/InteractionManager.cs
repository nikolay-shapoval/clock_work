using System;
using UnityEngine;

namespace LastMinute
{
    /// <summary>One physics query per sample, augmented with generous screen-space
    /// targets. Hit filtering is supplied by the current activity.</summary>
    public sealed class InteractionManager : MonoBehaviour
    {
        public Camera view;
        public bool DirectTouch { get; set; }
        public Interactable[] objects;
        public SnapPoint[] sockets;
        readonly RaycastHit[] hits = new RaycastHit[40];
        Interactable[] index;
        SnapPoint visible;
        public const int InteractionLayer = 8;
        public static float UIScale => Mathf.Clamp(Mathf.Min(Screen.height,Screen.width) / 900f, .7f, 2f);

        public void Initialize()
        {
            index = new Interactable[Enum.GetValues(typeof(Part)).Length];
            foreach (var item in objects)
            {
                if (item == null || !item.contact || index[(int)item.id])
                    throw new InvalidOperationException("Missing or duplicate workshop interaction. Regenerate Workshop.");
                index[(int)item.id] = item;
            }
            foreach (var socket in sockets)
                if (socket.preview) socket.preview.SetActive(false);
        }

        public void BindKit(Interactable[] targets)
        {
            for (int i = (int)Part.Workpiece; i < index.Length; i++)
            {
                if (index[i] && index[i].feedback)
                {
                    index[i].feedback.Prompt = 0;
                    index[i].feedback.Step(false,1);
                }
                index[i] = null;
            }
            if (targets == null) return;
            foreach (var target in targets)
            {
                if (target.id < Part.Workpiece || index[(int)target.id])
                    throw new InvalidOperationException("Duplicate workpiece target " + target.id);
                index[(int)target.id] = target;
            }
        }

        public Interactable this[Part id] => index[(int)id];
        public Vector2 Project(Vector3 position) => view.WorldToScreenPoint(position);
        public Vector2 Centre(Part id) => Project(this[id].Centre);

        public Vector3 OnPlane(Vector2 screen, float height)
        {
            Ray ray = view.ScreenPointToRay(screen);
            return ray.GetPoint((height - ray.origin.y) / Mathf.Min(-.01f, ray.direction.y));
        }

        public Interactable Pick(Vector2 screen, Predicate<Part> allowed)
        {
            Physics.SyncTransforms();
            int count = Physics.RaycastNonAlloc(view.ScreenPointToRay(screen), hits, 40,
                1 << InteractionLayer, QueryTriggerInteraction.Collide);
            float score = float.MaxValue;
            Interactable result = null;
            float unit = UIScale;
            float touchRadius = DirectTouch ? Mathf.Clamp(Mathf.Min(Screen.width,Screen.height)*.051f,21,43) : 0;
            foreach (var item in index)
            {
                if (!item || !item.Available || !allowed(item.id)) continue;
                Vector3 centre = view.WorldToScreenPoint(item.Centre);
                if (centre.z <= 0) continue;
                float distance = ((Vector2)centre - screen).magnitude / unit;
                bool hit = distance < item.minimumRadius || item.id != Part.MatEdge && distance*unit < touchRadius;
                for (int j = 0; !hit && j < count; j++) hit = hits[j].collider == item.contact;
                if (!hit) continue;
                // Dense rows of buttons need a nearest-target tie break on a phone.
                // Keep negative priorities behind detailed components on the same body.
                float rank = distance - item.priority * (DirectTouch ? 12 : 25);
                if (rank >= score) continue;
                score = rank;
                result = item;
            }
            return result;
        }

        public SnapPoint Nearest(Part item, Vector2 pointer, Func<Part, Part, bool> allowed)
        {
            SnapPoint best = null;
            float distance = float.MaxValue;
            foreach (var socket in sockets)
            {
                if (!socket.Accepts(item) || !allowed(item, socket.destination)) continue;
                float d = (Project(socket.Anchor.position) - pointer).sqrMagnitude;
                if (d >= distance) continue;
                distance = d;
                best = socket;
            }
            return best;
        }

        public SnapPoint Socket(Part item, Part destination)
        {
            foreach (var socket in sockets)
                if (socket.destination == destination && socket.Accepts(item)) return socket;
            return null;
        }

        public void Preview(SnapPoint next)
        {
            if (visible == next) return;
            if (visible && visible.preview) visible.preview.SetActive(false);
            visible = next;
            if (visible && visible.preview) visible.preview.SetActive(true);
        }

        public void Step(Part hover, float dt)
        {
            foreach (var item in index)
            {
                if (!item) continue;
                if (item.feedback) item.feedback.Step(item.id == hover, dt);
                if (item.movable) item.movable.Step(dt);
            }
        }
    }
}
