using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

namespace LastMinute
{
    // The clock keeps local time. The paper calendar belongs to the story.
    public sealed class WallTimeDisplay : MonoBehaviour
    {
        public Transform hour, minute, second, today;
        public TextMeshPro heading, weekdays;
        public TextMeshPro[] weeks;
        public TimeStopController stop;
        [NonSerialized] public AudioManager sound;

        static readonly string[] Months = {
            "JANUARY","FEBRUARY","MARCH","APRIL","MAY","JUNE",
            "JULY","AUGUST","SEPTEMBER","OCTOBER","NOVEMBER","DECEMBER"
        };
        static readonly string[] EnglishDays = { "MO","TU","WE","TH","FR","SA","SU" };
        static readonly string[] RussianDays = { "ПН","ВТ","СР","ЧТ","ПТ","СБ","ВС" };
        const float Column = .27f;
        const float Row = .176f;
        public static float WeekY(int index) => -.473f - Row * index;
        static readonly DateTime WorkshopDate = new DateTime(2003,12,19);
        bool printed, inRussian;
        double next;
        int lastSecond = -1;

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern double TLM_LocalMilliseconds();
        static DateTime LocalNow() => DateTimeOffset.FromUnixTimeMilliseconds((long)TLM_LocalMilliseconds()).DateTime;
#else
        static DateTime LocalNow() => DateTime.Now;
#endif

        void OnEnable() => next = 0;
        void OnApplicationFocus(bool focused) { if (focused) next = 0; }

        void LateUpdate()
        {
            // Esc, a sleeping tab and a slow frame cannot accumulate clock drift.
            // On release of the brief catch effect, snap directly to local time.
            if (stop && stop.Active) { next = 0; return; }
            double now = Time.unscaledTimeAsDouble;
            if (now < next && inRussian == WorkshopLanguage.Russian) return;
            DateTime local = LocalNow();
            next = now + (1000 - local.Millisecond) / 1000d;
            Display(local);
            if (lastSecond >= 0 && lastSecond != local.Second && sound)
                sound.WallBeat((local.Second & 1) == 0,second.position);
            lastSecond = local.Second;
        }

        public void Display(DateTime local)
        {
            float minutes = local.Minute + local.Second / 60f;
            hour.localRotation = Quaternion.Euler(0, (local.Hour % 12) * 30 + minutes * .5f, 0);
            minute.localRotation = Quaternion.Euler(0, minutes * 6, 0);
            second.localRotation = Quaternion.Euler(0, local.Second * 6, 0);

            if (!printed || inRussian != WorkshopLanguage.Russian) PrintCalendar(WorkshopDate);
        }

        void PrintCalendar(DateTime date)
        {
            bool russian = WorkshopLanguage.Russian;
            printed = true;
            inRussian = russian;
            heading.text = FormattableString.Invariant(
                $"{date.Day} {WorkshopLanguage.Translate(Months[date.Month - 1])} {date.Year}");
            var first = new DateTime(date.Year, date.Month, 1);
            int start = ((int)first.DayOfWeek + 6) % 7; // Monday is column zero.
            int count = DateTime.DaysInMonth(date.Year, date.Month);
            var line = new StringBuilder(160);
            for (int row = -1; row < weeks.Length; ++row)
            {
                line.Clear();
                for (int col = 0; col < 7; ++col)
                {
                    int number = row * 7 + col - start + 1;
                    if (row >= 0 && (number < 1 || number > count)) continue;
                    string value = row < 0 ? (russian ? RussianDays : EnglishDays)[col] :
                        number.ToString(CultureInfo.InvariantCulture);
                    // TMP's 3D position tags are in tenths of a world unit.
                    float left = Column * (col + .5f) - value.Length * .045f;
                    line.Append("<pos=").Append((left * 10).ToString("F2",CultureInfo.InvariantCulture))
                        .Append("><mspace=0.9>");
                    if (col >= 5) line.Append("<color=#922E28>");
                    line.Append(value);
                    if (col >= 5) line.Append("</color>");
                    line.Append("</mspace>");
                }
                (row < 0 ? weekdays : weeks[row]).text = line.ToString();
            }
            int cell = start + date.Day - 1;
            today.localPosition = new Vector3((cell % 7 - 3) * Column, WeekY(cell / 7), -.151f);
        }
    }
}
