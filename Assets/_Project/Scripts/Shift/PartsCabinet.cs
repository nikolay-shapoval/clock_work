using System;
using UnityEngine;

namespace LastMinute
{
    /// <summary>One physical part per recess. The model that leaves the drawer is
    /// the one set down in the tray, installed and finally returned to its owner.</summary>
    public sealed class PartsCabinet : MonoBehaviour
    {
        [Serializable]
        public sealed class Slot
        {
            public Interactable face, socket;
            public Transform bed;
            public HoverFeedback knob;
            [NonSerialized] public Transform part;
            [NonSerialized] public Vector3 closed, rest;
            [NonSerialized] public float openness;
            [NonSerialized] public bool spent;
        }

        public Slot[] slots;
        public Drawer Open { get; private set; } = Drawer.None;
        public Drawer Lit { get; private set; } = Drawer.None;
        public bool Busy => flying != null;
        public bool Looking => rig.Mode == ViewMode.Cabinet;
        public bool HasDrawer => Open != Drawer.None || Looking;
        WorkbenchCameraController rig;
        AudioManager sound;
        Transform flying;
        Vector3 start, size, end;
        Quaternion angle, final;
        float age, travel, reject, stockRadius;
        Drawer sought = Drawer.None, moving;
        bool sendingBack, pocketStockFlight, pocketGlassSpent;
        Transform pocketGlass;
        GameManager manager;
        ViewMode previous;
        float zoom;

        public void Initialize(GameManager game, CustomerProfile[] profiles)
        {
            manager = game;
            rig = game.repair.cameraRig;
            sound = game.opening.sound;
            foreach (var slot in slots)
            {
                slot.face.feedback.strength = .36f;
                slot.closed = slot.face.transform.localPosition;
                slot.rest = slot.bed.localPosition;
            }
            foreach (var p in profiles)
            {
                Store(p.supply,p.client == Client.Gagik ? game.repair.scene[Part.SpareGear].transform : p.kit.insert);
                if (p.secondSupply != Drawer.None) Store(p.secondSupply,p.kit.crystal);
            }
            pocketGlass = game.repair.Crystal.Spare.transform;
            StorePocketGlass();
        }

        void StorePocketGlass()
        {
            pocketGlass.GetComponent<Interactable>().contact.enabled = false;
            pocketGlass.SetParent(slots[(int)Drawer.Glass].bed,false);
            pocketGlass.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            pocketGlass.localScale = Vector3.one*.32f;
            pocketGlass.gameObject.SetActive(false);
        }

        bool PocketGlass => manager.shift.Storage?.Active?.Pocket == true;

        void Store(Drawer drawer, Transform part)
        {
            var slot = slots[(int)drawer];
            slot.part = part;
            part.GetComponent<Interactable>().contact.enabled = false;
            part.SetParent(slot.bed,false);
            part.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            part.gameObject.SetActive(true);
        }

        public void Seek(WorkOrder order, bool mayMove)
        {
            var need = order?.Required ?? Drawer.None;
            if (need == Drawer.None) { sought = Drawer.None; return; }
            if (!mayMove || sought == need || Looking || manager.repair.hand.Payload != Part.None ||
                manager.opening.Waiting && rig.Mode == ViewMode.Room) return;
            sought = need;
            previous = rig.Mode;
            zoom = rig.Zoom;
            manager.repair.hand.ReturnAll();
            rig.To(ViewMode.Cabinet);
        }

        public void Forget() => sought = Drawer.None;

        public void Close(bool restore = true)
        {
            if (Open != Drawer.None) sound.At(VisitSound.SlideShut,slots[(int)Open].bed.position,.78f);
            Open = Drawer.None;
            reject = 0;
            if (restore && Looking) rig.To(ViewMode.Bench);
        }

        public void Toggle(Drawer drawer)
        {
            if (Busy) return;
            if (Open == drawer) { Close(Lit == Drawer.None); return; }
            if (sought == Drawer.None && !Looking)
            {
                previous = rig.Mode;
                zoom = rig.Zoom;
            }
            Open = drawer;
            reject = 0;
            rig.To(ViewMode.Cabinet);
            sound.At(VisitSound.Slide,slots[(int)Open].bed.position,.9f);
        }

        public void Take(WorkOrder order, InteractionManager scene)
        {
            if (Busy || Open == Drawer.None) return;
            Slot slot = slots[(int)Open];
            if (slot.openness < .89f) return;
            pocketStockFlight = Open == Drawer.Glass && order != null && order.Pocket;
            bool spent = pocketStockFlight ? pocketGlassSpent : slot.spent;
            sendingBack = spent && order != null && order.ReturnStock(Open,manager.Game.Stage);
            if (!sendingBack && (order == null || spent || !order.Take(Open)))
            {
                reject = .33f;
                sound.At(VisitSound.Reject,slot.bed.position,.65f);
                return;
            }
            moving = Open;
            if (pocketStockFlight) pocketGlassSpent = !sendingBack;
            else slot.spent = !sendingBack;
            flying = pocketStockFlight ? pocketGlass : slot.part;
            stockRadius = order.Pocket ? (pocketStockFlight ? .86f : .235f) : order.Kit.StockRadius(flying);
            flying.gameObject.SetActive(true);
            start = flying.position;
            angle = flying.rotation;
            travel = 0;
            sound.At(VisitSound.SpringPin,start,.7f);
            if (sendingBack)
            {
                flying.GetComponent<Interactable>().contact.enabled = false;
                sought = Drawer.None;
            }
            Transform destination = sendingBack ? slot.bed :
                pocketStockFlight ? manager.repair.Crystal.StockRest :
                order.Pocket ? scene[Part.SpareGear].movable.home : order.Kit.Collect(Open);
            flying.SetParent(destination,true);
            size = flying.localScale;
            end = destination.position;
            final = destination.rotation;
            rig.To(ViewMode.Bench);
        }

        public void Step(float dt, Drawer need)
        {
            age += dt;
            Lit = need;
            reject = Mathf.Max(0,reject-dt);
            float light = .44f + .18f*Mathf.Sin(3.55f*age);
            // Only a deliberate click opens a drawer and enables its stock.
            // The suggested drawer can slide out a little once its neighbour is clear.
            Drawer target = Open != Drawer.None ? Open : need;
            bool clear = true;
            for (int i=0;i<slots.Length;i++)
                if (i != (int)target && slots[i].openness > .05f) clear = false;
            for (int i=0;i<slots.Length;i++)
            {
                Slot slot = slots[i];
                bool chosen = (int)Open == i;
                bool pocket = i == (int)Drawer.Glass && PocketGlass;
                bool lit = i == (int)need && !(pocket ? pocketGlassSpent : slot.spent) && !Busy;
                if (i == (int)Drawer.Glass && !Busy)
                {
                    if (slot.part.parent == slot.bed) slot.part.gameObject.SetActive(!slot.spent && !pocket);
                    if (pocketGlass.parent == slot.bed) pocketGlass.gameObject.SetActive(!pocketGlassSpent && pocket);
                }
                bool suggest = lit && Open == Drawer.None && Looking && clear;
                // SmoothStep(.27) is 18% of the full travel.
                float goal = chosen && clear ? 1 : suggest ? .27f : 0;
                slot.openness = Mathf.MoveTowards(slot.openness,goal,dt*(suggest && slot.openness < goal ? .62f : 2.85f));
                float t = Mathf.SmoothStep(0,1,slot.openness);
                slot.face.transform.localPosition = slot.closed + new Vector3(0,i>=3 ? .38f*t*t : 0,-1.03f*t);
                float reveal = chosen ? Mathf.SmoothStep(0,1,(t-.18f)/.82f) : 0;
                slot.face.feedback.Prompt = lit ? light*(1-reveal) : 0;
                slot.knob.Prompt = lit ? light*1.35f*(1-reveal) : 0;
                slot.knob.Step(false,dt);
                // Light the felt beneath even the smallest screw. It remains a
                // clickable recess when empty, so unused stock can be put back.
                slot.socket.feedback.Prompt = lit ? light*reveal : 0;
                slot.bed.localPosition = slot.rest + Vector3.up*(chosen ? .14f*Mathf.Sin(reject*9.52f) : 0);
            }
            if (!Busy) return;
            travel += dt;
            float u = Mathf.SmoothStep(0,1,travel/.94f);
            Vector3 at = Vector3.Lerp(start,end,u);
            at.y += Mathf.Sin(u*Mathf.PI)*1.56f;
            flying.SetPositionAndRotation(at,Quaternion.Slerp(angle,final,u));
            flying.localScale = Vector3.Lerp(size,pocketStockFlight && sendingBack ? Vector3.one*.32f : Vector3.one,u);
            if (!sendingBack && travel > .26f && Open != Drawer.None) Close(false);
            if (u < 1) return;
            flying.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            if (sendingBack)
            {
                if (pocketStockFlight) StorePocketGlass();
                else Store(moving,flying);
                Close(false);
            }
            else
            {
                flying.GetComponent<Interactable>().contact.enabled = true;
                manager.repair.Effects.Glint(flying,stockRadius,.29f,strength:.8f);
            }
            flying = null;
            sound.Play(VisitSound.Clasp,.6f);
            if (!sendingBack) rig.Restore(previous == ViewMode.Room ? ViewMode.Bench : previous,zoom);
            sought = Drawer.None;
        }
    }
}
