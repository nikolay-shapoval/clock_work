using UnityEngine;

namespace LastMinute
{
    public sealed partial class ShiftController
    {
        static bool Row(Part id) => id >= Part.Row1 && id <= Part.Row5;
        static bool Box(Part id) => id >= Part.Box1 && id <= Part.Box5;
        static bool DrawerFace(Part id) => id >= Part.Springs && id <= Part.Glass;
        static bool Recess(Part id) => id >= Part.PinSupply && id <= Part.GlassSupply;
        static bool Paper(Part id) => id == Part.Pen || id == Part.Ledger || Row(id);
        bool HandsFull => hand.Busy || Kit && Kit.Holding || opening.remote.Held;
        bool gesture, sweeping, usedBack;
        public bool CanPan => cameraRig.Narrow && !HandsFull && !Motion && !gesture &&
            (!opening.Serving && DeskView || VisitorProps && cameraRig.Mode == ViewMode.Counter);
        public bool CameraBackSuggested
        {
            get
            {
                if (opening.Waiting) return cameraRig.Mode != ViewMode.Room ||
                    cameraRig.Narrow && Mathf.Abs(cameraRig.Look) > .1f;
                var drawer = Active?.Required ?? Drawer.None;
                if (drawer == Drawer.None || opening.Serving || cabinet.Looking || cabinet.Busy) return false;
                Vector3 p = scene.view.WorldToViewportPoint(cabinet.slots[(int)drawer].face.Centre);
                return !DeskView || p.z <= 0 || p.x < .04f || p.x > .96f || p.y < .04f || p.y > .96f;
            }
        }

        void ViewGesture(PointerFrame input)
        {
            if (!CanPan || !input.Held) { sweeping = false; return; }
            // Swipe over unoccupied wall or wood. Parts, knobs and tools keep
            // their own gestures. Edge chevrons provide a single-tap alternative.
            if (input.Down)
                sweeping = Focus == Part.None && (input.Position.y > Screen.height*.70f ||
                    input.Position.y < Screen.height*.23f || !Storage.Pocket);
            else if (sweeping) cameraRig.Swipe(input.Delta.x);
        }

        static bool DeskProp(Part id) => id == Part.Coffee || id == Part.Ashtray || id == Part.LampSwitch ||
            TelevisionControls.IsControl(id) || RemoteController.IsRemote(id) || RadioController.IsControl(id);

        bool VisitorProps => opening.Serving && !opening.Catching &&
            opening.Stage != VisitStage.Windup && opening.Stage != VisitStage.Flight &&
            cameraRig.Mode != ViewMode.Ledger;

        bool MayTouch(Part id)
        {
            if (opening.Catching) return id == Part.Watch;
            if (opening.Serving)
            {
                if (VisitorProps && DeskProp(id)) return true;
                if (id == Part.Customer) return cameraRig.Mode != ViewMode.Ledger && (opening.Choosing ||
                    opening.Stage == VisitStage.Offer || opening.Stage == VisitStage.Payment);
                if (id == Part.Offer) return opening.Stage == VisitStage.Offer || opening.Choosing && !ledger.Open ||
                    opening.ConfirmingPayment;
                if (id == Part.Banknotes) return opening.Stage == VisitStage.Payment;
                if (opening.Choosing)
                {
                    if (ledger.Open) return Row(id) || id == Part.Ledger || id == Part.MatEdge;
                    return id == Part.Pen || id == Part.Ledger || Box(id);
                }
                return false;
            }
            if (cabinet.Looking)
                return DrawerFace(id) || Recess(id) && (int)cabinet.Open == id-Part.PinSupply || id == Part.MatEdge;
            if (ledger.Open) return Paper(id) || id == Part.MatEdge;
            if (cameraRig.Mode == ViewMode.Boxes) return Box(id) || id == Part.MatEdge;
            if (id == Part.MatEdge) return true;
            if (gesture || repair.Coffee.Drinking) return false;
            if (id == Part.Handle) return opening.Waiting && DeskView;
            if (id == Part.Pen || id == Part.Ledger || Box(id) || DrawerFace(id)) return DeskView && !HandsFull;
            // Include the pocket repair's actual hit targets before considering the
            // mat rim. An instrument can extend over that rim in the seated view.
            if (Storage.Pocket) return repair.MayPick(id);
            if (id == Part.Tray) return Kit && Kit.Accepts(id);
            if (Kit && Kit.Holding && WorkshopText.Tool(id)) return false;
            if (id >= Part.Workpiece)
            {
                if (!Kit || Kit.Locked) return false;
                if (id == Part.Workpiece) return !Kit.Holding;
                return Kit.Accepts(id);
            }
            if (id == Part.Driver || id == Part.Tweezers && Kit) return id != hand.Tool;
            if (id == Part.Key && Kit && Kit.RequiredTool == Part.Key) return id != hand.Tool;
            if (id == Part.LampSwitch || id == Part.Coffee || id == Part.Ashtray || RadioController.IsControl(id))
                return !hand.Busy && DeskView;
            return !hand.Busy && cameraRig.Mode == ViewMode.Room &&
                (TelevisionControls.IsControl(id) || RemoteController.IsRemote(id));
        }

        bool Edge(Vector2 position)
        {
            if (Focus != Part.None && Focus != Part.MatEdge) return false;
            if (cameraRig.Mode == ViewMode.Ledger || cameraRig.Mode == ViewMode.Boxes || cabinet.Looking)
                return Focus == Part.None || Focus == Part.MatEdge;
            Vector3 p = scene.OnPlane(position,.067f);
            float x = Mathf.Abs(p.x), z = Mathf.Abs(p.z);
            return x < 3.28f && z < 2.03f && (x >= 2.95f || z >= 1.67f) ||
                (cameraRig.Inspecting || cameraRig.Mode == ViewMode.Work) && position.y < Screen.height*.055f;
        }

        bool TouchFurniture(PointerFrame input)
        {
            if (input.RightDown)
            {
                usedBack = false;
                if (opening.Waiting)
                {
                    Storage.SaveView();
                    repair.Cancel();
                    if (Kit && Kit.Holding) Kit.PutBack();
                    Storage.Suspend();
                    cabinet.Close(false);
                    cabinet.Forget();
                    cameraRig.To(ViewMode.Room);
                    cameraRig.LookTo(0);
                    usedBack = !input.RightUp;
                    return true;
                }
                // The right button always puts an empty tool down, even during
                // a scrape or screw gesture. Only a carried part needs right-drag rotation.
                if (hand.Tool != Part.None && hand.Payload == Part.None && (!Kit || !Kit.Holding))
                {
                    if (Kit is DigitalRepair digital) digital.Suspend();
                    repair.Cancel();
                    usedBack = !input.RightUp;
                    return true;
                }
            }
            if (usedBack)
            {
                bool consume = input.RightHeld || input.RightUp;
                if (!input.RightHeld) usedBack = false;
                if (consume) return true;
            }
            if (gesture) return false;
            bool left = input.Down;
            bool back = input.RightUp;
            bool edge = left && Edge(input.Position);
            if (opening.Waiting && (input.Activate || left && Focus == Part.Handle) &&
                !repair.Coffee.Drinking && !hand.Busy && (!Kit || !Kit.Holding))
            {
                if (cameraRig.Mode != ViewMode.Room) Storage.SaveView();
                cabinet.Close(false);
                cabinet.Forget();
                opening.Open();
                return true;
            }
            if (cabinet.Looking || ledger.Open || cameraRig.Mode == ViewMode.Boxes)
            {
                if (back || edge)
                {
                    if (cabinet.Looking) cabinet.Close();
                    else Storage.RestoreView();
                    return true;
                }
                if (left)
                {
                    if (DrawerFace(Focus)) cabinet.Toggle((Drawer)(Focus-Part.Springs));
                    else if (Recess(Focus)) cabinet.Take(Active,scene);
                    else if (Box(Focus) || Row(Focus)) Choose(Box(Focus) ? Focus-Part.Box1 : Focus-Part.Row1);
                    else if (Focus == Part.Pen || Focus == Part.Ledger) Storage.RestoreView();
                }
                return true;
            }
            if (edge || back && !Storage.Pocket)
            {
                if (Kit && Kit.Holding) Kit.PutBack();
                else if (HandsFull || repair.Coffee.Drinking) repair.PutBack();
                else
                {
                    Storage.SaveView();
                    Storage.Suspend();
                    cameraRig.To(edge ? (cameraRig.Mode == ViewMode.Room ? ViewMode.Bench : ViewMode.Room) :
                        cameraRig.Mode == ViewMode.Bench ? ViewMode.Room : ViewMode.Bench);
                }
                return true;
            }
            if (left && !HandsFull && (Box(Focus) || Paper(Focus) || DrawerFace(Focus)))
            {
                Storage.SaveView();
                Storage.Suspend();
                if (Paper(Focus)) ledger.Look();
                else if (DrawerFace(Focus)) cabinet.Toggle((Drawer)(Focus-Part.Springs));
                else
                {
                    int i = Focus-Part.Box1;
                    if (i < Day.Orders.Count && Day.Orders[i].Recorded && !Day.Orders[i].Delivered) Choose(i);
                    else cameraRig.To(ViewMode.Boxes);
                }
                return true;
            }
            return Storage.Pocket && !HandsFull && !input.RightDown && !input.RightHeld && !input.RightUp &&
                (Focus == Part.MatEdge || Focus == Part.Handle || Paper(Focus) || DrawerFace(Focus) || Box(Focus));
        }

        void Choose(int slot)
        {
            if (slot >= Day.Orders.Count) return;
            var order = Day.Orders[slot];
            if (!order.Recorded || order.Delivered) return;
            if (order.Ready) { cameraRig.To(ViewMode.Boxes); return; }
            cabinet.Forget();
            Storage.SwitchTo(order);
        }

        void Workbench(PointerFrame input, float dt)
        {
            if (input.RightDown && (opening.remote.Held || repair.Coffee.Drinking))
            {
                usedBack = true;
                repair.Cancel();
                return;
            }
            if (Kit)
            {
                if (input.Scroll != 0) cameraRig.Scroll(input.Scroll);
                cabinet.Seek(Active,!input.Held && !Kit.Locked && !Kit.Holding);
            }
            if (input.Down)
            {
                if (Focus == Part.Driver || Focus == Part.Tweezers || Focus == Part.Key) hand.Equip(Focus);
            }
            TouchDeskProps(input,dt);
            repair.Scratches.Scrape(input,scene,hand,Focus,dt);
        }

        bool TouchDeskProps(PointerFrame input,float dt)
        {
            if (input.Down)
            {
                if (Focus == Part.Coffee) repair.Coffee.Drink();
                if (Focus == Part.LampSwitch) repair.Lamp.Toggle();
                if (Focus == Part.Ashtray) opening.ashtray.Extinguish();
            }
            if (RadioController.IsControl(Focus)) repair.Radio.Touch(Focus,input,scene.DirectTouch);
            bool television = repair.TVControls.Touch(input,Focus,scene.view);
            opening.remote.Step(input,scene.view,Focus,dt);
            return television || DeskProp(Focus);
        }

        bool VisitorDesk(PointerFrame input,float dt)
        {
            if (!VisitorProps)
            {
                if (cameraRig.Mode == ViewMode.Ledger && !opening.Catching)
                {
                    if (opening.remote.Held) opening.remote.PutAway();
                    if (repair.Coffee.Drinking) repair.Coffee.SetDown();
                }
                return false;
            }
            if (input.RightDown && (opening.remote.Held || repair.Coffee.Drinking))
            {
                repair.Cancel();
                usedBack = !input.RightUp;
                return true;
            }
            if (usedBack)
            {
                bool consume = input.RightHeld || input.RightUp;
                if (!input.RightHeld) usedBack = false;
                if (consume) return true;
            }
            // Accepting the customer's item ends the optional sip or remote hold.
            if (input.Down && (Focus == Part.Offer || Focus == Part.Banknotes))
                repair.Coffee.SetDown();
            return TouchDeskProps(input,dt);
        }
    }
}
