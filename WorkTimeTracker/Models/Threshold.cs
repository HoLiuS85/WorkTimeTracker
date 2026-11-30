using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace WorkTimeTracker
{
    public class Threshold : INotifyPropertyChanged
    {
        private string _name;
        private Colour _color;
        private int _value;

        public event PropertyChangedEventHandler PropertyChanged;

        public string name
        {
            get { return _name ?? string.Empty; }
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged();
                }
            }
        }

        public Color color
        {
            get { return Color.FromArgb(_color.A, _color.R, _color.G, _color.B); }
            set
            {
                Colour updated = value;
                if (_color != updated)
                {
                    _color = updated;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(colour));
                }
            }
        }

        public Colour colour
        {
            get { return _color; }
            set
            {
                if (_color != value)
                {
                    _color = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(color));
                }
            }
        }

        public int value
        {
            get { return _value; }
            set
            {
                if (_value != value)
                {
                    _value = value;
                    OnPropertyChanged();
                }
            }
        }

        public Threshold(Color color, int value)
            : this(string.Empty, color, value)
        {
        }

        public Threshold(string name, Color color, int value)
        {
            _name = name ?? string.Empty;
            _color = color;
            _value = value;
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

