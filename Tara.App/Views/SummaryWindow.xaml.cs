using System;
using System.Linq;
using System.Windows;
using Tara.App.Repositories;

namespace Tara.App.Views
{
    public partial class SummaryWindow : Window
    {
        private ISqliteRepository? _repo;

        public SummaryWindow()
        {
            InitializeComponent();
            Loaded += SummaryWindow_Loaded;
        }

        private void SummaryWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _repo = (Application.Current?.MainWindow as MainWindow)?.Repository;
            if (_repo == null) return;

            var rooms = _repo.GetRooms().ToArray();
            var reservations = _repo.GetReservations().ToArray();
            var today = DateTime.Today;
            var occupied = reservations.Count(r => r.CheckIn <= today && r.CheckOut > today && r.Status != Models.ReservationStatus.Cancelled);
            if (TxtTotalRooms != null) TxtTotalRooms.Text = rooms.Length.ToString();
            if (TxtOccupied != null) TxtOccupied.Text = occupied.ToString();
            if (TxtVacant != null) TxtVacant.Text = (rooms.Length - occupied).ToString();
            var pct = rooms.Length == 0 ? 0 : (int)Math.Round((occupied * 100.0) / rooms.Length);
            if (TxtOccupancyPct != null) TxtOccupancyPct.Text = $"Occupancy: {pct}%";
        }

        private void BtnOpenDashboard_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
