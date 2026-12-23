using System;
using TMPro;
using UnityEngine;

namespace LastMinute
{
    /// <summary>The notebook is the only order list. Each slot is backed by its
    /// order, including during a language change or a partially written line.</summary>
    public sealed class OrderLedger : MonoBehaviour
    {
        [Serializable]
        public sealed class Row
        {
            public Interactable paper, box;
            public Transform strike, check, boxTag, boxCheck, rest;
            public TextMeshPro owner, description, repair, cost, paid, boxNumber;
        }

        public Row[] rows;
        public Interactable book, pen;
        public Transform landing;
        public Transform receipt, ticket;
        public TextMeshPro heading, total, number, shop, ticketNumber, signature;
        public Transform tip;
        public bool Writing { get; private set; }
        public bool OnPage => cameraRig.Mode == ViewMode.Ledger;
        public bool Open => OnPage || cameraRig.Mode == ViewMode.Consult;
        public bool Signing => signed && !Finished;
        public bool Finished { get; private set; }
        public bool Poised { get; private set; }
        public Vector3 Landing => landing.position;
        public Vector3 Rest(WorkOrder order) => rows[order.Slot].rest.position;
        public float Elapsed { get; private set; }

        ShiftSchedule schedule;
        WorkbenchCameraController cameraRig;
        AudioManager sound;
        WorkOrder pending;
        Vector3 home, receiptHome;
        Quaternion restAngle, receiptAngle;
        float clock, stroke;
        readonly TextMeshPro[] writingLines = new TextMeshPro[4];
        int writingCount, writingCharacters;
        Vector3 writingOrigin;
        int nextNumber = 48;
        string stubNumber;
        bool signed;
        public void Initialize(ShiftSchedule day, WorkbenchCameraController rig, AudioManager bank)
        {
            schedule = day;
            cameraRig = rig;
            sound = bank;
            home = pen.transform.position;
            restAngle = pen.transform.rotation;
            receiptHome = receipt.position;
            receiptAngle = receipt.rotation;
            ticket.gameObject.SetActive(false);
            WorkshopLanguage.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            WorkshopLanguage.Changed -= Refresh;
            if (schedule == null) return;
            foreach (var order in schedule.Orders) order.Changed -= Refresh;
        }

        public void Invite(WorkOrder order)
        {
            pending = order;
            order.Changed += Refresh;
            Poised = false;
            Elapsed = stroke = 0;
            Refresh();
        }

        public void Look(bool ask = false)
        {
            if (!Open) sound.At(VisitSound.Book,book.Centre,.65f);
            cameraRig.To(ask ? ViewMode.Consult : ViewMode.Ledger);
            Poised = pending != null;
        }

        public void StartWriting()
        {
            if (Writing || pending == null || !pending.Known || pending.Recorded) return;
            Look();
            Writing = true;
            Elapsed = stroke = 0;
            writingOrigin = pen.transform.position;
            sound.At(VisitSound.Ink,book.Centre,.68f);
            Refresh();
        }

        public void File()
        {
            pending = null;
            nextNumber = 48 + schedule.Orders.Count;
            receipt.SetPositionAndRotation(receiptHome,receiptAngle);
            receipt.localScale = Vector3.one;
            Poised = Writing = false;
            Refresh();
        }

        public void Sign()
        {
            Look();
            Writing = signed = true;
            Elapsed = stroke = 0;
            writingOrigin = pen.transform.position;
            sound.At(VisitSound.Ink,book.Centre,.68f);
            Refresh();
        }

        static string TicketLabel(string digits) => (WorkshopLanguage.Russian ? "№ " : "No. ") + digits;

        public void ShowStub(WorkOrder order)
        {
            stubNumber = order.Number;
            ticketNumber.text = TicketLabel(stubNumber);
            ticket.gameObject.SetActive(true);
        }

        public void PassReceipt(float t, Transform hand)
        {
            float u = Mathf.SmoothStep(0,1,t);
            var point = Vector3.Lerp(receiptHome,hand.position,u);
            point.y += Mathf.Sin(Mathf.PI*u)*.94f;
            receipt.SetPositionAndRotation(point,Quaternion.Slerp(receiptAngle,hand.rotation,u));
        }

        public void Step(float dt, bool choosing, int chosen)
        {
            clock += dt;
            float glow = .31f + .165f*Mathf.Cos(clock*4.2f);
            pen.feedback.Prompt = Poised && !Writing ? .1f*glow : 0;
            book.feedback.Prompt = choosing && !Open ? glow*.33f : 0;
            for (int i=0;i<rows.Length;i++)
            {
                Row r = rows[i];
                r.paper.feedback.Prompt = chosen == i ? glow*.75f : 0;
                if (r.strike.gameObject.activeSelf)
                {
                    float scale = Mathf.MoveTowards(r.strike.localScale.x, 1, dt*2.7f);
                    r.strike.localScale = new Vector3(scale,1,1);
                }
            }

            Elapsed += dt;
            bool tracing = Writing;
            Vector3 inkPoint = default;
            if (Writing)
            {
                stroke = Mathf.Clamp01(Elapsed/(Signing ? 1.92f : 3.18f));
                inkPoint = Trace(stroke);
                if (stroke >= 1)
                {
                    if (Signing) Elapsed = 0;
                    Poised = Writing = false;
                }
            }

            if (signed && !Writing && !Finished && Elapsed >= .66f)
            {
                sound.At(VisitSound.BookClose,book.Centre);
                Finished = true;
            }
            Vector3 point = home;
            Quaternion angle = restAngle;
            if (signed && !Writing)
            {
                point = book.transform.TransformPoint(1.217f,.076f,-.932f);
                angle = Quaternion.Euler(0,14,0);
            }
            if ((Poised || tracing) && Open)
            {
                var first = pending != null ? rows[pending.Slot].owner : total;
                point = tracing ? inkPoint : first.transform.TransformPoint(-first.rectTransform.rect.width*.5f,0,0)
                    + Vector3.up*.08f;
                angle = Quaternion.Euler(-47,68+3*Mathf.Sin(stroke*54),3);
            }
            float approach = 1-Mathf.Exp(-dt*(tracing ? 34 : 11));
            pen.transform.SetPositionAndRotation(tracing && Open ? point : Vector3.Lerp(pen.transform.position,point,approach),
                Quaternion.Slerp(pen.transform.rotation,angle,approach));
        }

        static void Set(TextMeshPro label, string value)
        {
            label.text = value;
            label.maxVisibleCharacters = 100;
        }

        // TMP supplies the final positions after kerning, alignment and auto-sizing.
        // The same progress controls both the nib and the letters that appear.
        void PrepareWriting()
        {
            writingCount = writingCharacters = 0;
            void Add(TextMeshPro label)
            {
                if (string.IsNullOrEmpty(label.text)) return;
                label.useMaxVisibleDescender = false;
                label.ForceMeshUpdate();
                if (label.textInfo.characterCount == 0) return;
                writingLines[writingCount++] = label;
                writingCharacters += label.textInfo.characterCount;
            }
            if (signed) Add(total);
            else
            {
                var row = rows[pending.Slot];
                Add(row.owner);
                Add(row.description);
                Add(row.cost);
                Add(row.paid);
            }
        }

        static Vector3 LetterPoint(TextMeshPro label, float portion)
        {
            int count = label.textInfo.characterCount;
            float cursor = Mathf.Clamp01(portion)*count;
            int index = Mathf.Min(Mathf.FloorToInt(cursor),count-1);
            float progress = cursor-index;
            var glyph = label.textInfo.characterInfo[index];
            float x = Mathf.Lerp(glyph.origin,glyph.xAdvance,progress);
            float centre = Mathf.Lerp(glyph.bottomLeft.y,glyph.topRight.y,.53f);
            float y = Mathf.Lerp(glyph.baseLine,centre,Mathf.Sin(progress*Mathf.PI));
            float lift = char.IsWhiteSpace(glyph.character) ? .025f*Mathf.Sin(progress*Mathf.PI) : 0;
            return label.transform.TransformPoint(x,y,0)+Vector3.up*(.006f+lift);
        }

        Vector3 Trace(float progress)
        {
            const float entry = .10f, gap = .055f;
            float writingSpan = 1-entry-gap*Mathf.Max(0,writingCount-1);
            float start = entry;
            Vector3 point = writingOrigin;
            for (int i=0;i<writingCount;i++)
            {
                var label = writingLines[i];
                int characters = label.textInfo.characterCount;
                float duration = writingSpan*characters/Mathf.Max(1,writingCharacters);
                float end = start+duration;
                float portion = Mathf.Clamp01((progress-start)/duration);
                label.maxVisibleCharacters = Mathf.CeilToInt(characters*portion);
                if (progress < start)
                {
                    if (i == 0 || progress >= start-gap)
                    {
                        float travel = i == 0 ? entry : gap;
                        float t = Mathf.SmoothStep(0,1,(progress-start+travel)/travel);
                        point = Vector3.Lerp(point,LetterPoint(label,0),t)
                            + Vector3.up*(.085f*Mathf.Sin(t*Mathf.PI));
                    }
                }
                else point = LetterPoint(label,portion);
                start = end+gap;
            }
            return point;
        }

        void Refresh()
        {
            bool ru = WorkshopLanguage.Russian;
            heading.text = ru ? "Заказы     19.XII.2003" : "Orders     19.XII.2003";
            shop.text = ru ? "РЕМ. ЧАСОВ" : "WATCH REPAIR";
            signature.text = ru ? "Армен, Гюмри" : "Armen, Gyumri";
            number.text = TicketLabel(nextNumber.ToString("000"));
            if (stubNumber != null) ticketNumber.text = TicketLabel(stubNumber);
            for (int i=0; i<rows.Length; i++)
            {
                Row row = rows[i];
                WorkOrder entry = i < schedule.Orders.Count ? schedule.Orders[i] : null;
                bool filled = entry != null && entry.Recorded;
                bool writing = entry != null && entry == pending && Writing;
                bool known = filled || writing;
                Set(row.owner,known ? entry.Number + "   " + entry.Profile.owner.Text : "");
                Set(row.description,known ? entry.Profile.symptom.Text : "");
                string work = filled && entry.Diagnosed ? entry.Profile.work.Text : "";
                if (filled && entry.Client == Client.Seda && entry.Diagnosed && !entry.SecondFault)
                    work = ru ? "Стекло" : "Crystal";
                if (filled && entry.Pocket && entry.Outcome == Handoff.DroppedAndDamaged)
                    work = entry.Diagnosed ? (ru ? "Колесо, стекло" : "Wheel, glass") : (ru ? "Стекло" : "Crystal");
                Set(row.repair,work);
                Set(row.cost,known ? entry.Profile.price.ToString() : "");
                Set(row.paid,known && entry.Paid ? (ru ? "опл." : "paid") : "");
                row.boxNumber.text = filled ? TicketLabel(entry.Number) : "";
                row.boxTag.gameObject.SetActive(filled && !entry.Delivered);
                row.boxCheck.gameObject.SetActive(filled && entry.Ready);
                row.check.gameObject.SetActive(filled && entry.Ready);
                row.strike.gameObject.SetActive(filled && entry.Delivered);
            }
            Set(total,signed ? (ru ? $"Итого    {schedule.Revenue} руб." : $"Total     {schedule.Revenue} RUB") : "");
            if (Writing)
            {
                PrepareWriting();
                Trace(stroke);
            }
        }
    }
}
