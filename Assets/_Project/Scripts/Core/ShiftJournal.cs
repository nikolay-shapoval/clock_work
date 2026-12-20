using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastMinute
{
    /// <summary>One launch per player process, one record per playable shift, including restarts.
    /// Only gameplay state is recorded. No pointer positions, key codes or player identities.</summary>
    internal sealed class ShiftJournal
    {
        [Serializable]
        sealed class Point
        {
            public string step;
            public int atMs, mistakes;
        }

        [Serializable]
        sealed class Record
        {
            public int schema = 1;
            public string launch, id, platform, version, status, stage, language, control = "None";
            public string waiting, tool, view, outcome;
            public long started, updated;
            public int elapsedMs, stageAtMs, firstInputMs = -1, pauses, mistakes, actions;
            public int total, accepted, repaired, served;
            public List<Point> steps = new List<Point>();
        }

        // All three enums have dense, zero-based values. Cache names outside the frame loop.
        static readonly string[] visits = Enum.GetNames(typeof(VisitStage));
        static readonly string[] pocket = Enum.GetNames(typeof(RepairStage));
        static readonly string[] jobs = Enum.GetNames(typeof(JobStep));
        static string launch;
        readonly GameManager game;
        Record row;
        (string area, Client? client, string step) current;
        bool dirty, warned;
        int savedAt;
#if UNITY_WEBGL && !UNITY_EDITOR
        int nextClock;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => launch = null;

        internal ShiftJournal(GameManager manager) => game = manager;

        int Elapsed => (int)(game.shift.Seconds * 1000f);

        public void Change(Session state)
        {
            if (state == Session.Arrival && row == null)
            {
                launch ??= Guid.NewGuid().ToString("N");
                row = new Record
                {
                    launch = launch, id = Guid.NewGuid().ToString("N"), status = "running",
                    platform = Application.isEditor ? "Editor" : Application.platform.ToString(),
                    version = Application.version, started = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    total = game.shift.Day.Count
                };
                Observe();
            }
            else if (row != null && state == Session.Paused)
            {
                row.pauses++;
                Save("paused");
            }
            else if (row != null && row.status == "paused" && (state == Session.Arrival || state == Session.Playing))
                Save("running");
            else if (state == Session.Ending) Stop("completed");
        }

        public void Input(PointerFrame input)
        {
            if (row == null || row.status != "running" ||
                !(input.Down || input.RightDown || input.Activate || input.Scroll != 0)) return;
            if (row.firstInputMs < 0)
            {
                row.firstInputMs = Elapsed;
                dirty = true;
            }
            row.actions++;
            row.control = game.Controls.Mode.ToString();
        }

        // A knock in the background doesn't replace the step the player is still working on.
        (string area, Client? client, string step) Position()
        {
            var visit = game.opening;
            var shift = game.shift;
            var order = shift.Storage.Active;
            if (shift.Finished) return ("Desk",null,"Complete");
            if (shift.ledger.Signing) return ("Desk",null,"Signing");
            if (visit.Serving || visit.Waiting && (order == null || game.repair.cameraRig.Mode == ViewMode.Room))
                return (visit.Pickup ? "Return" : "Visit",visit.Order.Client,visits[(int)visit.Stage]);
            if (shift.ledger.Open) return ("Desk",null,"Ledger");
            if (order != null)
            {
                if (!order.Pocket) return ("Repair",order.Client,jobs[(int)order.Kit.StepId]);
                var stage = game.Game.Stage;
                if (stage == RepairStage.Unlatch && game.repair.Crystal.Pending)
                    return ("Repair",order.Client,!order.CrystalRemoved ? "LiftCrystal" :
                        !order.HasSecond ? "FetchGlass" : "FitGlass");
                if (stage == RepairStage.Replace && !order.HasSpare) return ("Repair",order.Client,"Fetch");
                return ("Repair",order.Client,pocket[(int)stage]);
            }
            if (visit.Stage == VisitStage.Watching) return ("Desk",null,"Watching");
            return ("Desk",null,row.accepted > row.repaired ? "ChooseOrder" : "Waiting");
        }

        public void Observe()
        {
            if (row == null) return;
            int ms = Elapsed;
            var position = Position();
            bool moved = position != current;
            if (moved)
            {
                current = position;
                row.stageAtMs = ms;
                row.stage = position.area + "." + (position.client.HasValue ? position.client.Value + "." : "") + position.step;
            }
            if (moved || dirty || ms - savedAt >= 5000) Save("running",moved);
#if UNITY_WEBGL && !UNITY_EDITOR
            // A tab can be closed without Unity ever receiving OnApplicationQuit.
            if (ms >= nextClock)
            {
                nextClock = ms + 250;
                CW_ShiftClock(ms);
            }
#endif
        }

        public void Stop(string reason)
        {
            if (row == null) return;
            Save(reason);
            row = null;
        }

        void Save(string status, bool moved = false)
        {
            row.status = status;
            row.updated = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            row.elapsedMs = savedAt = Elapsed;
            dirty = false;
            var day = game.shift.Day;
            row.served = day.Served;
            row.accepted = row.repaired = 0;
            row.mistakes = game.Game.Statistics.Mistakes;
            for (int i = 0; i < day.Orders.Count; ++i)
            {
                var order = day.Orders[i];
                if (order.Recorded) row.accepted++;
                if (order.Ready) row.repaired++;
                if (!order.Pocket) row.mistakes += order.Kit.Misses;
            }
            row.outcome = game.opening.delivery.Outcome.ToString();
            row.waiting = game.opening.Waiting ? game.opening.Order.Client.ToString() : "";
            row.language = WorkshopLanguage.Russian ? "ru" : "en";
            row.tool = game.repair.hand.Tool.ToString();
            row.view = game.repair.cameraRig.Mode.ToString();
            if (moved)
            {
                // Bound the file even when switching indefinitely between the ledger and the bench.
                if (row.steps.Count == 192) row.steps.RemoveAt(0);
                row.steps.Add(new Point { step = row.stage, atMs = savedAt, mistakes = row.mistakes });
            }
            try
            {
                string json = JsonUtility.ToJson(row);
#if UNITY_WEBGL && !UNITY_EDITOR
                CW_SaveShift(json);
#else
                WriteFile(row.id,json);
#endif
            }
            catch (Exception error)
            {
                if (warned) return;
                warned = true;
                Debug.LogWarning("[CLOCK WORK] Couldn't save playtest journal: " + error.Message);
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void CW_SaveShift(string json);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void CW_ShiftClock(int ms);
#else
        static void WriteFile(string id, string json)
        {
            // Keep replays and editor sessions out of player totals.
            string folder = Application.isEditor ?
                Path.Combine(Application.dataPath,"..","Logs",Application.isBatchMode ? "TestShifts" : "EditorShifts") :
                Path.Combine(Application.persistentDataPath,"Shifts");
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder,id + ".json");
            string temp = file + ".tmp";
            File.WriteAllText(temp,json);
            if (!File.Exists(file)) File.Move(temp,file);
            else
            {
                try { File.Replace(temp,file,null); }
                catch (IOException) when (File.Exists(temp))
                {
                    // A reader may allow writes but hold the old filename open on Windows.
                    File.Copy(temp,file,true);
                    File.Delete(temp);
                }
            }
        }
#endif
    }
}
