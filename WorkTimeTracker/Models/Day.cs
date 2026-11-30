using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WorkTimeTracker
{
    public class Day : INotifyPropertyChanged
    {
        private DateTime _starttime;
        private DateTime _endtime;
        private int? _workDurationMinutes;
        private TimeSpan? _breakDuration;

        public event PropertyChangedEventHandler PropertyChanged;

        public DateTime starttime
        {
            get { return _starttime; }
            set
            {
                if (_starttime != value)
                {
                    _starttime = value;
                    DateTime normalizedEnd = NormalizeEndTime(_starttime, _endtime);
                    bool endChanged = _endtime != normalizedEnd;
                    if (endChanged)
                        _endtime = normalizedEnd;

                    RecalculateBreakSnapshot();
                    OnPropertyChanged();
                    if (endChanged)
                        OnPropertyChanged(nameof(endtime));
                    OnComputedPropertiesChanged();
                }
            }
        }

        public DateTime endtime
        {
            get { return _endtime; }
            set
            {
                DateTime normalized = NormalizeEndTime(_starttime, value);
                if (_endtime != normalized)
                {
                    _endtime = normalized;
                    RecalculateBreakSnapshot();
                    OnPropertyChanged();
                    OnComputedPropertiesChanged();
                }
            }
        }

        public int? workDurationMinutes
        {
            get { return _workDurationMinutes; }
            set
            {
                if (_workDurationMinutes != value)
                {
                    _workDurationMinutes = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(overtime));
                }
            }
        }

        public TimeSpan? breakDuration
        {
            get { return _breakDuration; }
            set
            {
                if (_breakDuration != value)
                {
                    _breakDuration = value;
                    OnPropertyChanged();
                    OnComputedPropertiesChanged();
                }
            }
        }

        public string overtime
        {
            get
            {
                int targetMinutes = _workDurationMinutes ?? UserData.getWorkDuration();
                TimeSpan result = worktime - TimeSpan.FromMinutes(targetMinutes);
                return Helper.FormatTimeSpan(result, showNegativeSign: true, prefixPositiveSpace: true);
            }
        }

        public TimeSpan worktime
        {
            get
            {
                TimeSpan totalBreak = _breakDuration ?? WorkdayHandler.CalculateBreakOverlap(_starttime, _endtime, UserData.getBreaks());
                return (_endtime - _starttime) - totalBreak;
            }
        }

        public string worktimeFormatted
        {
            get { return Helper.FormatTimeSpan(worktime, showNegativeSign: true, prefixPositiveSpace: false); }
        }

        private void RecalculateBreakSnapshot()
        {
            if (_breakDuration.HasValue)
            {
                _breakDuration = WorkdayHandler.CalculateBreakOverlap(_starttime, _endtime, UserData.getBreaks());
            }
        }

        private void OnComputedPropertiesChanged()
        {
            OnPropertyChanged(nameof(worktime));
            OnPropertyChanged(nameof(worktimeFormatted));
            OnPropertyChanged(nameof(overtime));
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private static DateTime NormalizeEndTime(DateTime start, DateTime end)
        {
            return start.Date.Add(end.TimeOfDay);
        }

        public Day()
        {
        }

        public Day(DateTime startTime, DateTime endTime)
        {
            _starttime = startTime;
            _endtime = NormalizeEndTime(startTime, endTime);
        }

        public Day(DateTime startTime, DateTime endTime, int? workDurationMinutes, TimeSpan? breakDuration)
        {
            _starttime = startTime;
            _endtime = NormalizeEndTime(startTime, endTime);
            _workDurationMinutes = workDurationMinutes;
            _breakDuration = breakDuration;
        }
    }
}

