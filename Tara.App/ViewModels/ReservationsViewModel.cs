using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Tara.App.Models;
using Tara.App.Repositories;

namespace Tara.App.ViewModels
{
    public class ReservationsViewModel : INotifyPropertyChanged
    {
        public ISqliteRepository Repository { get; }
        public ObservableCollection<Reservation> Reservations { get; } = new();

        private Reservation? _selectedReservation;
        public Reservation? SelectedReservation { get => _selectedReservation; set { _selectedReservation = value; OnPropertyChanged(); } }

        public ReservationsViewModel(ISqliteRepository repo)
        {
            Repository = repo;
            Load();
            try { Repository.ReservationsChanged += (s, e) => Load(); } catch { }
        }

        public void Load()
        {
            Reservations.Clear();
            foreach (var r in Repository.GetReservations()) Reservations.Add(r);
        }

        public void Search(string q)
        {
            Reservations.Clear();
            if (long.TryParse(q, out var id))
            {
                var r = Repository.GetReservation(id);
                if (r != null) Reservations.Add(r);
            }
            else
            {
                foreach (var r in Repository.GetReservations()) Reservations.Add(r);
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
