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

        // Filter and sort state
        public enum FilterMode { All, CheckIn, Payments, Arrivals }
        public enum PeriodMode { Day, Week, Month }
        public enum SortOption { None, BookingDate, PaymentDate, ReserverName, CheckInDate }

        public FilterMode CurrentFilter { get; private set; } = FilterMode.All;
        public PeriodMode CurrentPeriod { get; private set; } = PeriodMode.Day;
        public SortOption CurrentSort { get; private set; } = SortOption.None;
        public DateTime FilterAnchorDate { get; private set; } = DateTime.Today;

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

        public void ApplyFilter(FilterMode mode, PeriodMode period, DateTime anchor)
        {
            CurrentFilter = mode; CurrentPeriod = period; FilterAnchorDate = anchor;
            Reservations.Clear();
            var all = Repository.GetReservations().ToArray();
            System.DateTime start = anchor.Date, end = anchor.Date.AddDays(1);
            if (period == PeriodMode.Week) { var d = (int)anchor.DayOfWeek; start = anchor.Date.AddDays(-d); end = start.AddDays(7); }
            if (period == PeriodMode.Month) { start = new DateTime(anchor.Year, anchor.Month, 1); end = start.AddMonths(1); }

            if (mode == FilterMode.All)
            {
                foreach (var r in all) Reservations.Add(r);
                ApplySort(CurrentSort);
                return;
            }

            if (mode == FilterMode.CheckIn || mode == FilterMode.Arrivals)
            {
                foreach (var r in all)
                {
                    if (r.CheckIn >= start && r.CheckIn < end) Reservations.Add(r);
                }
                ApplySort(CurrentSort);
                return;
            }

            if (mode == FilterMode.Payments)
            {
                var payments = Repository.GetAdvancePayments().Where(p => p.PaidOn >= start && p.PaidOn < end).ToArray();
                var resIds = payments.Select(p => p.ReservationId).Distinct().ToHashSet();
                foreach (var r in all) { if (resIds.Contains(r.Id)) Reservations.Add(r); }
                ApplySort(CurrentSort);
                return;
            }
        }

        public void ApplySort(SortOption sort)
        {
            CurrentSort = sort;
            var list = Reservations.ToList();
            switch (sort)
            {
                case SortOption.BookingDate:
                    // reservations do not have created date; fall back to BookingId ordering
                    list = list.OrderBy(r => r.BookingId).ToList();
                    break;
                case SortOption.PaymentDate:
                    var payMap = Repository.GetAdvancePayments().GroupBy(p=>p.ReservationId).ToDictionary(g=>g.Key, g=>g.Max(p=>p.PaidOn));
                    list = list.OrderByDescending(r => payMap.ContainsKey(r.Id) ? payMap[r.Id] : DateTime.MinValue).ToList();
                    break;
                case SortOption.ReserverName:
                    list = list.OrderBy(r => r.ReservedBy).ToList();
                    break;
                case SortOption.CheckInDate:
                    list = list.OrderBy(r => r.CheckIn).ToList();
                    break;
                case SortOption.None:
                default:
                    break;
            }
            Reservations.Clear(); foreach (var r in list) Reservations.Add(r);
        }

        public void Search(string q)
        {
            Reservations.Clear();
            if (string.IsNullOrWhiteSpace(q))
            {
                // empty search -> reapply current filter
                ApplyFilter(CurrentFilter, CurrentPeriod, FilterAnchorDate);
                return;
            }

            q = q.Trim();
            if (long.TryParse(q, out var id))
            {
                var r = Repository.GetReservation(id);
                if (r != null) Reservations.Add(r);
            }
            else
            {
                var all = Repository.GetReservations().ToArray();
                foreach (var r in all)
                {
                    if ((!string.IsNullOrEmpty(r.BookingId) && r.BookingId.IndexOf(q, System.StringComparison.OrdinalIgnoreCase) >= 0)
                        || (!string.IsNullOrEmpty(r.ReservedBy) && r.ReservedBy.IndexOf(q, System.StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        Reservations.Add(r);
                        continue;
                    }
                    try
                    {
                        var g = Repository.GetGuest(r.GuestId);
                        if (g != null && !string.IsNullOrEmpty(g.FullName) && g.FullName.IndexOf(q, System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            Reservations.Add(r);
                        }
                    }
                    catch { }
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
