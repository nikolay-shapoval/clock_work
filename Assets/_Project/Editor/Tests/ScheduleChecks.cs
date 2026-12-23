using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        static void ValidateShift(ShiftController shift)
        {
            Check(shift.winter && shift.winter.wind && shift.winter.shadow && shift.winter.street &&
                shift.winter.reflection && shift.winter.swirls,"Winter window setup");
            var book = shift.ledger;
            Check(book.rows.Length == 5 && book.rows.All(x => x.box && x.paper && x.check && x.strike &&
                x.rest && x.cost && x.description && x.paid && x.owner && x.repair && x.boxNumber &&
                x.boxNumber.transform.IsChildOf(x.boxTag)) &&
                book.receipt && book.ticket && book.pen && book.landing && book.total,"Incomplete ledger");
            Check(shift.cabinet.slots.Length == 6 && shift.cabinet.slots.All(x => x.face && x.bed && x.knob && x.socket),
                "Missing cabinet fixture");
            var profiles = shift.profiles;
            Check(profiles.Select(p=>p.client).Distinct().Count()==5,"Duplicate visitor");
            var stock = new HashSet<Drawer>();
            foreach (var p in profiles)
            {
                Check(!p.complaint.Empty && !p.owner.Empty && !p.symptom.Empty && !p.goodbye.Empty &&
                    !p.work.Empty && !p.ask.Empty && p.price>0 && p.price<=200 && p.price%50==0 &&
                    p.advance==(p.client==Client.Gagik),"Visitor fields "+p.client);
                Check(p.supply!=Drawer.None && stock.Add(p.supply),"Primary part "+p.client);
                if (p.client == Client.Gagik) continue;
                Check(!p.reply.Empty && !p.estimate.Empty && p.portrait && p.kit && p.kit.body &&
                    p.kit.insert && p.kit.loose && p.kit.supplySeat,"Missing repair kit "+p.client);
                Check(p.kit.targets.All(t=>t && t.id>=Part.Workpiece && t.contact && t.focus && t.feedback) &&
                    p.kit.targets.Select(t=>t.id).Distinct().Count()==p.kit.targets.Length,
                    "Duplicate or incomplete targets for "+p.client);
                if (p.secondSupply!=Drawer.None)
                    Check(stock.Add(p.secondSupply) && p.kit.crystal && p.kit.glassSeat,"Secondary part "+p.client);
            }
            Check(stock.Count==6,"All drawers must have stock");
        }

        [MenuItem("Tools/Clock Work/Tests/Visitor scheduling")]
        public static void CheckSchedule()
        {
            var data = AssetDatabase.LoadAssetAtPath<GameObject>(ShiftPath).GetComponent<ShiftController>().profiles;
            var leaders = new HashSet<Client>();
            var combinations = new HashSet<int>();
            for (int seed=1;seed<=4096;seed++)
            {
                int n = 3 + seed%3;
                var day = new ShiftSchedule(data,n,seed);
                var second = new ShiftSchedule(data,n,seed,(int)day.First);
                Check(second.First != day.First,"Repeated first client");
                int mask = 0;
                for (int i=0;i<n;i++) mask |= 1<<(int)day.Planned(i);
                Check((mask&1)!=0 && (mask&6)!=0,"Ineligible shift");
                if (n==3)
                {
                    leaders.Add(day.First);
                    combinations.Add(mask);
                    Check(day.VisitsDuringWork(1) != day.VisitsDuringWork(2),"Uniform pacing");
                }
                day.Advance(4.99f,false);
                Check(!day.TryNext(out _),"Early first caller");
                day.Advance(3.02f,false);
                Check(day.TryNext(out var visit) && visit.Order.Number=="048","Late first caller");
                var order = visit.Order;
                if (order.Pocket) Check(day.Pay(order) && !day.Pay(order),"Advance duplication");
                else Check(!day.Pay(order),"Premature payment");
                order.Identify();
                order.Record(Handoff.CaughtCleanly);
                day.Registered(order);
                day.Advance(17.98f,true);
                Check(!day.TryNext(out _),"Early interruption");
                day.Advance(12.05f,true);
                if (day.VisitsDuringWork(1))
                {
                    Check(day.TryNext(out var pending) && pending.Order.Number=="049","No interruption");
                    // Repair finished while customer two was waiting at the glass.
                    day.Ready(order);
                    day.Advance(20,false);
                    Check(day.TryNext(out var back) && back.Order==order && back.Collection,"Lost collection");
                    if (!day.VisitsDuringWork(2))
                    {
                        var incoming = pending.Order;
                        incoming.Identify();
                        if (incoming.Pocket) Check(day.Pay(incoming),"Missing advance at intake");
                        incoming.Record(Handoff.CaughtCleanly);
                        day.Registered(incoming);
                        day.Advance(1.95f,false);
                        Check(!day.TryNext(out _),"Missing pause between callers");
                        day.Advance(3.1f,false);
                        Check(day.TryNext(out var next) && next.Order.Number=="050","Lost repair completion while waiting");
                    }
                }
                else
                {
                    Check(!day.TryNext(out _),"Post-repair arrival came before repair");
                    day.Ready(order);
                    day.Advance(1.95f,false);
                    Check(!day.TryNext(out _),"Hatch not given time to reset");
                    day.Advance(3.1f,false);
                    Check(day.TryNext(out var pending) && !pending.Collection,"No post-repair caller");
                    day.Advance(20,false);
                    Check(day.TryNext(out var back) && back.Order==order && back.Collection,"FIFO error");
                }
                day.Pay(order);
                day.Pay(order);
                day.Deliver(order);
                day.Deliver(order);
                int advance = day.Orders.Count > 1 && day.Orders[1].Paid ? day.Orders[1].Profile.price : 0;
                Check(day.Served==1 && day.Revenue==order.Profile.price+advance,"Cash integrity");
            }
            Check(leaders.Count==5 && combinations.Count==5,"Unreachable short shifts");
            Debug.Log("[TLM] 4096 schedules, all first clients and short combinations, timing and one payment per job.");
        }
    }
}
