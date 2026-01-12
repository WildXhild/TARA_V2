using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Tara.App.Repositories;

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
            var rooms = _repo.GetRooms().ToArray();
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

            var reservations = _repo.GetReservations().ToArray();

            for (int i = 0; i < rooms.Length; i++)
            {
                var room = rooms[i];
                var roomLabel = new TextBlock { Text = room.Number };
                System.Windows.Controls.Grid.SetRow(roomLabel, i + 1); System.Windows.Controls.Grid.SetColumn(roomLabel, 0); grid.Children.Add(roomLabel);

                for (int c = 0; c < days.Length; c++)
                {
                    var d = days[c];
                    var has = reservations.Any(r => r.RoomId == room.Id && r.CheckIn < d.AddDays(1) && r.CheckOut > d);
                    var cell = new Border { Background = has ? System.Windows.Media.Brushes.LightSalmon : System.Windows.Media.Brushes.LightGreen, BorderBrush = System.Windows.Media.Brushes.Gray, BorderThickness = new System.Windows.Thickness(0.5) };
                    System.Windows.Controls.Grid.SetRow(cell, i + 1); System.Windows.Controls.Grid.SetColumn(cell, c + 1); grid.Children.Add(cell);
                }
            }

            GridHost.Content = grid;
        }
    }
}
