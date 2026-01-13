using System;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Tara.App.Models;
using Tara.App.Repositories;
using Tara.App.ViewModels;

namespace Tara.App.ViewModels
{
    public class ReservationDetailViewModel : INotifyPropertyChanged
    {
        private readonly ISqliteRepository _repo;
        private Reservation _reservation;

        public long Id => _reservation.Id;
        public DateTime CheckInDate => _reservation.CheckIn;
        public DateTime CheckOutDate => _reservation.CheckOut;
        public string Room { get; private set; } = string.Empty;
        public string Guest { get; private set; } = string.Empty;
        public string Dates => $"{_reservation.CheckIn:d} - {_reservation.CheckOut:d}";

        private string _statusMessage = string.Empty;
        public string StatusMessage { get => _statusMessage; set { _statusMessage = value; OnPropertyChanged(); } }

        public ICommand CheckInCommand { get; }
        public ICommand CheckOutCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand AddPaymentCommand { get; }

        public ReservationDetailViewModel(ISqliteRepository repo, Reservation reservation)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
            _reservation = reservation ?? throw new ArgumentNullException(nameof(reservation));

            var room = _repo.GetRoomById(_reservation.RoomId);
            var guest = _repo.GetGuest(_reservation.GuestId);
            Room = room?.Number ?? _reservation.RoomId.ToString();
            Guest = guest?.FullName ?? _reservation.GuestId.ToString();

            CheckInCommand = new RelayCommand(_ => ExecuteCheckIn());
            CheckOutCommand = new RelayCommand(_ => ExecuteCheckOut());
            CancelCommand = new RelayCommand(_ => ExecuteCancel());
            AddPaymentCommand = new RelayCommand(p => ExecuteAddPayment(ConvertToDecimal(p)));
        }

        public void SetCheckOut(DateTime dt)
        {
            _reservation.CheckOut = dt;
            _repo.UpdateReservation(_reservation);
            OnPropertyChanged(nameof(Dates));
        }

        private decimal ConvertToDecimal(object? p)
        {
            if (p == null) return 0m;
            if (p is string s && decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var v)) return v;
            if (p is decimal d) return d;
            return 0m;
        }

        private void ExecuteCheckIn()
        {
            // Calculate balance and record ledger entry
            try
            {
                var room = _repo.GetRoomById(_reservation.RoomId);
                var cat = room != null ? _repo.GetRoomCategory(room.CategoryId) : null;
                var nights = Math.Max(1, (_reservation.CheckOut.Date - _reservation.CheckIn.Date).Days);
                var rate = cat?.Price ?? 0m;
                var total = rate * nights;
                var paid = _repo.GetAdvancePaymentTotal(_reservation.Id);
                var balance = total - paid;
                if (balance > 0m)
                {
                    _repo.AddCityLedgerEntry(_reservation.Id, "Balance due on check-in", balance);
                }
            }
            catch { }

            _reservation.Status = ReservationStatus.CheckedIn;
            _repo.UpdateReservation(_reservation);
            StatusMessage = "Checked in.";
            OnPropertyChanged(nameof(StatusMessage));
        }

        private void ExecuteCheckOut()
        {
            _reservation.Status = ReservationStatus.CheckedOut;
            _repo.UpdateReservation(_reservation);
            StatusMessage = "Checked out.";
            OnPropertyChanged(nameof(StatusMessage));
        }

        private void ExecuteCancel()
        {
            _reservation.Status = ReservationStatus.Cancelled;
            _repo.UpdateReservation(_reservation);
            StatusMessage = "Reservation cancelled.";
            OnPropertyChanged(nameof(StatusMessage));
        }

        private void ExecuteAddPayment(decimal amt)
        {
            if (amt <= 0m) { StatusMessage = "Invalid amount."; return; }
            _repo.AddAdvancePayment(_reservation.Id, amt);
            _reservation.IsGuaranteed = true;
            _repo.UpdateReservation(_reservation);
            StatusMessage = "Payment recorded and reservation guaranteed.";
            OnPropertyChanged(nameof(StatusMessage));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
