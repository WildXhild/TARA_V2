using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Tara.App.Repositories;
using Tara.App.Models;
using Tara.App.Services;
using System.Windows.Input;

namespace Tara.App.Views
{
    public partial class OccupancyGridView : UserControl
    {
        private ISqliteRepository? _repo;

        public OccupancyGridView()
        {
            InitializeComponent();
            Loaded += OccupancyGridView_Loaded;
        }

        private void OccupancyGridView_Loaded(object sender, RoutedEventArgs e)
        {
            if (_repo != null) return;
            _repo = (Application.Current?.MainWindow as MainWindow)?.Repository;
            if (_repo == null) return;
            RenderGrid(DateTime.Today);
        }

        private void RenderGrid(DateTime startDate)
        {
            if (_repo == null) return;
            var repo = _repo!;
            var rooms = repo.GetRooms().ToArray();
            var days = Enumerable.Range(0, 7).Select(i => startDate.AddDays(i)).ToArray();

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new System.Windows.GridLength(120) });
            foreach (var d in days) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new System.Windows.GridLength(100) });

            for (int r = 0; r <= rooms.Length; r++) grid.RowDefinitions.Add(new RowDefinition { Height = new System.Windows.GridLength(30) });

            // Header
            var head = new TextBlock { Text = "Room", FontWeight = System.Windows.FontWeights.Bold };
            System.Windows.Controls.Grid.SetRow(head, 0); System.Windows.Controls.Grid.SetColumn(head, 0); grid.Children.Add(head);
            for (int c = 0; c < days.Length; c++)
            {
                var tb = new TextBlock { Text = days[c].ToString("MM-dd"), FontWeight = System.Windows.FontWeights.Bold };
                System.Windows.Controls.Grid.SetRow(tb, 0); System.Windows.Controls.Grid.SetColumn(tb, c + 1); grid.Children.Add(tb);
            }

            var reservations = _repo!.GetReservations().ToArray();

            for (int i = 0; i < rooms.Length; i++)
            {
                var room = rooms[i];
                var roomLabel = new TextBlock { Text = room.Number ?? string.Empty };
                System.Windows.Controls.Grid.SetRow(roomLabel, i + 1); System.Windows.Controls.Grid.SetColumn(roomLabel, 0); grid.Children.Add(roomLabel);

                for (int c = 0; c < days.Length; c++)
                {
                    var d = days[c];
                    var occ = reservations.FirstOrDefault(r => r.RoomId == room.Id && r.CheckIn < d.AddDays(1) && r.CheckOut > d && r.Status != Tara.App.Models.ReservationStatus.Cancelled);
                    System.Windows.Media.Brush bg;
                    System.Windows.Media.Brush fg = System.Windows.Media.Brushes.White;
                    if (occ != null)
                    {
                        var occ2 = occ; // capture non-null for flow analysis
                        if (occ2.Status == Tara.App.Models.ReservationStatus.CheckedIn)
                        {
                            bg = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 123, 255)); // blue
                            fg = System.Windows.Media.Brushes.White;
                        }
                        else if (occ2.Status == Tara.App.Models.ReservationStatus.Booked)
                        {
                            if (occ2.IsGuaranteed)
                            {
                                bg = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(40, 167, 69)); // green
                                fg = System.Windows.Media.Brushes.White;
                            }
                            else
                            {
                                bg = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 193, 7)); // yellow
                                fg = System.Windows.Media.Brushes.Black;
                            }
                        }
                        else
                        {
                            bg = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(160, 160, 160)); // gray
                            fg = System.Windows.Media.Brushes.Black;
                        }
                    }
                    else
                    {
                        bg = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(220, 53, 69)); // red = unreserved
                        fg = System.Windows.Media.Brushes.White;
                    }

                    var cell = new Border { Background = bg, BorderBrush = System.Windows.Media.Brushes.Gray, BorderThickness = new System.Windows.Thickness(0.5), Padding = new System.Windows.Thickness(4), CornerRadius = new System.Windows.CornerRadius(4) };
                    var content = new StackPanel { Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Center };
                    // Room number
                    var roomTxt = new TextBlock { Text = room.Number ?? string.Empty, FontSize = 12, FontWeight = System.Windows.FontWeights.SemiBold, Foreground = fg, HorizontalAlignment = HorizontalAlignment.Center };
                    content.Children.Add(roomTxt);
                    // Category
                    try
                    {
                        var cat = repo.GetRoomCategory(room.CategoryId);
                        if (cat != null)
                        {
                            var catTxt = new TextBlock { Text = cat.Code ?? cat.Description ?? string.Empty, FontSize = 11, Foreground = fg, HorizontalAlignment = HorizontalAlignment.Center };
                            content.Children.Add(catTxt);
                        }
                    }
                    catch { }
                    // Price / reservation price
                    try
                    {
                        decimal price = 0m;
                        if (occ != null)
                        {
                            var occ2 = occ; // capture for safe use
                            price = occ2.FinalRate > 0 ? occ2.FinalRate : occ2.BaseRate;
                        }
                        else
                        {
                            // show category base price when no reservation
                            var cat = repo.GetRoomCategory(room.CategoryId);
                            if (cat != null) price = cat.Price;
                        }
                        string prefCur = string.Empty;
                        try { prefCur = repo.GetAppSetting("PreferredCurrency") ?? string.Empty; } catch { prefCur = string.Empty; }
                        var priceTxt = new TextBlock { Text = price > 0 ? CurrencyService.Format(price, prefCur) : string.Empty, FontSize = 11, Foreground = fg, HorizontalAlignment = HorizontalAlignment.Center };
                        content.Children.Add(priceTxt);
                    }
                    catch { }

                    cell.Child = content;

                    // attach tooltip with reservation details or room info
                    try
                    {
                        string tip = string.Empty;
                        if (occ != null)
                        {
                            var occ2 = occ; // capture for safe use in nested try/catch
                            var guest = repo.GetGuest(occ2.GuestId);
                            try
                            {
                                var cur = string.Empty;
                                try { cur = repo.GetAppSetting("PreferredCurrency") ?? string.Empty; } catch { cur = string.Empty; }
                                var p = (occ2.FinalRate > 0 ? occ2.FinalRate : occ2.BaseRate);
                                tip = $"Reservation #{occ2.Id}\nGuest: {guest?.FullName ?? "(unknown)"}\nDates: {occ2.CheckIn:d} - {occ2.CheckOut:d}\nStatus: {occ2.Status}\nGuaranteed: {occ2.IsGuaranteed}\nPrice: {CurrencyService.Format(p, cur ?? string.Empty)}\nReservedBy: {occ2.ReservedBy}";
                            }
                            catch
                            {
                                var p = (occ2.FinalRate > 0 ? occ2.FinalRate : occ2.BaseRate);
                                var cur = string.Empty;
                                try { cur = repo.GetAppSetting("PreferredCurrency") ?? string.Empty; } catch { cur = string.Empty; }
                                tip = $"Reservation #{occ2.Id}\nGuest: {guest?.FullName ?? "(unknown)"}\nDates: {occ2.CheckIn:d} - {occ2.CheckOut:d}\nStatus: {occ2.Status}\nGuaranteed: {occ2.IsGuaranteed}\nPrice: {CurrencyService.Format(p, cur)}\nReservedBy: {occ2.ReservedBy}";
                            }
                        }
                        else
                        {
                            var cat = repo.GetRoomCategory(room.CategoryId);
                            try
                            {
                                var cur2 = repo.GetAppSetting("PreferredCurrency") ?? string.Empty;
                                tip = $"Room {room.Number ?? string.Empty}\nCategory: {cat?.Code ?? cat?.Description ?? "(none)"}\nPrice: {CurrencyService.Format(cat?.Price ?? 0m, cur2 ?? string.Empty)}";
                            }
                            catch
                            {
                                var cur2 = string.Empty;
                                try { cur2 = repo.GetAppSetting("PreferredCurrency") ?? string.Empty; } catch { cur2 = string.Empty; }
                                tip = $"Room {room.Number}\nCategory: {cat?.Code ?? cat?.Description ?? "(none)"}\nPrice: {CurrencyService.Format(cat?.Price ?? 0m, cur2)}";
                            }
                        }
                        cell.ToolTip = tip;
                    }
                    catch { }

                    // make cell clickable: open reservation detail if exists, otherwise open create reservation
                    try
                    {
                        cell.Tag = Tuple.Create(occ, room, d);
                        cell.MouseLeftButtonUp += Cell_MouseLeftButtonUp;
                    }
                    catch { }

                    System.Windows.Controls.Grid.SetRow(cell, i + 1); System.Windows.Controls.Grid.SetColumn(cell, c + 1); grid.Children.Add(cell);
                }
            }

            if (GridHost != null) GridHost.Content = grid;
        }

        // Safety: ensure GridHost is available before rendering
        private void SafeRenderGrid(DateTime startDate)
        {
            if (GridHost == null) return;
            RenderGrid(startDate);
        }

        private void Cell_MouseLeftButtonUp(object? sender, MouseButtonEventArgs e)
        {
            try
            {
                if (sender is not Border b) return;
                if (b.Tag is not Tuple<Reservation?, Room, DateTime> t) return;
                var occ = t.Item1;
                var room = t.Item2;
                var date = t.Item3;
                var repo = (Application.Current?.MainWindow as MainWindow)?.Repository;
                if (repo == null) return;

                if (occ != null)
                {
                    var detailControl = new ReservationDetailView(repo, occ);
                    var w = new Window { Title = $"Reservation {occ.Id}", Width = 700, Height = 520, Content = detailControl, Owner = Application.Current?.MainWindow };
                    w.ShowDialog();
                }
                    else
                    {
                        // open create reservation prefilled for this room/date
                        try
                        {
                            var create = new ReservationCreateView(repo, date, date.AddDays(1), room.Id);
                            var w = new Window { Title = $"Create reservation - Room {room.Number}", Width = 700, Height = 560, Content = create, Owner = Application.Current?.MainWindow };
                            w.ShowDialog();
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Cannot open create reservation: {ex.Message}");
                        }
                    }
            }
            catch { }
        }
    }
}
