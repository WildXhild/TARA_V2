using System.Windows;
using System.Windows.Controls;
using Tara.App.ViewModels;

namespace Tara.App.Views
{
    public partial class ReservationsView : UserControl
    {
        private ReservationsViewModel? _vm;
        // suppress reentrant calendar DisplayMode changes
        private bool _suppressCalDisplayModeChange = false;

        private void LogException(Exception ex, string context)
        {
            try
            {
                var msg = $"{DateTime.UtcNow:O} [{context}] {ex}\n-------------------------\n";
                var p = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tara_calendar_debug.log");
                System.IO.File.AppendAllText(p, msg);
                try { System.IO.File.AppendAllText("c:\\Users\\SHARBET\\Desktop\\TARA\\tara_calendar_debug.log", msg); } catch { }
            }
            catch { }
        }

        public ReservationsView()
        {
            InitializeComponent();
            Loaded += ReservationsView_Loaded;
        }

        private void ReservationsView_Loaded(object sender, RoutedEventArgs e)
        {
            if (_vm != null) return;
            var mw = Application.Current?.MainWindow as MainWindow;
            if (mw == null) return; // cannot initialize yet
            var repo = mw.Repository;
            _vm = new ReservationsViewModel(repo);
            DataContext = _vm;

            // Initialize filter/sort controls to sensible defaults
            try
            {
                if (CbFilterMode != null) CbFilterMode.SelectedIndex = 0;
                if (CbPeriod != null) CbPeriod.SelectedIndex = 0;
                if (CbSort != null) CbSort.SelectedIndex = 0;
                if (DpFilterDate != null) DpFilterDate.SelectedDate = System.DateTime.Today;
            }
            catch { }

            // Hook Enter key on search textbox
            try { if (TxtSearch != null) TxtSearch.KeyDown += TxtSearch_KeyDown; } catch { }

            // Show guest-level reservations view by default in the content grid
            try
            {
                var gview = new GuestReservationsView(_vm.Repository);
                ContentGrid.Children.Clear();
                Grid.SetColumnSpan(gview, 2);
                ContentGrid.Children.Add(gview);
            }
            catch { }

            // Apply initial filter state
            ApplyFilterFromControls();
        }

        private void BtnNew_Click(object sender, RoutedEventArgs e)
        {
            if (_vm == null) return;
            var create = new ReservationCreateView(_vm.Repository) { Margin = new Thickness(8) };
            var w = new Window { Title = "New Reservation", Width = 760, Height = 640, Content = create, Owner = Application.Current?.MainWindow };
            w.ShowDialog();
        }

        private void BtnCalendar_Click(object sender, RoutedEventArgs e)
        {
            if (_vm == null) return;
            var cal = new CalendarBookingView(_vm.Repository) { Margin = new Thickness(8) };
            var w = new Window { Title = "Calendar", Width = 1000, Height = 700, Content = cal, Owner = Application.Current?.MainWindow };
            w.ShowDialog();
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            if (_vm == null) return;
            var q = TxtSearch?.Text ?? string.Empty;
            _vm.Search(q);
        }

        private void TxtSearch_KeyDown(object? sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                try
                {
                    if (_vm == null) return;
                    var q = TxtSearch?.Text ?? string.Empty;
                    _vm.Search(q);
                }
                catch { }
            }
        }

        private void CbSort_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_vm == null) return;
            if (CbSort.SelectedItem is ComboBoxItem it && it.Tag is string t)
            {
                if (Enum.TryParse(typeof(ViewModels.ReservationsViewModel.SortOption), t, out var so))
                {
                    _vm.ApplySort((ViewModels.ReservationsViewModel.SortOption)so);
                }
            }
        }

        private void CbFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilterFromControls();
            UpdateCalendarMode();
        }

        private void DpFilterDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilterFromControls();
        }

        private void ApplyFilterFromControls()
        {
            if (_vm == null) return;
            try
            {
                var fm = ViewModels.ReservationsViewModel.FilterMode.All;
                if (CbFilterMode != null && CbFilterMode.SelectedItem is ComboBoxItem fbi && fbi.Tag is string ft) Enum.TryParse(ft, out fm);
                var pm = ViewModels.ReservationsViewModel.PeriodMode.Day;
                if (CbPeriod != null && CbPeriod.SelectedItem is ComboBoxItem pbi && pbi.Tag is string pt) Enum.TryParse(pt, out pm);
                var d = (DpFilterDate != null) ? (DpFilterDate.SelectedDate ?? System.DateTime.Today) : System.DateTime.Today;
                _vm.ApplyFilter(fm, pm, d);

                // Compute and show the human-friendly range in TbShowingRange
                try
                {
                    if (TbShowingRange != null)
                    {
                        if (fm == ViewModels.ReservationsViewModel.FilterMode.All)
                        {
                            TbShowingRange.Text = "Showing: All reservations";
                        }
                        else
                        {
                            System.DateTime start = d.Date, end = d.Date.AddDays(1);
                            if (pm == ViewModels.ReservationsViewModel.PeriodMode.Week)
                            {
                                var dow = (int)d.DayOfWeek;
                                start = d.Date.AddDays(-dow);
                                end = start.AddDays(7);
                            }
                            else if (pm == ViewModels.ReservationsViewModel.PeriodMode.Month)
                            {
                                start = new System.DateTime(d.Year, d.Month, 1);
                                end = start.AddMonths(1);
                            }
                            var endInclusive = end.AddDays(-1);
                            if (start == endInclusive)
                                TbShowingRange.Text = $"Showing: {start:yyyy-MM-dd}";
                            else
                                TbShowingRange.Text = $"Showing: {start:yyyy-MM-dd} → {endInclusive:yyyy-MM-dd}";
                        }
                    }
                }
                catch { }
                // If the guest view is visible, apply filters to it; else (fallback) show reservations results
                var q = TxtSearch?.Text ?? string.Empty;
                var guestView = ContentGrid.Children.OfType<GuestReservationsView>().FirstOrDefault();
                if (guestView != null)
                {
                    try { guestView.ApplyFilter(fm, pm, d, q); }
                    catch { }
                }
                else if (!string.IsNullOrWhiteSpace(q) || fm != ViewModels.ReservationsViewModel.FilterMode.All)
                {
                    ShowReservationResults();
                }
                // Ensure calendar mode matches selected period
                UpdateCalendarMode();
            }
            catch { }
        }

        private void ShowReservationResults()
        {
            try
            {
                if (_vm == null) return;
                // If the content grid already contains a Reservation results view, do nothing
                if (ContentGrid.Children.Count > 0 && ContentGrid.Children[0] is System.Windows.Controls.ListView) return;

                ContentGrid.Children.Clear();
                var list = new System.Windows.Controls.ListView { Margin = new Thickness(6) };
                var gv = new System.Windows.Controls.GridView();
                gv.Columns.Add(new System.Windows.Controls.GridViewColumn { Header = "Id", DisplayMemberBinding = new System.Windows.Data.Binding("Id"), Width = 60 });
                gv.Columns.Add(new System.Windows.Controls.GridViewColumn { Header = "Booking", DisplayMemberBinding = new System.Windows.Data.Binding("BookingId"), Width = 120 });
                gv.Columns.Add(new System.Windows.Controls.GridViewColumn { Header = "Room", DisplayMemberBinding = new System.Windows.Data.Binding("RoomId"), Width = 80 });
                gv.Columns.Add(new System.Windows.Controls.GridViewColumn { Header = "CheckIn", DisplayMemberBinding = new System.Windows.Data.Binding("CheckIn"), Width = 110 });
                gv.Columns.Add(new System.Windows.Controls.GridViewColumn { Header = "CheckOut", DisplayMemberBinding = new System.Windows.Data.Binding("CheckOut"), Width = 110 });
                gv.Columns.Add(new System.Windows.Controls.GridViewColumn { Header = "ReservedBy", DisplayMemberBinding = new System.Windows.Data.Binding("ReservedBy"), Width = 140 });
                list.View = gv;
                list.SetBinding(System.Windows.Controls.ItemsControl.ItemsSourceProperty, new System.Windows.Data.Binding("Reservations") { Source = _vm });
                list.SelectionChanged += (s, e) => { try { if (list.SelectedItem is Models.Reservation r) _vm.SelectedReservation = r; } catch { } };
                Grid.SetColumnSpan(list, 2);
                ContentGrid.Children.Add(list);
            }
            catch { }
        }

        private void UpdateCalendarMode()
        {
            try
            {
                var pm = ViewModels.ReservationsViewModel.PeriodMode.Day;
                if (CbPeriod != null && CbPeriod.SelectedItem is ComboBoxItem pbi && pbi.Tag is string pt) Enum.TryParse(pt, out pm);
                if (pm == ViewModels.ReservationsViewModel.PeriodMode.Day)
                {
                    if (DpFilterDate != null) DpFilterDate.Visibility = Visibility.Visible;
                    if (CalFilter != null) CalFilter.Visibility = Visibility.Collapsed;
                }
                else
                {
                    if (DpFilterDate != null) DpFilterDate.Visibility = Visibility.Collapsed;
                    if (CalFilter != null)
                    {
                        CalFilter.Visibility = Visibility.Visible;
                        if (pm == ViewModels.ReservationsViewModel.PeriodMode.Week)
                        {
                            CalFilter.DisplayMode = System.Windows.Controls.CalendarMode.Month;
                            CalFilter.SelectionMode = CalendarSelectionMode.SingleRange;
                            // if there's a selected date, highlight its week
                            var sel = (DpFilterDate != null) ? (DpFilterDate.SelectedDate ?? System.DateTime.Today) : System.DateTime.Today;
                            HighlightWeekOnCalendar(sel);
                        }
                        else if (pm == ViewModels.ReservationsViewModel.PeriodMode.Month)
                        {
                            // show year view so user can pick a month
                            CalFilter.DisplayMode = System.Windows.Controls.CalendarMode.Year;
                            CalFilter.SelectionMode = CalendarSelectionMode.SingleDate;
                        }
                    }
                }
            }
            catch { }
        }

        private void HighlightWeekOnCalendar(System.DateTime anchor)
        {
            try
            {
                if (CalFilter == null) return;
                CalFilter.SelectedDates.Clear();
                var start = anchor.Date.AddDays(-((int)anchor.DayOfWeek));
                for (int i = 0; i < 7; i++) CalFilter.SelectedDates.Add(start.AddDays(i));
                CalFilter.DisplayDate = anchor.Date;
            }
            catch { }
        }

        private void CalFilter_SelectedDatesChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (_vm == null) return;
            try
            {
                if (CalFilter == null) return;
                var sel = CalFilter.SelectedDate ?? (CalFilter.SelectedDates.Count > 0 ? CalFilter.SelectedDates[0] : (System.DateTime?)null);
                if (sel == null) return;
                // if week mode, selecting a day will highlight the week and apply filter
                var pm = ViewModels.ReservationsViewModel.PeriodMode.Day;
                if (CbPeriod != null && CbPeriod.SelectedItem is ComboBoxItem pbi && pbi.Tag is string pt) Enum.TryParse(pt, out pm);
                if (pm == ViewModels.ReservationsViewModel.PeriodMode.Week)
                {
                    HighlightWeekOnCalendar(sel.Value);
                    if (DpFilterDate != null) DpFilterDate.SelectedDate = sel.Value;
                    ApplyFilterFromControls();
                }
            }
            catch (System.Exception ex)
            {
                LogException(ex, "CalFilter_SelectedDatesChanged");
            }
        }

        private void CalFilter_DisplayModeChanged(object? sender, System.Windows.Controls.CalendarModeChangedEventArgs e)
        {
            if (_suppressCalDisplayModeChange) return;
            try
            {
                if (CalFilter == null) return;
                // User navigated from Year -> Month by clicking a month tile
                if (e.OldMode == System.Windows.Controls.CalendarMode.Year && e.NewMode == System.Windows.Controls.CalendarMode.Month)
                {
                    try
                    {
                        var d = new System.DateTime(CalFilter.DisplayDate.Year, CalFilter.DisplayDate.Month, 1);
                        if (DpFilterDate != null) DpFilterDate.SelectedDate = d;
                        ApplyFilterFromControls();
                    }
                    catch (System.Exception ex)
                    {
                        try { System.Windows.MessageBox.Show($"Calendar month-selection error:\n{ex}", "Calendar error"); } catch { }
                    }
                    // restore Year view after a short dispatch to avoid reentrancy
                    try
                    {
                        _suppressCalDisplayModeChange = true;
                        CalFilter.Dispatcher.BeginInvoke(new System.Action(() =>
                        {
                            try { CalFilter.DisplayMode = System.Windows.Controls.CalendarMode.Year; } catch { }
                            _suppressCalDisplayModeChange = false;
                        }));
                    }
                    catch { _suppressCalDisplayModeChange = false; }
                }
            }
            catch (System.Exception ex)
            {
                LogException(ex, "CalFilter_DisplayModeChanged");
            }
        }

        private void BtnByGuest_Click(object sender, RoutedEventArgs e)
        {
            if (_vm == null) return;
            // Replace the reservations grid with the guest-level reservations view
            try
            {
                var gview = new GuestReservationsView(_vm.Repository);
                // Clear the current content grid and show the guest view spanning both columns
                ContentGrid.Children.Clear();
                Grid.SetColumnSpan(gview, 2);
                ContentGrid.Children.Add(gview);
            }
            catch
            {
                // fallback: add to content grid
                var gview = new GuestReservationsView(_vm.Repository);
                try { ContentGrid.Children.Add(gview); } catch { }
            }
        }

        
    }
}
