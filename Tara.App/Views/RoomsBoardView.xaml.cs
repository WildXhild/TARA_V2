using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tara.App.Repositories;
using Tara.App.Models;
using Tara.App.Services;

namespace Tara.App.Views
{
    public partial class RoomsBoardView : UserControl
    {
        private ISqliteRepository? _repo;
        private const double MinTileWidth = 120.0;

        public RoomsBoardView()
        {
            InitializeComponent();
            Loaded += RoomsBoardView_Loaded;
            SizeChanged += RoomsBoardView_SizeChanged;
        }

        private void RoomsBoardView_Loaded(object sender, RoutedEventArgs e)
        {
            if (_repo != null) return;
            _repo = (Application.Current?.MainWindow as MainWindow)?.Repository;
            if (_repo == null) return;
            try { _repo!.ReservationsChanged += Repo_ReservationsChanged; } catch { }
            RefreshAssets();
            RenderTiles();
        }

        private void Repo_ReservationsChanged(object? sender, EventArgs e)
        {
            try { Dispatcher.Invoke(() => RenderTiles()); } catch { }
        }

        private void RoomsBoardView_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // reflow tiles when available width changes
            if (_repo == null) return;
            RenderTiles();
        }

        private void RenderTiles()
        {
            if (_repo == null) return;
            if (TilesHost == null) return;
            TilesHost.Children.Clear();

            var rooms = _repo!.GetRooms().OrderBy(r => r.Number).ToArray();
            var reservations = _repo!.GetReservations().ToArray();

            var availWidth = Math.Max(100, ActualWidth - 32);
            var columns = Math.Max(1, (int)Math.Floor(availWidth / MinTileWidth));
            var tileWidth = Math.Floor(availWidth / columns) - 6;
            var tileHeight = 96;

            foreach (var room in rooms)
            {
                var tile = new Button { Width = tileWidth, Height = tileHeight, Margin = new Thickness(4), Padding = new Thickness(4) };
                var stack = new StackPanel { Orientation = Orientation.Vertical };
                var num = new TextBlock { Text = room.Number, FontSize = 22, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
                RoomCategory? cat = null;
                try { cat = _repo.GetRoomCategory(room.CategoryId); } catch { cat = null; }
                    var price = cat?.Price ?? 0m; 
                // format according to preferred currency set in Admin
                string prefCur = string.Empty;
                try { prefCur = _repo!.GetAppSetting("PreferredCurrency") ?? string.Empty; } catch { prefCur = string.Empty; }
                var catText = new TextBlock { Text = (cat?.Code ?? cat?.Description) ?? string.Empty, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center };
                    // if there is an active reservation for this room, show the reservation amount instead of default category price
                    var occRes = reservations.FirstOrDefault(r => r.RoomId == room.Id && r.CheckIn <= DateTime.Today && r.CheckOut > DateTime.Today && r.Status != Models.ReservationStatus.Cancelled);
                    TextBlock rate;
                    if (occRes != null && occRes.FinalRate > 0m)
                    {
                        var displayAmt = occRes.FinalRate;
                        rate = new TextBlock { Text = CurrencyService.Format(displayAmt, prefCur), FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center };
                    }
                    else
                    {
                        rate = new TextBlock { Text = price > 0 ? CurrencyService.Format(price, prefCur) : string.Empty, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center };
                    }
                stack.Children.Add(num);
                stack.Children.Add(catText);
                stack.Children.Add(rate);
                tile.Content = stack;

                // Determine status
                var today = DateTime.Today;
                var occ = reservations.FirstOrDefault(r => r.RoomId == room.Id && r.CheckIn <= today && r.CheckOut > today && r.Status != Models.ReservationStatus.Cancelled);
                if (occ != null)
                {
                    // New mapping per request:
                    // - occupied rooms (checked in) => blue
                    // - unoccupied guaranteed reservations (booked && IsGuaranteed) => green
                    // - unguaranteed reservations (booked && !IsGuaranteed) => yellow
                    // - unreserved rooms => red
                    if (occ.Status == Models.ReservationStatus.CheckedIn)
                    {
                        tile.Background = new SolidColorBrush(Color.FromRgb(0, 123, 255)); // blue
                        tile.Foreground = Brushes.White;
                    }
                    else if (occ.Status == Models.ReservationStatus.Booked || occ.Status == Models.ReservationStatus.Active)
                    {
                        if (occ.IsGuaranteed)
                        {
                            tile.Background = new SolidColorBrush(Color.FromRgb(40, 167, 69)); // green
                            tile.Foreground = Brushes.White;
                        }
                        else
                        {
                            tile.Background = new SolidColorBrush(Color.FromRgb(255, 193, 7)); // yellow
                            tile.Foreground = Brushes.Black;
                        }
                    }
                    else if (occ.Status == Models.ReservationStatus.Postponed || occ.Status == Models.ReservationStatus.NoShow)
                    {
                        tile.Background = new SolidColorBrush(Color.FromRgb(160, 160, 160)); // gray for postponed/no-show
                        tile.Foreground = Brushes.Black;
                    }
                    else if (occ.Status == Models.ReservationStatus.Cancelled)
                    {
                        tile.Background = new SolidColorBrush(Color.FromRgb(160, 160, 160)); // gray
                        tile.Foreground = Brushes.Black;
                    }
                    else
                    {
                        tile.Background = new SolidColorBrush(Color.FromRgb(220, 53, 69)); // fallback red
                        tile.Foreground = Brushes.White;
                    }
                }
                else
                {
                    // no reservation today => unreserved => red
                    tile.Background = new SolidColorBrush(Color.FromRgb(220, 53, 69)); // red
                    tile.Foreground = Brushes.White;
                }

                tile.Tag = room;
                tile.Click += Tile_Click;
                // visual polish: subtle shadow and slightly tighter spacing
                try { tile.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 6, ShadowDepth = 2, Opacity = 0.18 }; } catch { }
                TilesHost.Children.Add(tile);
            }
        }

        public void RefreshAssets()
        {
            try
            {
                if (_repo == null) _repo = (Application.Current?.MainWindow as MainWindow)?.Repository;
                if (_repo == null) return;
                var bgPath = _repo.GetAppSetting("BackgroundPath");
                if (!string.IsNullOrEmpty(bgPath) && System.IO.File.Exists(bgPath))
                {
                    var bi = new System.Windows.Media.Imaging.BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    bi.UriSource = new Uri(bgPath);
                    bi.EndInit();
                    // apply background only to content area so header/legend stays solid
                    if (ContentGrid != null) ContentGrid.Background = new System.Windows.Media.ImageBrush(bi) { Stretch = System.Windows.Media.Stretch.UniformToFill };
                }
                var logoPath = _repo.GetAppSetting("LogoPath");
                if (!string.IsNullOrEmpty(logoPath) && System.IO.File.Exists(logoPath))
                {
                    var lbi = new System.Windows.Media.Imaging.BitmapImage();
                    lbi.BeginInit();
                    lbi.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    lbi.UriSource = new Uri(logoPath);
                    lbi.EndInit();
                    if (ImgBoardLogo != null) { ImgBoardLogo.Source = lbi; ImgBoardLogo.Visibility = System.Windows.Visibility.Visible; }
                }
                else
                {
                    if (ImgBoardLogo != null) ImgBoardLogo.Visibility = System.Windows.Visibility.Collapsed;
                }
            }
            catch { }
        }

        // Exposed refresh for external callers (e.g. after reservation changes)
        public void RefreshTiles()
        {
            try { Dispatcher.Invoke(() => RenderTiles()); } catch { }
        }

        private void Tile_Click(object? sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is Models.Room room)
            {
                try
                {
                    if (_repo == null)
                    {
                        MessageBox.Show("Repository unavailable.");
                        return;
                    }

                    var reservations = _repo.GetReservations(room.Id);
                    var today = DateTime.Today;
                    var occ = reservations.FirstOrDefault(r => r.RoomId == room.Id && r.CheckIn <= today && r.CheckOut > today && r.Status != Models.ReservationStatus.Cancelled);
                    if (occ != null)
                    {
                        var detailControl = new ReservationDetailView(_repo, occ);
                        var w = new Window { Title = $"Room {room.Number}", Width = 640, Height = 480, Content = detailControl, Owner = Application.Current?.MainWindow as Window };
                        w.ShowDialog();
                    }
                    else
                    {
                            try
                            {
                                var create = new ReservationCreateView(_repo, DateTime.Today, DateTime.Today.AddDays(1), room.Id, true);
                                var w = new Window { Title = $"Create reservation - Room {room.Number}", Width = 700, Height = 560, Content = create, Owner = Application.Current?.MainWindow as Window };
                                w.ShowDialog();
                            }
                            catch (Exception ex)
                            {
                                MessageBox.Show($"Open create reservation failed: {ex.Message}");
                            }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Open room failed: {ex.Message}");
                }
            }
        }
    }
}
