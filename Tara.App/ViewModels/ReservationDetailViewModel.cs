using System;
using System.Collections.ObjectModel;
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

        public ObservableCollection<Tara.App.Models.AuditEntry> Audits { get; } = new();

        public long Id => _reservation.Id;
        public DateTime CheckInDate => _reservation.CheckIn;
        public DateTime CheckOutDate => _reservation.CheckOut;
        public string Room { get; private set; } = string.Empty;
        public string Guest { get; private set; } = string.Empty;
        public string Reserver { get; private set; } = string.Empty;
        public string RoomCategory { get; private set; } = string.Empty;
        public string BookingId => _reservation.BookingId ?? string.Empty;
        public string GuestPhone { get; private set; } = string.Empty;
        public string GuestAddress { get; private set; } = string.Empty;
        public string DiscountType => _reservation.DiscountType ?? string.Empty;
        public decimal DiscountValue => _reservation.DiscountValue;
        public decimal BaseRate => _reservation.BaseRate;
        public decimal FinalRate => _reservation.FinalRate;
        public int Nights => Math.Max(1, (_reservation.CheckOut.Date - _reservation.CheckIn.Date).Days);
        public decimal TotalAmount => (FinalRate > 0m ? FinalRate : BaseRate) * Nights;
        public decimal AdvanceTotal { get; private set; }
        public decimal Balance { get; private set; }
        public string PaymentMethodDisplay => _reservation.PaymentMethod ?? string.Empty;
        public string GuestTypeDisplay => _reservation.GuestType ?? string.Empty;
        public string VipHost => _reservation.BreakfastInclusive ? (_repo.GetAppSetting("CurrentUser") ?? string.Empty) : string.Empty;
        public string StatusDisplay => _reservation.Status.ToString();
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
            var cat = room != null ? _repo.GetRoomCategory(room.CategoryId) : null;
            Room = room?.Number ?? _reservation.RoomId.ToString();
            RoomCategory = cat != null ? (string.IsNullOrEmpty(cat.Code) ? cat.Description : cat.Code) : string.Empty;
            Guest = guest?.FullName ?? _reservation.GuestId.ToString();
            Reserver = _reservation.ReservedBy ?? string.Empty;
            GuestPhone = guest?.Phone ?? string.Empty;
            GuestAddress = guest?.Address ?? string.Empty;

            // compute advance and balance
            RecalculateFinancials();
            // load audits
            RefreshAudits();

            CheckInCommand = new RelayCommand(_ => ExecuteCheckIn());
            CheckOutCommand = new RelayCommand(_ => ExecuteCheckOut());
            CancelCommand = new RelayCommand(_ => ExecuteCancel());
            AddPaymentCommand = new RelayCommand(p => ExecuteAddPayment(ConvertToDecimal(p)));
        }

        private void RecalculateFinancials()
        {
            try
            {
                AdvanceTotal = _repo.GetAdvancePaymentTotal(_reservation.Id);
                Balance = TotalAmount - AdvanceTotal;
            }
            catch { AdvanceTotal = 0m; Balance = TotalAmount; }
            OnPropertyChanged(nameof(AdvanceTotal));
            OnPropertyChanged(nameof(Balance));
            OnPropertyChanged(nameof(TotalAmount));
            OnPropertyChanged(nameof(Nights));
            OnPropertyChanged(nameof(FinalRate));
            OnPropertyChanged(nameof(BaseRate));
            OnPropertyChanged(nameof(StatusDisplay));
            // refresh audit entries when financials change
            RefreshAudits();
        }

        private void RefreshAudits()
        {
            try
            {
                Audits.Clear();
                foreach (var a in _repo.GetAuditEntries(_reservation.Id))
                {
                    Audits.Add(a);
                }
                OnPropertyChanged(nameof(Audits));
            }
            catch { }
        }

        public void SetCheckOut(DateTime dt)
        {
            _reservation.CheckOut = dt;
            _repo.UpdateReservation(_reservation);
            OnPropertyChanged(nameof(Dates));
            RecalculateFinancials();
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
            RecalculateFinancials();
        }

        private void ExecuteCheckOut()
        {
            _reservation.Status = ReservationStatus.CheckedOut;
            _repo.UpdateReservation(_reservation);
            StatusMessage = "Checked out.";
            OnPropertyChanged(nameof(StatusMessage));
            RecalculateFinancials();
        }

        private void ExecuteCancel()
        {
            _reservation.Status = ReservationStatus.Cancelled;
            _repo.UpdateReservation(_reservation);
            StatusMessage = "Reservation cancelled.";
            OnPropertyChanged(nameof(StatusMessage));
            RecalculateFinancials();
        }

        private void ExecuteAddPayment(decimal amt)
        {
            try
            {
                if (amt <= 0m) { StatusMessage = "Invalid amount."; return; }

                // If this reservation is part of a booking with multiple reservations,
                // treat the payment as a booking-level payment and split proportionally
                // across all reservations in the same booking by their base rate.
                var bookingId = _reservation.BookingId ?? string.Empty;
                if (!string.IsNullOrEmpty(bookingId))
                {
                    var related = _repo.GetReservations().Where(r => string.Equals(r.BookingId ?? string.Empty, bookingId, StringComparison.OrdinalIgnoreCase)).ToArray();
                    if (related.Length > 1)
                    {
                        // compute weight using BaseRate if available, otherwise FinalRate
                        var weights = related.Select(r => r.BaseRate > 0m ? r.BaseRate : r.FinalRate).ToArray();
                        var totalWeight = weights.Sum();
                        if (totalWeight <= 0m)
                        {
                            // fallback: credit entire amount to current reservation
                            _repo.AddAdvancePayment(_reservation.Id, amt);
                        }
                        else
                        {
                            // allocate amounts with rounding correction
                            decimal allocated = 0m;
                            for (int i = 0; i < related.Length; i++)
                            {
                                var share = Math.Round(amt * (weights[i] / totalWeight), 2);
                                // for last item, give remaining to avoid rounding gaps
                                if (i == related.Length - 1) share = Math.Round(amt - allocated, 2);
                                _repo.AddAdvancePayment(related[i].Id, share);
                                allocated += share;
                            }
                        }

                        // mark each affected reservation as guaranteed
                        foreach (var r in related)
                        {
                            r.IsGuaranteed = true;
                            _repo.UpdateReservation(r);
                        }

                        StatusMessage = "Payment recorded across booking reservations.";
                        OnPropertyChanged(nameof(StatusMessage));
                        RecalculateFinancials();
                        return;
                    }
                }

                // default: single reservation payment
                _repo.AddAdvancePayment(_reservation.Id, amt);
                _reservation.IsGuaranteed = true;
                _repo.UpdateReservation(_reservation);
                StatusMessage = "Payment recorded and reservation guaranteed.";
                OnPropertyChanged(nameof(StatusMessage));
                RecalculateFinancials();
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error adding payment: {ex.Message}";
                OnPropertyChanged(nameof(StatusMessage));
                System.Windows.MessageBox.Show($"Failed to add payment:\n\n{ex.Message}\n\nStack:\n{ex.StackTrace}", "Payment Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
