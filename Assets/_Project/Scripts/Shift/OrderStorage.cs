using UnityEngine;

namespace LastMinute
{
    /// <summary>A watch has one model for the entire shift. Moving its root keeps the
    /// fitted parts together. Detached components are made visible only on its turn.</summary>
    public sealed class OrderStorage
    {
        readonly GameManager manager;
        readonly OrderLedger book;
        readonly RepairSequenceController repair;
        readonly WorkbenchCameraController camera;
        readonly Transform pocket, pocketParts;
        readonly Vector3 mat;
        readonly Quaternion flat;
        readonly Part[] detachable = { Part.LeftScrew,Part.RightScrew,Part.Bridge,Part.DamagedGear,Part.SpareGear };
        readonly Carry outgoing = new Carry(), incoming = new Carry();
        readonly Carry stow = new Carry(), unpack = new Carry();
        readonly Renderer[][] boxSurfaces;
        readonly WorkOrder[] highlighted;
        float elapsed, delay;
        bool switching;
        public WorkOrder Active { get; private set; }
        public bool Busy => switching || outgoing.item || incoming.item || stow.item || unpack.item;
        public bool Pocket => Active != null && Active.Pocket;
        public RepairKit Kit => Active?.Kit;

        sealed class Carry
        {
            public Transform item;
            Vector3 from, start, to, end;
            Quaternion a, b;
            float lift;

            public void Start(Transform model, Vector3 destination, Quaternion rotation, float scale, float arc)
            {
                item = model;
                from = item.position;
                start = item.localScale;
                a = item.rotation;
                to = destination;
                end = Vector3.one * scale;
                b = rotation;
                lift = arc;
            }

            public void Move(float progress)
            {
                if (!item || progress < 0) return;
                float t = Mathf.SmoothStep(0,1,progress);
                Vector3 p = Vector3.Lerp(from,to,t) + Vector3.up*(Mathf.Sin(Mathf.PI*t)*lift);
                item.SetPositionAndRotation(p,Quaternion.Slerp(a,b,t));
                item.localScale = Vector3.Lerp(start,end,t);
                if (progress >= 1)
                {
                    item.position = to;
                    item = null;
                }
            }
        }

        public OrderStorage(GameManager game, OrderLedger ledger)
        {
            manager = game;
            repair = game.repair;
            camera = repair.cameraRig;
            pocket = repair.watch.transform;
            pocketParts = new GameObject("Pocket watch parts").transform;
            pocketParts.SetParent(game.shift.transform,false);
            mat = pocket.position;
            flat = pocket.rotation;
            book = ledger;
            boxSurfaces = new Renderer[ledger.rows.Length][];
            highlighted = new WorkOrder[ledger.rows.Length];
            for (int i=0;i<boxSurfaces.Length;i++)
                boxSurfaces[i] = ledger.rows[i].box.feedback.surfaces;
        }

        public Transform Model(WorkOrder order) => order.Pocket ? pocket : order.Kit.transform;

        public void ShowQueue(bool visible, float pulse)
        {
            var orders = manager.shift.Day.Orders;
            for (int i=0;i<highlighted.Length;i++)
            {
                var order = i < orders.Count ? orders[i] : null;
                var next = visible && order != null && order != Active && order.Recorded && !order.Ready ?
                    order : null;
                var feedback = book.rows[i].box.feedback;
                if (highlighted[i] != next)
                {
                    feedback.Prompt = 0;
                    feedback.Step(false,1);
                    highlighted[i] = next;
                    feedback.surfaces = next == null ? boxSurfaces[i] : Model(next).GetComponentsInChildren<MeshRenderer>();
                }
                feedback.Prompt = next != null ? pulse : 0;
            }
        }

        public void Transport(WorkOrder order, Vector3 target, Quaternion rotation, float scale, float lift = .75f)
        {
            elapsed = delay = 0;
            incoming.Start(Model(order),target,rotation,scale,lift);
        }

        public void Receive(WorkOrder order) =>
            Transport(order,book.Landing,Quaternion.identity,.46f);

        void Pack(WorkOrder order)
        {
            float scale = order.Pocket ? .28f : order.Client == Client.Astafiy ? .31f : .226f;
            Vector3 point = book.Rest(order);
            if (order.Pocket && repair.watch.lid.Open)
            {
                if (order.Ready) repair.watch.lid.hinge.localRotation = Quaternion.identity;
                else { scale = .168f; point.x += .13f; }
            }
            outgoing.Start(Model(order),point,Quaternion.Euler(0,8,0),scale,1.31f);
        }

        public void Admit(WorkOrder order)
        {
            if (order.Pocket) manager.opening.delivery.ClearDebris();
            if (Active == null) SwitchTo(order);
            else
            {
                Pack(order);
                elapsed = 0;
                camera.To(ViewMode.Bench);
            }
        }

        public void SaveView()
        {
            if (Active == null || camera.Mode == ViewMode.Ledger || camera.Mode == ViewMode.Boxes ||
                camera.Mode == ViewMode.Counter || camera.Mode == ViewMode.Cabinet) return;
            if (camera.AtBench && (Active.View == ViewMode.Watch || Active.View == ViewMode.Work)) return;
            Active.View = camera.Mode == ViewMode.Room ? ViewMode.Bench : camera.Mode;
            Active.Zoom = camera.Zoom;
        }

        public void RestoreView()
        {
            if (Active == null) { camera.To(ViewMode.Room); return; }
            camera.Restore(Active.View,Active.Zoom);
        }

        public void Suspend()
        {
            if (Kit) Kit.Suspend();
        }

        void PocketExtras(bool active)
        {
            foreach (var id in detachable)
            {
                var t = repair.scene[id].transform;
                if (t.IsChildOf(repair.scene[Part.Tray].transform)) t.gameObject.SetActive(active);
            }
            if (!active) repair.gauge.instrument.SetActive(false);
            var glass = repair.Crystal.Spare.transform;
            if (glass.IsChildOf(repair.Crystal.StockRest)) glass.gameObject.SetActive(active);
        }

        Transform LooseSet(WorkOrder order) => order.Pocket ? pocketParts : order.Kit.loose;

        void StowParts(WorkOrder order)
        {
            if (order.Ready) return;
            Transform pieces = LooseSet(order);
            if (order.Pocket)
            {
                foreach (var id in detachable)
                {
                    var item = repair.scene[id].movable;
                    if (item.transform.IsChildOf(repair.scene[Part.Tray].transform))
                    {
                        item.transform.SetParent(pieces,true);
                        item.gameObject.SetActive(true);
                    }
                }
            }
            if (order.Pocket && repair.Crystal.Spare.transform.IsChildOf(repair.Crystal.StockRest))
            {
                var glass = repair.Crystal.Spare.transform;
                glass.SetParent(pieces,true);
                glass.gameObject.SetActive(true);
            }
            pieces.gameObject.SetActive(true);
            // Tray anchors are stored in bench coordinates. Move the entire layout
            // as one insert so individual screw seats and local angles never change.
            const float scale = .127f;
            var centre = new Vector3(2.067f,.218f,.432f);
            var position = book.Rest(order) + new Vector3(-.278f,.014f,0) - centre * scale;
            stow.Start(pieces,position,Quaternion.identity,scale,1.56f);
        }

        void RestoreSeats()
        {
            if (!Pocket) return;
            var glass = repair.Crystal.Spare.transform;
            if (glass.parent == pocketParts)
            {
                glass.SetParent(repair.Crystal.StockRest,false);
                glass.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                glass.localScale = Vector3.one;
            }
            foreach (var id in detachable)
            {
                var item = repair.scene[id].movable;
                if (item.transform.parent != pocketParts) continue;
                item.transform.SetParent(item.home,false);
                item.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                item.transform.localScale = Vector3.one;
            }
        }

        public void SwitchTo(WorkOrder next)
        {
            if (next == Active) { RestoreView(); return; }
            SaveView();
            repair.Cancel();
            repair.hints.HideGuide();
            if (Active != null)
            {
                if (Pocket) PocketExtras(false);
                else Kit.Activate(false);
                StowParts(Active);
                Pack(Active);
            }
            repair.scene.BindKit(null);
            Active = next;
            repair.Crystal.Assign(next != null && next.Pocket ? next : null);
            switching = true;
            elapsed = 0;
            delay = outgoing.item ? .43f : 0;
            camera.To(ViewMode.Bench);
            if (next != null)
            {
                incoming.Start(Model(next),mat,next.Pocket ? flat : Quaternion.identity,1,1.15f);
                var pieces = LooseSet(next);
                if (pieces.localScale.x < .5f) unpack.Start(pieces,Vector3.zero,Quaternion.identity,1,1.36f);
            }
        }

        public void Step(float dt)
        {
            if (!Busy) return;
            elapsed += dt;
            outgoing.Move(elapsed/.77f);
            stow.Move(elapsed/.77f);
            incoming.Move((elapsed-delay)/.79f);
            unpack.Move((elapsed-delay)/.79f);
            if (outgoing.item || incoming.item || stow.item || unpack.item) return;
            manager.opening.sound.Play(VisitSound.SetDown,.52f);
            if (!switching) return;
            switching = false;
            if (Pocket)
            {
                repair.scene.BindKit(new[] { repair.Crystal.Spare });
                RestoreSeats();
                PocketExtras(true);
                repair.watch.inspection.Step(1);
            }
            else if (Kit)
            {
                repair.scene.BindKit(Kit.targets);
                Kit.Activate(true);
            }
            RestoreView();
        }
    }
}
