using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Tara.App.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private string _title = "TARA — Reservation System";
        public string Title { get => _title; set { _title = value; OnPropertyChanged(); } }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
