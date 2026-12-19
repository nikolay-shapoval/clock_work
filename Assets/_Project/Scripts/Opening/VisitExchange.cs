using UnityEngine;

namespace LastMinute
{
    public sealed partial class OpeningSequenceController
    {
        void Approach()
        {
            if (Pickup)
            {
                if (age > 2.72f) Enter(VisitStage.Select);
                return;
            }
            if (!Order.Pocket)
            {
                if (!spoke && age > .31f)
                {
                    spoke = true;
                    Speak(Profile.complaint,4.52f);
                }
                ShowItem();
                if (age > 3.79f) Enter(VisitStage.Offer);
                return;
            }
            if (!spoke && age > .18f)
            {
                spoke = true;
                Speak(Profile.ask,1.92f,false);
            }
            if (!walletShown && age >= 2.61f)
            {
                walletShown = true;
                Speak(Profile.complaint,3.1f);
                payment.Offer(Profile.price);
            }
            if (walletShown) payment.Step(false);
            if (age > 4.18f) Enter(VisitStage.Payment);
        }

        void ShowItem()
        {
            var kit = Order.Kit;
            var pose = actor.OfferedWatch;
            if (!kit.gameObject.activeSelf)
            {
                kit.Assign(Order);
                kit.gameObject.SetActive(true);
            }
            kit.Present(actor.OfferTime,false);
            kit.transform.SetPositionAndRotation(pose.position,pose.rotation);
            kit.transform.localScale = Vector3.one*actor.OfferedScale;
            scene[Part.Offer].transform.SetPositionAndRotation(pose.position,pose.rotation);
        }

        void HoldTicket()
        {
            var hand = actor.pay.grip;
            book.ticket.SetPositionAndRotation(hand.position,hand.rotation);
        }

        void ClearOffer()
        {
            var target = scene[Part.Offer];
            target.feedback.Prompt = 0;
            target.feedback.Step(false,1);
            target.feedback.surfaces = System.Array.Empty<Renderer>();
            target.transform.localScale = Vector3.one;
        }

        void SetOffer(Transform item, float radius)
        {
            ClearOffer();
            var target = scene[Part.Offer];
            target.minimumRadius = radius;
            target.feedback.surfaces = item.GetComponentsInChildren<MeshRenderer>();
        }

        void Paperwork(PointerFrame input)
        {
            bool click = input.Down;
            bool paper = Focus == Part.Ledger || Focus == Part.Pen;
            bool line = Focus >= Part.Row1 && Focus <= Part.Row5;
            bool box = Focus >= Part.Box1 && Focus <= Part.Box5;
            if (Choosing && (input.RightUp || (click && (Focus == Part.MatEdge || book.Open && Focus == Part.None))))
            {
                repair.cameraRig.To(ViewMode.Counter);
                return;
            }
            switch (Stage)
            {
                case VisitStage.Offer:
                    ShowItem();
                    if (click && Focus == Part.Offer)
                    {
                        ClearOffer();
                        sound.At(VisitSound.Pick,actor.OfferedWatch.position,.79f);
                        storage.Receive(Order);
                        Enter(VisitStage.Taking);
                    }
                    break;
                case VisitStage.Taking:
                    if (!storage.Busy) Enter(VisitStage.Booking);
                    break;
                case VisitStage.Booking:
                    // Taking the watch is the commitment. From here the pen and
                    // conversation advance on their own, even with no more input.
                    if (age >= .81f) Enter(Order.Known ? VisitStage.Write : VisitStage.Ask);
                    break;
                case VisitStage.Answer:
                    if (age >= 1.15f && !book.OnPage) book.Look();
                    if (age >= 2.21f) Enter(VisitStage.Write);
                    break;
                case VisitStage.Ask:
                    if (age >= 1.65f) Enter(VisitStage.Answer);
                    break;
                case VisitStage.Write:
                    if (!book.Writing) Enter(VisitStage.Receipt);
                    break;
                case VisitStage.Receipt:
                    if (!Order.Pocket)
                    {
                        if (age > .57f) repair.cameraRig.To(ViewMode.Counter);
                        book.PassReceipt((age-.69f)/.92f,actor.pay.grip);
                    }
                    if (age >= (Order.Pocket ? .97f : 3.61f)) Enter(VisitStage.Leaving);
                    break;
                case VisitStage.Select:
                    if (!click) return;
                    if (paper || line && !book.Open) { book.Look(); return; }
                    if (Focus == Part.Offer)
                    {
                        Chosen = Order.Slot;
                        Enter(VisitStage.Place);
                    }
                    else if (box || line)
                    {
                        int slot = box ? Focus-Part.Box1 : Focus-Part.Row1;
                        if (slot == Order.Slot && Order.Ready)
                        {
                            Chosen = slot;
                            if (box) Enter(VisitStage.Place);
                            else repair.cameraRig.To(ViewMode.Boxes);
                        }
                        else
                        {
                            Chosen = -1;
                            Speak(new Line($"У меня номер {Order.Number}.",$"Mine’s number {Order.Number}."),2.72f);
                        }
                    }
                    break;
                case VisitStage.Place:
                    if (storage.Busy || age < .63f) break;
                    book.ticket.gameObject.SetActive(false);
                    if (Order.Paid) Enter(VisitStage.Thanks);
                    else
                    {
                        sound.Play(VisitSound.SlipPaper,.46f);
                        payment.Offer(Profile.price);
                        Enter(VisitStage.Payment);
                    }
                    break;
                case VisitStage.Thanks:
                    HandBack();
                    if (age > 3.82f) Enter(VisitStage.Leaving);
                    break;
                case VisitStage.Leaving:
                    if (shutting || Order.Pocket && !Pickup)
                    {
                        if (age > (Order.Pocket && !Pickup ? .88f : 2.05f) && !storage.Busy)
                            Enter(VisitStage.Done);
                        break;
                    }
                    if (Pickup) HandBack();
                    else book.PassReceipt(1,actor.pay.grip);
                    if (age > 1.27f)
                    {
                        shutting = true;
                        actor.gameObject.SetActive(false);
                        if (Pickup) storage.Model(Order).gameObject.SetActive(false);
                        else FileAndStore();
                        hatch.Shut();
                    }
                    break;
            }
        }

        void FileAndStore()
        {
            book.File();
            storage.Admit(Order);
        }

        void HandBack()
        {
            var root = storage.Model(Order);
            float time = actor.ReceivedTime;
            float across = Mathf.SmoothStep(0,1,time/.85f);
            float lift = Mathf.SmoothStep(0,1,(time-.85f)/(VisitorController.ReturnTravel-.85f));
            var pose = actor.ReturnedWatch;
            // Raise the watch inside the shop before carrying it across the sill.
            var approach = new Vector3(.82f,4.58f,3.35f);
            var position = Vector3.Lerp(handoffPosition,approach,across);
            position.y += .33f*Mathf.Sin(across*Mathf.PI);
            position = Vector3.Lerp(position,pose.position,lift);
            root.SetPositionAndRotation(position,Quaternion.Slerp(handoffRotation,pose.rotation,lift));
            root.localScale = Vector3.Lerp(handoffScale,Vector3.one*.46f,lift);
            if (Order.Kit) Order.Kit.Present(time,true);
            else repair.PresentRunning(time-VisitorController.ReturnTravel);
        }
    }
}
