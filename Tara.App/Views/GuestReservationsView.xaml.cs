using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tara.App.Models;
using Tara.App.Repositories;
using Tara.App.Services;
using Tara.App.ViewModels;
namespace Tara.App.Views
{
    public partial class GuestReservationsView : UserControl
    {
        private ISqliteRepository? _repo;
        private List<Guest> _allGuests = new();

        private enum SimpleSort { Name, ReservationDate, PaymentDate, CheckInDate }
        private enum SimpleFilter { All, ReservationDate, PaymentDate, CheckInDate }

        private SimpleSort _sortMode = SimpleSort.Name;
        private SimpleFilter _filterMode = SimpleFilter.All;
        private DateTime? _rangeStart;
        private DateTime? _rangeEnd;

        public GuestReservationsView(ISqliteRepository repo)
        {
            InitializeComponent();
            _repo = repo;
            LoadGuests();
            // Wire search box and controls
            TbGuestSearch.TextChanged += (s, e) => RefreshGuestList();

            BtnSortCycle.Click += BtnSortCycle_Click;
            BtnFilterCycle.Click += BtnFilterCycle_Click;
            DpRangeStart.SelectedDateChanged += (s, e) => { _rangeStart = DpRangeStart.SelectedDate; RefreshGuestList(); };
            DpRangeEnd.SelectedDateChanged += (s, e) => { _rangeEnd = DpRangeEnd.SelectedDate; RefreshGuestList(); };

            // sensible defaults
            DpRangeStart.SelectedDate = DateTime.Today;
            DpRangeEnd.SelectedDate = DateTime.Today.AddDays(7);
            _rangeStart = DpRangeStart.SelectedDate;
            _rangeEnd = DpRangeEnd.SelectedDate;
        }

        // Allow external callers (ReservationsView) to apply the same period/filter
        public void ApplyFilter(ReservationsViewModel.FilterMode fm, ReservationsViewModel.PeriodMode pm, DateTime anchor, string? searchQuery = null)
        {
            if (_repo == null) return;
            try
            {
                // Determine window
                DateTime start = anchor.Date, end = anchor.Date.AddDays(1);
                if (pm == ReservationsViewModel.PeriodMode.Week)
                {
                    var d = (int)anchor.DayOfWeek;
                    start = anchor.Date.AddDays(-d);
                    end = start.AddDays(7);
                }
                if (pm == ReservationsViewModel.PeriodMode.Month)
                {
                    start = new DateTime(anchor.Year, anchor.Month, 1);
                    end = start.AddMonths(1);
                }

                // Map incoming filter/period into this view's simple filter + range so
                // RefreshGuestList can apply both the date-type filter (payments/reservations/checkin)
                // and the explicit start/end range together.
                // Keep the visible range controls in sync so the user sees the applied window.
                _rangeStart = start;
                _rangeEnd = end.AddDays(-1); // keep DpRangeEnd as an inclusive date
                try { DpRangeStart.SelectedDate = _rangeStart; } catch { }
                try { DpRangeEnd.SelectedDate = _rangeEnd; } catch { }

                // Map ReservationsViewModel.FilterMode to our SimpleFilter
                _filterMode = fm switch
                {
                    ReservationsViewModel.FilterMode.Payments => SimpleFilter.PaymentDate,
                    ReservationsViewModel.FilterMode.CheckIn => SimpleFilter.CheckInDate,
                    ReservationsViewModel.FilterMode.Arrivals => SimpleFilter.CheckInDate,
                    _ => SimpleFilter.All
                };
                BtnFilterCycle.Content = $"Filter: {_filterMode}";

                // Optionally apply a search query coming from the caller
                if (!string.IsNullOrWhiteSpace(searchQuery))
                {
                    try { TbGuestSearch.Text = searchQuery; } catch { }
                }

                // Refresh using the unified local logic which will apply name search, the selected
                // date-type filter and the explicit range together.
                RefreshGuestList();
            }
            catch { }
        }

        private void LoadGuests()
        {
            if (_repo == null) return;
            _allGuests = _repo.GetGuests().ToList();
            RefreshGuestList();
        }

        private void RefreshGuestList()
        {
            LbGuests.Items.Clear();
            var searchText = (TbGuestSearch.Text ?? string.Empty).Trim();

            // Basic search: match guest full name if provided
            var filtered = _allGuests.Where(g => string.IsNullOrEmpty(searchText) || (g.FullName ?? string.Empty).IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            // Apply filter by selected filter mode and range
            try
            {
                if (_filterMode != SimpleFilter.All && _repo != null)
                {
                    var start = _rangeStart ?? DateTime.Today;
                    var end = (_rangeEnd ?? DateTime.Today).AddDays(1);
                    var res = _repo.GetReservations().ToList();
                    var payments = _repo.GetAdvancePayments().ToList();

                    if (_filterMode == SimpleFilter.ReservationDate || _filterMode == SimpleFilter.CheckInDate)
                    {
                        var guestIds = res.Where(r => r.CheckIn >= start && r.CheckIn < end).Select(r => r.GuestId).ToHashSet();
                        filtered = filtered.Where(g => guestIds.Contains(g.Id)).ToList();
                    }
                    else if (_filterMode == SimpleFilter.PaymentDate)
                    {
                        var guestResIds = payments.Where(p => p.PaidOn >= start && p.PaidOn < end).Select(p => p.ReservationId).Distinct().ToHashSet();
                        var guestIds = res.Where(r => guestResIds.Contains(r.Id)).Select(r => r.GuestId).ToHashSet();
                        filtered = filtered.Where(g => guestIds.Contains(g.Id)).ToList();
                    }
                }
            }
            catch { }

            // Apply sort
            if (_sortMode == SimpleSort.Name)
            {
                filtered = filtered.OrderBy(g => g.FullName).ToList();
            }
            else if (_sortMode == SimpleSort.ReservationDate || _sortMode == SimpleSort.CheckInDate)
            {
                if (_repo != null)
                {
                    filtered = filtered.OrderBy(g =>
                    {
                        var r = _repo.GetReservations().Where(x => x.GuestId == g.Id).OrderBy(x => x.CheckIn).FirstOrDefault();
                        return r?.CheckIn ?? DateTime.MaxValue;
                    }).ToList();
                }
            }
            else if (_sortMode == SimpleSort.PaymentDate)
            {
                if (_repo != null)
                {
                    filtered = filtered.OrderByDescending(g =>
                    {
                        var payments = from p in _repo.GetAdvancePayments() join r in _repo.GetReservations() on p.ReservationId equals r.Id where r.GuestId == g.Id select p.PaidOn;
                        return payments.DefaultIfEmpty(DateTime.MinValue).Max();
                    }).ToList();
                }
            }

            foreach (var g in filtered) LbGuests.Items.Add(g);

            // Update the active filter display after refresh so it always reflects current state
            UpdateActiveFilterDisplay();
        }

        private void BtnSortCycle_Click(object sender, RoutedEventArgs e)
        {
            // cycle through sort modes
            _sortMode = _sortMode switch
            {
                SimpleSort.Name => SimpleSort.ReservationDate,
                SimpleSort.ReservationDate => SimpleSort.PaymentDate,
                SimpleSort.PaymentDate => SimpleSort.CheckInDate,
                _ => SimpleSort.Name
            };
            BtnSortCycle.Content = $"Sort: {_sortMode}";
            RefreshGuestList();
            UpdateActiveFilterDisplay();
        }

        private void BtnFilterCycle_Click(object sender, RoutedEventArgs e)
        {
            // cycle through filter modes
            _filterMode = _filterMode switch
            {
                SimpleFilter.All => SimpleFilter.ReservationDate,
                SimpleFilter.ReservationDate => SimpleFilter.PaymentDate,
                SimpleFilter.PaymentDate => SimpleFilter.CheckInDate,
                _ => SimpleFilter.All
            };
            BtnFilterCycle.Content = $"Filter: {_filterMode}";
            RefreshGuestList();
            UpdateActiveFilterDisplay();
        }

        private void UpdateActiveFilterDisplay()
        {
            try
            {
                string filterText = _filterMode.ToString();
                var start = _rangeStart.HasValue ? _rangeStart.Value.ToString("yyyy-MM-dd") : "(none)";
                var end = _rangeEnd.HasValue ? _rangeEnd.Value.ToString("yyyy-MM-dd") : "(none)";
                TbActiveFilter.Text = $"Filter: {filterText} · Range: {start} → {end}";
            }
            catch { }
        }

        private void LbGuests_SelectionChanged(object? sender, SelectionChangedEventArgs? e)
        {
            if (_repo == null) return;
            if (LbGuests.SelectedItem is Guest g)
            {
                // Show guest detail panel
                GuestDetailBorder.Visibility = Visibility.Visible;
                DetailName.Text = g.FullName ?? string.Empty;
                DetailPhone.Text = g.Phone ?? "(none)";
                DetailAddress.Text = g.Address ?? "(none)";
                DetailVipHost.Text = g.VipHost ?? "(none)";
                DetailBreakfast.Text = (g.BreakfastInclusive ? "Yes" : "No");

                // Hide aggregated list - user requested full detail view on the right instead
                LvGuestReservations.Visibility = Visibility.Collapsed;

                // Find reservations for this guest and inject the full ReservationDetailView for a representative reservation
                var res = _repo.GetReservations().Where(r => r.GuestId == g.Id).OrderBy(r => r.CheckIn).ToList();
                if (res.Count == 0)
                {
                    // No reservations: clear host and show placeholder text in status
                    ReservationDetailHost.Content = null;
                    TbActionStatus.Text = "No reservations for selected guest.";
                    BookingDetailBorder.Visibility = Visibility.Collapsed;
                }
                else
                {
                    BookingDetailBorder.Visibility = Visibility.Visible;
                    var rep = res.First();
                    var roomNums = res.Select(rr => _repo.GetRoomById(rr.RoomId)?.Number ?? rr.RoomId.ToString()).Distinct();
                    var roomNumbersJoined = string.Join(", ", roomNums);

                    // compute totals and advances (rate * nights per reservation)
                    decimal totalSum = 0m;
                    decimal advanceSum = 0m;
                    foreach (var rr in res)
                    {
                        var rate = rr.BaseRate > 0 ? rr.BaseRate : rr.FinalRate;
                        var nights = Math.Max(1, (rr.CheckOut.Date - rr.CheckIn.Date).Days);
                        totalSum += rate * nights;
                        try { advanceSum += _repo.GetAdvancePaymentTotal(rr.Id); } catch { }
                    }
                    // include guest-level payments
                    try
                    {
                        var guestLedger = _repo.GetCityLedgerEntriesForGuest(g.Id).ToList();
                        var guestPayments = guestLedger.Select(c => c.Amount).DefaultIfEmpty(0m).Sum();
                        advanceSum += guestPayments;
                    }
                    catch { }

                    var balance = Math.Max(0m, totalSum - advanceSum);

                    // Populate booking detail runs so info is visible even when aggregated list is hidden
                    try
                    {
                        BookingIdRun.Text = string.IsNullOrEmpty(rep.BookingId) ? rep.Id.ToString() : $"{rep.BookingId} ({rep.Id})";
                        BookingRoomsRun.Text = roomNumbersJoined;
                        BookingDatesRun.Text = $"{res.Min(rr => rr.CheckIn):g} → {res.Max(rr => rr.CheckOut):g}";
                        BookingTotalRun.Text = CurrencyService.Format(totalSum, _repo.GetAppSetting("PreferredCurrency") ?? string.Empty);
                        BookingAdvanceRun.Text = CurrencyService.Format(advanceSum, _repo.GetAppSetting("PreferredCurrency") ?? string.Empty);
                        BookingBalanceRun.Text = CurrencyService.Format(balance, _repo.GetAppSetting("PreferredCurrency") ?? string.Empty);
                        BookingStatusRun.Text = rep.Status.ToString();

                        // Force readable colors in booking detail area
                        try
                        {
                            BookingDetailBorder.Background = Brushes.White;
                            BookingLedgerList.Foreground = Brushes.Black;
                        }
                        catch { }

                        // Fill recent payments list
                        BookingLedgerList.Items.Clear();
                        try
                        {
                            var entries = _repo.GetCityLedgerEntriesForGuest(g.Id).OrderByDescending(x => x.TransactionDate).Take(10).ToList();
                            var pref = _repo.GetAppSetting("PreferredCurrency") ?? string.Empty;
                            foreach (var entry in entries)
                            {
                                BookingLedgerList.Items.Add(new { entry.TransactionDate, entry.Description, AmountFormatted = CurrencyService.Format(entry.Amount, pref) });
                            }
                        }
                        catch { }
                    }
                    catch (Exception ex)
                    {
                        TbActionStatus.Text = $"Error populating booking details: {ex.Message}";
                    }

                    try
                    {
                        ReservationDetailHost.Content = null;
                        var detail = new ReservationDetailView(_repo, rep) { Margin = new Thickness(0), HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch };
                        detail.RoomsSummary = roomNumbersJoined;
                        // Force readable foreground/background/opacity when embedded
                        try
                        {
                            detail.Foreground = Brushes.Black;
                            detail.Background = Brushes.White;
                            detail.Opacity = 1.0;
                        }
                        catch { }
                        ReservationDetailHost.Content = detail;
                        detail.Loaded += (ss, ee) =>
                        {
                            try
                            {
                                detail.Focus();
                                var editBtn = detail.FindName("BtnEdit") as System.Windows.Controls.Button;
                                if (editBtn != null) { editBtn.Focus(); System.Windows.Input.Keyboard.Focus(editBtn); }
                                else { System.Windows.Input.Keyboard.Focus(detail); }
                            }
                            catch { }
                        };
                    }
                    catch (Exception ex)
                    {
                        TbActionStatus.Text = $"Error showing details: {ex.Message}";
                    }
                }
            }
            else
            {
                GuestDetailBorder.Visibility = Visibility.Collapsed;
                LvGuestReservations.Visibility = Visibility.Visible;
                LvGuestReservations.Items.Clear();
            }
        }

        private void BtnEditSelected_Click(object sender, RoutedEventArgs e)
        {
            if (_repo == null) return;
            if (LvGuestReservations.SelectedItem == null) return;
            dynamic sel = LvGuestReservations.SelectedItem;
            long id = sel.Id;
            var r = _repo.GetReservation(id);
            if (r == null) { MessageBox.Show("Reservation not found."); return; }
            var edit = new ReservationCreateView(_repo, r) { Margin = new Thickness(8) };
            var w = new Window { Title = $"Edit Reservation {r.Id}", Width = 760, Height = 640, Content = edit, Owner = Application.Current?.MainWindow };
            w.ShowDialog();
            // Refresh after edit
            if (LbGuests.SelectedItem is Guest g)
            {
                LbGuests_SelectionChanged(null, null);
            }
        }

        private void BtnAddPayment_Click(object sender, RoutedEventArgs e)
        {
            if (_repo == null) return;
            if (LvGuestReservations.SelectedItem == null) { TbActionStatus.Text = "Select a guest first."; return; }
            dynamic sel = LvGuestReservations.SelectedItem;
            var input = Microsoft.VisualBasic.Interaction.InputBox("Enter payment amount (guest account):", "Add Payment", "0.00");
            if (!decimal.TryParse(input, out var amt) || amt <= 0)
            {
                TbActionStatus.Text = "Payment cancelled or invalid amount.";
                return;
            }

            try
            {
                // Record a guest-level payment in the city ledger (ReservationId = 0), associate with GuestId
                long gid = (long)sel.GuestId;
                _repo.AddCityLedgerEntry(0, "Guest payment", amt, null, gid);
                TbActionStatus.Text = $"✓ Guest payment recorded: {CurrencyService.Format(amt, _repo.GetAppSetting("PreferredCurrency") ?? string.Empty)}";
                // Refresh list
                if (LbGuests.SelectedItem is Guest g)
                {
                    LbGuests_SelectionChanged(null, null);
                }
            }
            catch (Exception ex)
            {
                TbActionStatus.Text = $"✗ Error: {ex.Message}";
            }
        }

        private void LvGuestReservations_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_repo == null) return;
            var item = LvGuestReservations.SelectedItem;
            if (item != null)
            {
                dynamic sel = item;
                BookingDetailBorder.Visibility = Visibility.Visible;
                try
                {
                    string bid = "(single)";
                    try { bid = string.IsNullOrEmpty((string)sel.BookingId) ? "(single)" : (string)sel.BookingId; } catch { bid = "(single)"; }
                    BookingIdRun.Text = bid;
                }
                catch { BookingIdRun.Text = "(single)"; }

                try { BookingRoomsRun.Text = sel.RoomNumbers ?? string.Empty; } catch { BookingRoomsRun.Text = string.Empty; }
                try { BookingDatesRun.Text = $"{sel.CheckInDisplay} → {sel.CheckOutDisplay}"; } catch { BookingDatesRun.Text = string.Empty; }
                try { BookingTotalRun.Text = sel.TotalFormatted ?? string.Empty; } catch { BookingTotalRun.Text = string.Empty; }
                try { BookingAdvanceRun.Text = sel.AdvanceFormatted ?? string.Empty; } catch { BookingAdvanceRun.Text = string.Empty; }
                try { BookingBalanceRun.Text = sel.BalanceFormatted ?? string.Empty; } catch { BookingBalanceRun.Text = string.Empty; }

                // Load recent guest ledger entries into BookingLedgerList
                try
                {
                    BookingLedgerList.Items.Clear();
                    if (sel.GuestId != null)
                    {
                        long gid = (long)sel.GuestId;
                        var entries = _repo.GetCityLedgerEntriesForGuest(gid).Take(10).ToList();
                        var pref = _repo.GetAppSetting("PreferredCurrency") ?? string.Empty;
                        foreach (var entry in entries)
                        {
                            BookingLedgerList.Items.Add(new { entry.TransactionDate, entry.Description, AmountFormatted = CurrencyService.Format(entry.Amount, pref) });
                        }
                    }
                }
                catch { }
                BookingStatusRun.Text = sel.Status.ToString();
                // Inject full ReservationDetailView for the representative reservation (if available)
                try
                {
                    ReservationDetailHost.Content = null;
                    long repId = 0;
                    try { repId = (long)sel.Id; } catch { repId = 0; }
                    if (repId > 0)
                    {
                        var r = _repo.GetReservation(repId);
                        if (r != null)
                        {
                            var detail = new ReservationDetailView(_repo, r) { Margin = new System.Windows.Thickness(0), HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch };
                            // ensure host can receive focus so keyboard/keys work inside the injected control
                            ReservationDetailHost.Focusable = true;
                            ReservationDetailHost.Content = detail;
                            // set keyboard focus to the injected detail after it's loaded
                            detail.Loaded += (ss, ee) =>
                            {
                                try
                                {
                                    detail.Focus();
                                    // prefer focusing the Edit button so keyboard keys (like Enter) work
                                    var editBtn = detail.FindName("BtnEdit") as System.Windows.Controls.Button;
                                    if (editBtn != null) { editBtn.Focus(); System.Windows.Input.Keyboard.Focus(editBtn); }
                                    else { System.Windows.Input.Keyboard.Focus(detail); }
                                }
                                catch { }
                            };
                        }
                    }
                }
                catch { }
            }
            else
            {
                BookingDetailBorder.Visibility = Visibility.Collapsed;
            }
        }
    }
}
