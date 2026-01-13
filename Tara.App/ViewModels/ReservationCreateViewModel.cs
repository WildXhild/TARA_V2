using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Tara.App.Models;
using Tara.App.Repositories;

namespace Tara.App.ViewModels
{
    public class ReservationCreateViewModel : INotifyPropertyChanged
    {
        private readonly ISqliteRepository _repo;

        public ObservableCollection<Room> Rooms { get; } = new();
        public ObservableCollection<Guest> Guests { get; } = new();
        public ObservableCollection<Guest> FilteredGuests { get; } = new();

        private long? _selectedRoomId;
        public long? SelectedRoomId { get => _selectedRoomId; set { _selectedRoomId = value; OnPropertyChanged(); } }

        private string _roomsCsv = string.Empty;
        public string RoomsCsv { get => _roomsCsv; set { _roomsCsv = value; OnPropertyChanged(); } }

        // Guest form fields
        private string _guestName = string.Empty;
        public string GuestName { get => _guestName; set { _guestName = value; OnPropertyChanged(); } }

        private string _guestSearchText = string.Empty;
        public string GuestSearchText { get => _guestSearchText; set { _guestSearchText = value; OnGuestSearchTextChanged(); OnPropertyChanged(); } }

        private void OnGuestSearchTextChanged()
        {
            try
            {
                FilteredGuests.Clear();
                var q = (GuestSearchText ?? string.Empty).Trim();
                foreach (var g in _repo.GetGuests())
                {
                    if (string.IsNullOrEmpty(q) || g.FullName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                        FilteredGuests.Add(g);
                }
                // keep selection if possible
                if (FilteredGuests.Count > 0 && SelectedGuestId == null) SelectedGuestId = FilteredGuests[0].Id;
            }
            catch { }
        }

        private string? _guestPhone;
        public string? GuestPhone { get => _guestPhone; set { _guestPhone = value; OnPropertyChanged(); } }

        private string? _guestAddress;
        public string? GuestAddress { get => _guestAddress; set { _guestAddress = value; OnPropertyChanged(); } }

        private string? _discountType;
        public string? DiscountType { get => _discountType; set { _discountType = value; OnPropertyChanged(); } }

        private decimal _discountValue;
        public decimal DiscountValue { get => _discountValue; set { _discountValue = value; OnPropertyChanged(); } }

        private bool _breakfastInclusive;
        public bool BreakfastInclusive { get => _breakfastInclusive; set { _breakfastInclusive = value; OnPropertyChanged(); } }

        private string? _vipHost;
        public string? VipHost { get => _vipHost; set { _vipHost = value; OnPropertyChanged(); } }

        private string? _guestType;
        public string? GuestType { get => _guestType; set { _guestType = value; OnPropertyChanged(); } }

        private string? _paymentMethod;
        public string? PaymentMethod { get => _paymentMethod; set { _paymentMethod = value; OnPropertyChanged(); } }

        private string? _reservedBy;
        public string? ReservedBy { get => _reservedBy; set { _reservedBy = value; OnPropertyChanged(); } }

        private long? _selectedGuestId;
        public long? SelectedGuestId
        {
            get => _selectedGuestId;
            set
            {
                _selectedGuestId = value; OnPropertyChanged();
                try { LoadGuestIntoForm(value.HasValue ? _repo.GetGuest(value.Value) : null); } catch { }
            }
        }

        private string? _comment;
        public string? Comment { get => _comment; set { _comment = value; OnPropertyChanged(); } }

        private DateTime? _checkIn = DateTime.Today;
        public DateTime? CheckIn { get => _checkIn; set { _checkIn = value; OnPropertyChanged(); } }

        private DateTime? _checkOut = DateTime.Today.AddDays(1);
        public DateTime? CheckOut { get => _checkOut; set { _checkOut = value; OnPropertyChanged(); } }

        private bool _isWalkIn;
        public bool IsWalkIn { get => _isWalkIn; set { _isWalkIn = value; OnPropertyChanged(); } }

        private bool _isGuaranteed;
        public bool IsGuaranteed { get => _isGuaranteed; set { _isGuaranteed = value; OnPropertyChanged(); } }

        private string _statusMessage = string.Empty;
        public string StatusMessage { get => _statusMessage; set { _statusMessage = value; OnPropertyChanged(); } }

        public ICommand CreateCommand { get; }

        public ReservationCreateViewModel(ISqliteRepository repo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
            LoadLookups();
            CreateCommand = new RelayCommand(_ => Create());
        }

        private void LoadGuestIntoForm(Guest? g)
        {
            if (g == null)
            {
                GuestName = string.Empty;
                GuestPhone = null;
                GuestAddress = null;
                DiscountType = null;
                DiscountValue = 0m;
                BreakfastInclusive = false;
                VipHost = null;
                return;
            }
            GuestName = g.FullName;
            GuestPhone = g.Phone;
            GuestAddress = g.Address;
            DiscountType = g.DiscountType;
            DiscountValue = g.DiscountValue;
            BreakfastInclusive = g.BreakfastInclusive;
            VipHost = g.VipHost;
        }

        private void LoadLookups()
        {
            Rooms.Clear();
            foreach (var r in _repo.GetRooms()) Rooms.Add(r);
            Guests.Clear();
            FilteredGuests.Clear();
            foreach (var g in _repo.GetGuests()) { Guests.Add(g); FilteredGuests.Add(g); }

            if (Rooms.Count > 0) SelectedRoomId = Rooms[0].Id;
            if (Guests.Count > 0) SelectedGuestId = Guests[0].Id;
            GuestSearchText = string.Empty;
        }

        private void Create()
        {
            StatusMessage = string.Empty;
            try
            {
                if (!SelectedRoomId.HasValue && string.IsNullOrWhiteSpace(RoomsCsv)) { StatusMessage = "Select Room or enter Rooms CSV"; return; }
                if (!SelectedGuestId.HasValue) { StatusMessage = "Select Guest"; return; }
                if (!CheckIn.HasValue || !CheckOut.HasValue) { StatusMessage = "Select dates"; return; }
                var cin = CheckIn.Value.Date;
                var cout = CheckOut.Value.Date.AddDays(1);
                if (cout <= cin) { StatusMessage = "CheckOut must be after CheckIn"; return; }
                // determine room ids: either selected single room or parse CSV of room numbers
                var roomsToCreate = new System.Collections.Generic.List<long>();
                if (SelectedRoomId.HasValue) roomsToCreate.Add(SelectedRoomId.Value);
                if (!string.IsNullOrWhiteSpace(RoomsCsv))
                {
                    var nums = RoomsCsv.Split(',').Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToArray();
                    var allRooms = _repo.GetRooms().ToArray();
                    foreach (var n in nums)
                    {
                        var found = allRooms.FirstOrDefault(rm => string.Equals(rm.Number, n, StringComparison.OrdinalIgnoreCase));
                        if (found != null) roomsToCreate.Add(found.Id);
                    }
                }

                if (roomsToCreate.Count == 0) { StatusMessage = "No valid rooms found to create reservation."; return; }

                // create guest if needed
                long guestId;
                if (SelectedGuestId.HasValue)
                {
                    guestId = SelectedGuestId.Value;
                    // update guest record with any edited fields
                    try
                    {
                        var g = _repo.GetGuest(guestId);
                        if (g != null)
                        {
                            g.FullName = GuestName ?? g.FullName;
                            g.Phone = GuestPhone;
                            g.Address = GuestAddress;
                            g.DiscountType = DiscountType;
                            g.DiscountValue = DiscountValue;
                            g.BreakfastInclusive = BreakfastInclusive;
                            g.VipHost = VipHost;
                            _repo.UpdateGuest(g);
                        }
                    }
                    catch { }
                }
                else
                {
                    // create new guest
                    var nig = new Guest { FullName = GuestName ?? string.Empty, Phone = GuestPhone, Email = null, Address = GuestAddress, DiscountType = DiscountType, DiscountValue = DiscountValue, BreakfastInclusive = BreakfastInclusive, VipHost = VipHost };
                    guestId = _repo.CreateGuest(nig);
                }

                var bookingId = Guid.NewGuid().ToString("N");
                var createdCount = 0;
                foreach (var rid in roomsToCreate.Distinct())
                {
                    var rr = new Reservation
                    {
                        BookingId = bookingId,
                        RoomId = rid,
                        GuestId = guestId,
                        CheckIn = cin,
                        CheckOut = cout,
                        IsWalkIn = IsWalkIn,
                        IsGuaranteed = IsGuaranteed,
                        Status = ReservationStatus.Booked,
                        GuestType = GuestType,
                        PaymentMethod = PaymentMethod,
                        BreakfastInclusive = BreakfastInclusive,
                        DiscountType = DiscountType,
                        DiscountValue = DiscountValue,
                        Staff = _repo.GetAppSetting("CurrentUser") ?? string.Empty,
                        ReservedBy = ReservedBy ?? _repo.GetAppSetting("CurrentUser") ?? string.Empty,
                        Notes = Comment
                    };
                    // compute base rate and final rate
                    try
                    {
                        var room = _repo.GetRoomById(rid);
                        if (room != null)
                        {
                            var cat = _repo.GetRoomCategory(room.CategoryId);
                            rr.BaseRate = cat?.Price ?? 0m;
                            rr.FinalRate = rr.BaseRate * (1m - (DiscountValue / 100m));
                        }
                    }
                    catch { }
                    if (_repo.HasClash(rr)) { StatusMessage = $"Clash for room {rid}: not available for these dates."; continue; }
                    _repo.CreateReservation(rr);
                    createdCount++;
                }

                if (createdCount == 0) { if (string.IsNullOrEmpty(StatusMessage)) StatusMessage = "No reservations created."; return; }
                StatusMessage = $"Created {createdCount} reservation(s) (Booking {bookingId})";

                try
                {
                    // Generate invoice PDF and show preview
                    var svc = new Tara.App.Reports.ReportService(_repo);
                    var path = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"Invoice_{bookingId}.pdf");
                    svc.ExportInvoiceByBookingId(bookingId, path);
                    try
                    {
                        var win = new Tara.App.Views.InvoicePreviewWindow(path) { Owner = System.Windows.Application.Current?.MainWindow };
                        win.ShowDialog();
                    }
                    catch
                    {
                        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = path, UseShellExecute = true }); } catch { }
                    }
                }
                catch { }

                // clear guest form for next booking
                GuestName = string.Empty;
                GuestPhone = null;
                GuestAddress = null;
                DiscountType = null;
                DiscountValue = 0m;
                BreakfastInclusive = false;
                VipHost = null;
                SelectedGuestId = null;
                RoomsCsv = string.Empty;
                SelectedRoomId = null;
                Comment = null;
            }
            catch (Exception ex)
            {
                StatusMessage = ex.Message;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
