using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WorkTimeTracker
{
    public class Break : INotifyPropertyChanged
    {
        private string _name;
        private bool _enabled;
        private TimeSpan _duration;
        private DateTime _starttime;

        public event PropertyChangedEventHandler PropertyChanged;

        public string name
        {
            get { return _name; }
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool enabled
        {
            get { return _enabled; }
            set
            {
                if (_enabled != value)
                {
                    _enabled = value;
                    OnPropertyChanged();
                }
            }
        }

        public TimeSpan duration
        {
            get { return _duration; }
            set
            {
                if (_duration != value)
                {
                    _duration = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(durationasdt));
                }
            }
        }

        public DateTime durationasdt
        {
            get { return new DateTime().AddHours(_duration.Hours).AddMinutes(_duration.Minutes); }
            set
            {
                TimeSpan updated = new TimeSpan(0, value.Hour, value.Minute, 0);
                if (_duration != updated)
                {
                    _duration = updated;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(duration));
                }
            }
        }

        public DateTime starttime
        {
            get { return _starttime; }
            set
            {
                if (_starttime != value)
                {
                    _starttime = value;
                    OnPropertyChanged();
                }
            }
        }

        public Break(string name, bool enabled, TimeSpan duration, DateTime starttime)
        {
            _name = name;
            _enabled = enabled;
            _duration = duration;
            _starttime = starttime;
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

