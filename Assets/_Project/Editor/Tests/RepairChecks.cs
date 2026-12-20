using System;
using UnityEditor;
using UnityEngine;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        static void Check(bool valid, string message)
        {
            if (!valid) throw new InvalidOperationException("[TLM] " + message);
        }

        [MenuItem("Tools/Clock Work/Tests/Repair logic")]
        public static void CheckLogic()
        {
            CheckSchedule();
            var circle = new CircularMotion();
            float arc = 0;
            for (int i = 0; i <= 48; ++i)
            {
                float a = i * Mathf.PI / 24;
                var pt = new Vector2(Mathf.Cos(a) * 80, Mathf.Sin(a) * 40);
                arc += circle.Sample(pt, Vector2.zero, 5);
            }
            Check(Mathf.Abs(arc - 360) < .1f, "Angle wrap on elliptical turn");
            Check(circle.Sample(Vector2.zero, Vector2.zero, 5) == 0, "Centre jump");
            Check(circle.Sample(Vector2.right * 20, Vector2.zero, 5) == 0, "Dead zone reset");
            Check(circle.Sample(Vector2.left * 20, Vector2.zero, 5) == 0, "Teleport");

            foreach (int frames in new[] { 30, 60, 120 })
            {
                var rate = new CalibrationController();
                float slow = rate.Offset;
                for (int i=0;i<frames;i++) rate.Adjust(.87f / frames);
                Check(rate.InTune && rate.Offset > 0 && rate.Rate == CalibrationController.BeatRate,
                    "Fine travel at the fast edge of the target");
                for (int i=0;i<frames;i++) rate.Adjust(-.87f / frames);
                Check(Mathf.Abs(rate.Offset-slow)<.0001f,"Regulator drift after reversing");
                rate.Advance(.314f);
                double phase = rate.Beats;
                rate.Adjust(.67f);
                Check(rate.InTune && rate.Offset < 0 && rate.Beats == phase,"Entry reset the escapement");
                int strikes = 0;
                for (int i=0;i<frames*3 && !rate.Locked;i++)
                {
                    if (rate.Advance(1f / frames)) strikes++;
                    Check(rate.SettledBeats == strikes && rate.Locked == (strikes == 4),"Off-beat lock");
                }
                Check(rate.Locked && strikes == 4 && rate.Offset == 0,"Missed the fourth strike");
            }

            for (int run = 0; run < 4; ++run)
            {
                var game = new GameProgressManager();
                Part a = run % 2 == 0 ? Part.LeftScrew : Part.RightScrew;
                Part b = a == Part.LeftScrew ? Part.RightScrew : Part.LeftScrew;
                var assembly = game.Assembly;
                Check(game.Statistics.Seconds == 0 && assembly.Secured && !assembly.ReadyToWind, "Initial state");
                Check(!game.Examine(Part.Latch) && !game.Turn(a, 740), "Early opening or screw");
                game.Wind(50f);
                Check(!game.ReleaseKey() && !game.Spring.Running, "Early wind");
                Check(game.Examine(Part.Watch) && !game.Examine(Part.Watch) && game.Examine(Part.Latch), "Latch");
                Check(!game.Examine(Part.Barrel), "Incorrect diagnosis");
                if (run % 2 == 1) Check(game.Examine(Part.DamagedGear), "Diagnosis");
                Check(!game.Place(a, Part.Tray) && !game.Turn(a, 250), "Screw skipped");
                Check(!game.Turn(a, -500) && game.Turn(a, 370) && !game.Turn(a, 60), "Partial screw");
                Check(game.Stage == RepairStage.Unfasten, "Disassembly with or without magnification");
                Check(!game.Place(a, Part.Spindle) && game.Place(a, Part.Tray), "Tray");
                Check(!game.Place(Part.Bridge, Part.Tray) && !game.Place(a, Part.Tray), "Missing screw");
                Check(game.Turn(b, 620) && game.Place(b, Part.Tray), "Second screw");
                Check(!game.Place(Part.DamagedGear, Part.Tray) && game.Place(Part.Bridge, Part.Tray), "Bridge");
                Check(!game.Place(Part.SpareGear, Part.Spindle) && game.Place(Part.DamagedGear, Part.Tray), "Extraction");
                Check(!game.Place(Part.Bridge, Part.Bridge) && game.Place(Part.SpareGear, Part.Spindle), "Replacement");
                Check(game.Place(Part.Bridge, Part.Bridge) && game.Place(b, Part.LeftHole), "Fit first screw");
                Check(!game.Place(a, Part.LeftHole) && game.Turn(b, 500), "Occupied hole");
                Check(!game.ReleaseKey() && !assembly.ReadyToWind, "Insecure bridge");
                Check(game.Place(a, Part.RightHole) && game.Turn(a, 500) && assembly.ReadyToWind, "Final screw");
                game.Wind(50);
                Check(!game.ReleaseKey(), "Underwind");
                for (int i = 0; i < 80; ++i) game.Wind(30);
                Check(game.Spring.Slipped && !game.ReleaseKey() && !game.Spring.Slipped, "Slip recovery");
                for (int i = 0; i < 100 && !game.Spring.InRange; ++i) game.Wind(20);
                Check(game.Spring.InRange,"Correct tension before cancellation");
                game.Spring.Cancel();
                Check(!game.Spring.Running && !game.Spring.InRange && game.Stage == RepairStage.Wind, "Cancel winding");
                for (int i = 0; i < 30 && !game.Spring.InRange; ++i) game.Wind(20);
                Check(game.ReleaseKey() && !game.ReleaseKey(), "Wind");
                int beats = 0;
                game.Tick += _ => ++beats;
                game.Adjust(12);
                Check(game.Balance.Offset == 1, "Upper calibration stop");
                game.Adjust(-18);
                Check(game.Balance.Offset == -1, "Lower calibration stop");
                game.Adjust(1);
                game.Step(1);
                game.Adjust(.16f);
                Check(game.Balance.StableSeconds == 0 && game.Balance.SettledBeats == 0 &&
                    !game.Balance.InTune && !game.Balance.Locked, "Interrupted adjustment");
                game.Adjust(-.16f);
                beats = 0;
                for (int i = 0; i < 240; ++i) game.Step(1f / 60f);
                Check(game.Stage == RepairStage.Close && beats == 8, "Beat count and calibration");
                Check(game.Examine(Part.Cover) && game.Stage == RepairStage.Closing && !game.Examine(Part.Latch), "Close repaired watch");
                float time = game.Statistics.Seconds;
                game.Step(5);
                game.End();
                Check(time == game.Statistics.Seconds && game.Stage == RepairStage.Complete, "Finish");
            }
            Debug.Log("[TLM] PASS. Four repairs including both screw orders, swapped holes, invalid moves, spring slips and beat lock.");
        }
    }
}
