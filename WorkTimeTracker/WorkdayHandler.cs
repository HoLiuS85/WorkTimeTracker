using System;
using System.Collections.Generic;
using System.Linq;

namespace WorkTimeTracker
{
    internal class WorkdayHandler
    {
        public static void WorkdayStart(int WorkingMinutes, DateTime StartTime)
        {
            //Store parameters of the newly started workday in a single atomic save
            UserData.BatchUpdate(() =>
            {
                UserData.setWorkDuration(WorkingMinutes);
                UserData.setWorkTimeStart(StartTime);
            });
        }

        public static void WorkdayEnd(DateTime EndTime)
        {
            // A workday always starts and ends on the same calendar date
            DateTime workStart = UserData.getWorkTimeStart();
            DateTime normalizedEnd = workStart.Date.Add(EndTime.TimeOfDay);
            int workDuration = UserData.getWorkDuration();
            TimeSpan breakDuration = CalculateBreakOverlap(workStart, normalizedEnd, UserData.getBreaks());

            List<Day> lTemp = new List<Day>(UserData.getDays());
            lTemp.Add(new Day(workStart, normalizedEnd, workDuration, breakDuration));

            UserData.BatchUpdate(() =>
            {
                UserData.setDays(lTemp);

                //Set all workday related parameters to Zero
                UserData.setWorkTimeStart(DateTime.MinValue);
            });
        }

        public static bool getIsStarted()
        {
            return !UserData.getWorkTimeStart().Equals(DateTime.MinValue);
        }

        public static DateTime getWorkTimeEnd(DateTime dtStartTime)
        {
            if (!getIsStarted())
                return DateTime.MinValue;

            return CalculateWorkTimeEnd(dtStartTime, UserData.getWorkDuration(), UserData.getBreaks());
        }

        internal static DateTime CalculateWorkTimeEnd(DateTime dtStartTime, int workDurationMinutes, IEnumerable<Break> breaks)
        {
            if (workDurationMinutes <= 0)
                return dtStartTime;

            TimeSpan remaining = TimeSpan.FromMinutes(workDurationMinutes);
            List<Break> enabledBreaks = GetValidEnabledBreaks(breaks);
            if (enabledBreaks.Count == 0)
                return dtStartTime.Add(remaining);

            DateTime cursor = dtStartTime;
            DateTime dayDate = dtStartTime.Date > DateTime.MinValue.Date ? dtStartTime.Date.AddDays(-1) : dtStartTime.Date;
            int daysWithoutProgress = 0;

            while (remaining > TimeSpan.Zero)
            {
                DateTime nextDayDate = dayDate < DateTime.MaxValue.Date ? dayDate.AddDays(1) : DateTime.MaxValue;
                List<Tuple<DateTime, DateTime>> dayIntervals = GetMergedBreakIntervalsForDay(dayDate, enabledBreaks);
                TimeSpan remainingBeforeDay = remaining;

                foreach (Tuple<DateTime, DateTime> interval in dayIntervals)
                {
                    DateTime breakStart = interval.Item1;
                    DateTime breakEnd = interval.Item2;

                    if (breakEnd <= cursor)
                        continue;

                    if (breakStart <= cursor)
                    {
                        cursor = breakEnd;
                        continue;
                    }

                    TimeSpan available = breakStart - cursor;
                    if (remaining <= available)
                        return cursor.Add(remaining);

                    remaining -= available;
                    cursor = breakEnd;
                }

                // If cursor hasn't reached the next calendar day yet, see if remaining work finishes before next day's breaks
                if (cursor < nextDayDate)
                {
                    DateTime candidateEnd = cursor.Add(remaining);
                    if (candidateEnd <= nextDayDate)
                        return candidateEnd;

                    remaining -= (nextDayDate - cursor);
                    cursor = nextDayDate;
                }

                // Guard against degenerate configs where breaks cover an entire 24-hour day
                if (dayDate >= dtStartTime.Date)
                {
                    if (remaining == remainingBeforeDay)
                    {
                        daysWithoutProgress++;
                        if (daysWithoutProgress >= 2)
                            return cursor.Add(remaining);
                    }
                    else
                    {
                        daysWithoutProgress = 0;
                    }
                }

                if (nextDayDate == DateTime.MaxValue)
                    break;

                dayDate = nextDayDate;
            }

            return cursor;
        }

        public static TimeSpan getWorkTimeElapsed(DateTime dtStartTime)
        {
            if (!getIsStarted())
                return TimeSpan.Zero;

            return CalculateWorkTimeElapsed(dtStartTime, DateTime.Now, UserData.getBreaks());
        }

        internal static TimeSpan CalculateWorkTimeElapsed(DateTime dtStartTime, DateTime now, IEnumerable<Break> breaks)
        {
            if (now <= dtStartTime)
                return now - dtStartTime;

            TimeSpan breakOverlap = CalculateBreakOverlap(dtStartTime, now, breaks);
            return (now - dtStartTime) - breakOverlap;
        }

        public static TimeSpan getWorkTimeRemaining(DateTime dtStartTime)
        {
            if (!getIsStarted())
                return TimeSpan.Zero;

            return getWorkTimeEnd(dtStartTime) - DateTime.Now;
        }

        public static int getPercent(DateTime dtStartTime)
        {
            if (!getIsStarted())
                return 0;

            return CalculatePercent(dtStartTime, DateTime.Now, UserData.getWorkDuration(), UserData.getBreaks());
        }

        internal static int CalculatePercent(DateTime dtStartTime, DateTime now, int workDurationMinutes, IEnumerable<Break> breaks)
        {
            if (workDurationMinutes <= 0)
                return 100;

            double elapsedMinutes = CalculateWorkTimeElapsed(dtStartTime, now, breaks).TotalMinutes;
            double rawPercent = (elapsedMinutes / workDurationMinutes) * 100.0;
            int rounded = (int)Math.Round(rawPercent, MidpointRounding.AwayFromZero);

            if (rounded < 0)
                return 0;
            if (rounded > 100)
                return 100;

            return rounded;
        }

        /// <summary>
        /// Calculates the total merged duration of enabled breaks overlapping [start, end].
        /// Supports partial breaks, overlapping breaks, and shifts crossing midnight.
        /// </summary>
        internal static TimeSpan CalculateBreakOverlap(DateTime start, DateTime end, IEnumerable<Break> breaks)
        {
            if (end <= start)
                return TimeSpan.Zero;

            List<Break> enabledBreaks = GetValidEnabledBreaks(breaks);
            if (enabledBreaks.Count == 0)
                return TimeSpan.Zero;

            List<Tuple<DateTime, DateTime>> intervals = new List<Tuple<DateTime, DateTime>>();

            // Start one day earlier (when possible) to catch breaks that started before midnight and extend into start's day
            DateTime firstDay = start.Date > DateTime.MinValue.Date ? start.Date.AddDays(-1) : start.Date;
            for (DateTime day = firstDay; day <= end.Date; day = day.AddDays(1))
            {
                foreach (Break b in enabledBreaks)
                {
                    DateTime breakStart = day.Add(b.starttime.TimeOfDay);
                    DateTime breakEnd = breakStart.Add(b.duration);

                    DateTime overlapStart = start > breakStart ? start : breakStart;
                    DateTime overlapEnd = end < breakEnd ? end : breakEnd;

                    if (overlapEnd > overlapStart)
                        intervals.Add(Tuple.Create(overlapStart, overlapEnd));
                }

                if (day == DateTime.MaxValue.Date)
                    break;
            }

            if (intervals.Count == 0)
                return TimeSpan.Zero;

            List<Tuple<DateTime, DateTime>> merged = MergeIntervals(intervals);
            TimeSpan total = TimeSpan.Zero;
            foreach (Tuple<DateTime, DateTime> interval in merged)
                total += (interval.Item2 - interval.Item1);

            return total;
        }

        private static List<Break> GetValidEnabledBreaks(IEnumerable<Break> breaks)
        {
            if (breaks == null)
                return new List<Break>();

            return breaks
                .Where(b => b != null && b.enabled && b.duration > TimeSpan.Zero && b.duration < TimeSpan.FromHours(24))
                .ToList();
        }

        private static List<Tuple<DateTime, DateTime>> GetMergedBreakIntervalsForDay(DateTime dayDate, List<Break> enabledBreaks)
        {
            List<Tuple<DateTime, DateTime>> intervals = new List<Tuple<DateTime, DateTime>>(enabledBreaks.Count);
            foreach (Break b in enabledBreaks)
            {
                DateTime breakStart = dayDate.Add(b.starttime.TimeOfDay);
                DateTime breakEnd = breakStart.Add(b.duration);
                intervals.Add(Tuple.Create(breakStart, breakEnd));
            }

            return MergeIntervals(intervals);
        }

        private static List<Tuple<DateTime, DateTime>> MergeIntervals(List<Tuple<DateTime, DateTime>> intervals)
        {
            intervals.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            List<Tuple<DateTime, DateTime>> merged = new List<Tuple<DateTime, DateTime>>(intervals.Count);

            DateTime currentStart = intervals[0].Item1;
            DateTime currentEnd = intervals[0].Item2;

            for (int i = 1; i < intervals.Count; i++)
            {
                if (intervals[i].Item1 <= currentEnd)
                {
                    if (intervals[i].Item2 > currentEnd)
                        currentEnd = intervals[i].Item2;
                }
                else
                {
                    merged.Add(Tuple.Create(currentStart, currentEnd));
                    currentStart = intervals[i].Item1;
                    currentEnd = intervals[i].Item2;
                }
            }

            merged.Add(Tuple.Create(currentStart, currentEnd));
            return merged;
        }
    }
}