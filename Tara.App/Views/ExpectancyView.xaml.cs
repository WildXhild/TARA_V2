using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Tara.App.Models;
using Tara.App.Repositories;

namespace Tara.App.Views
{
    public partial class ExpectancyView : UserControl
    {
        private ISqliteRepository? _repo;

        public ExpectancyView()
        {
            InitializeComponent();
            _repo = (Application.Current?.MainWindow as MainWindow)?.Repository;
            DpDate.SelectedDate = DateTime.Today;
            // If repository isn't available (running tests or launched without MainWindow), avoid throwing
            if (_repo == null)
            {
                IsEnabled = false;
                return;
            }
            LoadForDate(DateTime.Today);
        }

        private void DpDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DpDate.SelectedDate.HasValue) LoadForDate(DpDate.SelectedDate.Value);
        }

        private void LoadForDate(DateTime date)
        {
            if (_repo == null) return;
            LbExpected.Items.Clear();
            var list = _repo.GetReservations().Where(r => r.CheckIn.Date == date.Date && r.Status == ReservationStatus.Booked).ToArray();
            foreach (var r in list) LbExpected.Items.Add(r);
        }

        private void BtnMarkCheckIn_Click(object sender, RoutedEventArgs e)
        {
            if (_repo == null) { MessageBox.Show("Repository unavailable."); return; }
            if (LbExpected.SelectedItem is not Reservation r) { MessageBox.Show("Select a reservation first."); return; }
            try
            {
                var dlg = new ConfirmCheckoutWindow(r.CheckIn, r.CheckOut) { Owner = Application.Current?.MainWindow };
                if (dlg.ShowDialog() == true)
                {
                    var vm = new ViewModels.ReservationDetailViewModel(_repo, r);
                    vm.SetCheckOut(dlg.SelectedCheckOut);
                    if (vm.CheckInCommand.CanExecute(null))
                    {
                        vm.CheckInCommand.Execute(null);
                        var res = _repo.GetReservation(vm.Id);
                        if (_repo != null && res != null)
                        {
                            var rcpt = new CheckInReceiptWindow(_repo, res) { Owner = Application.Current?.MainWindow };
                            rcpt.ShowDialog();
                        }
                        MessageBox.Show("Checked in.");
                        LoadForDate(r.CheckIn.Date);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to check-in: {ex.Message}");
            }
        }
    }
}
