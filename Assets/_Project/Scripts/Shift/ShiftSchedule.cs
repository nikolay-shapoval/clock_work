using System;
using System.Collections.Generic;

namespace LastMinute
{
    // One planned drop-off plus an independent due time for each collection.
    // Time only advances when called from the unpaused workshop loop.
    public sealed class ShiftSchedule
    {
        public readonly struct Visit
        {
            public readonly WorkOrder Order;
            public readonly bool Collection;
            public readonly float Due;
            public Visit(WorkOrder order, bool collect, float due)
            { Order = order; Collection = collect; Due = due; }
        }

        readonly Random random;
        readonly CustomerProfile[] lineup;
        readonly bool[] duringWork;
        readonly List<Visit> waiting = new List<Visit>(6);
        readonly List<WorkOrder> records = new List<WorkOrder>(5);
        public IReadOnlyList<WorkOrder> Orders => records;
        public int Count => lineup.Length;
        public Client First => lineup[0].client;
        public Client Planned(int slot) => lineup[slot].client;
        public bool VisitsDuringWork(int slot) => duringWork[slot-1];
        public int Revenue { get; private set; }
        public int Served { get; private set; }
        public bool Finished => Served == Count && waiting.Count == 0;
        public float Clock { get; private set; }
        float nextAt, remaining, quietWait;
        bool booking, finishedWhileWaiting;
        public float Between(float lo,float hi) => lo+(hi-lo)*(float)random.NextDouble();

        public ShiftSchedule(CustomerProfile[] profiles, int count, int seed, int last = -1, float firstKnock = 6.5f)
        {
            if (count < 2 || count > 5 || profiles.Length != 5)
                throw new ArgumentException("Expected five profiles and 2 to 5 simulated orders.");
            int clients = 0;
            foreach (var profile in profiles)
            {
                if (profile == null || !Enum.IsDefined(typeof(Client),profile.client) ||
                    (clients & (1 << (int)profile.client)) != 0)
                    throw new ArgumentException("Each visitor must have one profile.");
                clients |= 1 << (int)profile.client;
            }
            random = new Random(seed);
            lineup = new CustomerProfile[count];
            var options = new List<CustomerProfile>(profiles);
            var known = options.Find(x => x.client == Client.Gagik);
            options.Remove(known);
            // Reject only the ineligible sample. All valid subsets remain equiprobable.
            bool included;
            do
            {
                included = false;
                Shuffle(options);
                for (int i=1;i<count;i++)
                {
                    lineup[i] = options[i-1];
                    included |= lineup[i].client == Client.Gia || lineup[i].client == Client.Nina;
                }
            } while (!included);
            lineup[0] = known;
            Shuffle(lineup);
            if ((int)First == last)
            {
                int i = random.Next(1,count);
                (lineup[0],lineup[i]) = (lineup[i],lineup[0]);
            }
            duringWork = new bool[count-1];
            bool start = random.Next(2) == 1;
            for (int i=0;i<duringWork.Length;i++) duringWork[i] = (i%2 == 0) == start;
            Shuffle(duringWork);
            remaining = float.PositiveInfinity;
            nextAt = Math.Clamp(firstKnock+Between(-1.5f,1.5f),5,8);
        }

        void Shuffle<T>(IList<T> items)
        {
            for (int i=items.Count-1;i>0;i--)
            {
                int j = random.Next(i+1);
                (items[i],items[j]) = (items[j],items[i]);
            }
        }

        public void Registered(WorkOrder order)
        {
            if (!booking || !order.Recorded || order != records[records.Count-1]) return;
            booking = false;
            nextAt = remaining = float.PositiveInfinity;
            quietWait = 0;
            if (records.Count < Count)
            {
                if (duringWork[records.Count-1])
                {
                    remaining = Between(18,30);
                }
                else if (finishedWhileWaiting) nextAt = Clock+Between(2,4);
            }
            finishedWhileWaiting = false;
        }

        public void Ready(WorkOrder order)
        {
            if (order.Ready || !order.Recorded) return;
            order.Complete();
            waiting.Add(new Visit(order,true,Clock+Between(4.5f,8)));
            // The player can leave a caller at the glass and finish this job.
            // Carry that completion across intake if the next visit needs it.
            if (booking) finishedWhileWaiting = true;
            else if (records.Count < Count) nextAt = Math.Min(nextAt,Clock+Between(2,4));
        }

        public bool Pay(WorkOrder order)
        {
            if (!order.Pay()) return false;
            Revenue += order.Profile.price;
            return true;
        }

        public void Deliver(WorkOrder order)
        {
            if (order.Deliver()) Served++;
        }

        public void Advance(float dt, bool working)
        {
            Clock += dt;
            bool pending = false;
            for (int i=0;i<records.Count;i++)
                if (records[i].Recorded && !records[i].Ready) pending = true;
            if (!pending && records.Count != 0 && !booking)
            {
                if (records.Count < Count && nextAt - Clock > 4f) nextAt = Clock+Between(2,4);
                // A collection is expedited only when there are no outstanding drop-offs.
                for (int i=0;records.Count == Count && i<waiting.Count;i++)
                    if (waiting[i].Collection && waiting[i].Due - Clock > 4f)
                        waiting[i] = new Visit(waiting[i].Order,true,Clock+Between(2,4));
            }
            if (booking || records.Count >= Count) return;
            if (working)
            {
                remaining -= dt;
                quietWait = 0;
            }
            else if (!float.IsPositiveInfinity(remaining))
            {
                quietWait += dt;
                if (quietWait >= 10f) remaining = 0;
            }
            if (remaining > 0 && Clock < nextAt) return;
            var order = new WorkOrder(lineup[records.Count],records.Count);
            records.Add(order);
            waiting.Add(new Visit(order,false,Math.Min(Clock,nextAt)));
            booking = true;
        }

        public bool TryNext(out Visit visit)
        {
            int due = -1;
            for (int i=0;i<waiting.Count;i++)
                if (waiting[i].Due <= Clock && (due < 0 || waiting[i].Due < waiting[due].Due)) due = i;
            visit = due < 0 ? default : waiting[due];
            if (due < 0) return false;
            waiting.RemoveAt(due);
            return true;
        }
    }
}
