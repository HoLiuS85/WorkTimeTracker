using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WorkTimeTracker
{
    public class Subtitle : INotifyPropertyChanged
    {
        private int _rangestart;
        private int _rangeend;
        private string _subtitle;

        public event PropertyChangedEventHandler PropertyChanged;

        public int rangestart
        {
            get { return _rangestart; }
            set
            {
                if (_rangestart != value)
                {
                    _rangestart = value;
                    OnPropertyChanged();
                }
            }
        }

        public int rangeend
        {
            get { return _rangeend; }
            set
            {
                if (_rangeend != value)
                {
                    _rangeend = value;
                    OnPropertyChanged();
                }
            }
        }

        public string subtitle
        {
            get { return _subtitle; }
            set
            {
                if (_subtitle != value)
                {
                    _subtitle = value;
                    OnPropertyChanged();
                }
            }
        }

        public Subtitle(int rangestart, int rangeend, string subtitle)
        {
            _rangestart = rangestart;
            _rangeend = rangeend;
            _subtitle = subtitle;
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

