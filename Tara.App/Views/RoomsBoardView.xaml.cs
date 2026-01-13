using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tara.App.Repositories;

namespace Tara.App.Views
{
    public partial class RoomsBoardView : UserControl
    {
        private ISqliteRepository? _repo;
        private const double MinTileWidth = 140.0;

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
            try { _repo.ReservationsChanged += Repo_ReservationsChanged; } catch { }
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

            var rooms = _repo.GetRooms().OrderBy(r => r.Number).ToArray();
            var reservations = _repo.GetReservations().ToArray();

            var availWidth = Math.Max(100, ActualWidth - 32);
            var columns = Math.Max(1, (int)Math.Floor(availWidth / MinTileWidth));
            var tileWidth = Math.Floor(availWidth / columns) - 8;
            var tileHeight = 110;

            foreach (var room in rooms)
            {
                var tile = new Button { Width = tileWidth, Height = tileHeight, Margin = new Thickness(6), Padding = new Thickness(6) };
                var stack = new StackPanel { Orientation = Orientation.Vertical };
                var num = new TextBlock { Text = room.Number, FontSize = 28, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
                var cat = _repo.GetRoomCategory(room.CategoryId);
                var price = cat?.Price ?? 0m;
                var rate = new TextBlock { Text = price > 0 ? $"{price:C}" : string.Empty, FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center };
                stack.Children.Add(num);
                stack.Children.Add(rate);
                tile.Content = stack;

                // Determine status
                var today = DateTime.Today;
                var occ = reservations.FirstOrDefault(r => r.RoomId == room.Id && r.CheckIn <= today && r.CheckOut > today && r.Status != Models.ReservationStatus.Cancelled);
                if (occ != null)
                {
                    // occupied
                    tile.Background = new SolidColorBrush(Color.FromRgb(220, 53, 69)); // red
                    tile.Foreground = Brushes.White;
                }
                else
                {
                    tile.Background = new SolidColorBrush(Color.FromRgb(255, 235, 205)); // light
                    tile.Foreground = Brushes.Black;
                }

                tile.Tag = room;
                tile.Click += Tile_Click;
                TilesHost.Children.Add(tile);
            }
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
                        MessageBox.Show($"Room {room.Number} is currently vacant.");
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
