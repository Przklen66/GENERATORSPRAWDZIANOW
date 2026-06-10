    using System.ComponentModel;
    using System.Runtime.CompilerServices;

    namespace Generator_sprawdzianów.Models
    {
        public class MatchingRightItem : INotifyPropertyChanged
        {
            private string _text = "";

            public string Text
            {
                get => _text;
                set
                {
                    if (_text != value)
                    {
                        _text = value;
                        OnPropertyChanged();
                    }
                }
            }

            public event PropertyChangedEventHandler? PropertyChanged;
            protected void OnPropertyChanged([CallerMemberName] string name = null)
                => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
