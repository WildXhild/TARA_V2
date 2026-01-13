using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Tara.App.Models;
using Tara.App.Repositories;

namespace Tara.App.Views
{
    public partial class ReservationDetailView : UserControl
    {
        public ReservationDetailView(ISqliteRepository repo, Reservation reservation)
        {
            InitializeComponent();
            DataContext = new ViewModels.ReservationDetailViewModel(repo, reservation);
        }

        private void BtnCheckIn_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not ViewModels.ReservationDetailViewModel vm) return;
            try
            {
                var curOut = DateTime.Today.AddDays(1);
                // try to parse dates from VM Dates if available
                var parts = vm.Dates?.Split('-');
                if (parts != null && parts.Length >= 2)
                {
                    if (DateTime.TryParse(parts[1], out var dt)) curOut = dt;
                }

                var dlg = new ConfirmCheckoutWindow(vm.CheckInDate, curOut) { Owner = Application.Current?.MainWindow };
                var ok = dlg.ShowDialog();
                if (ok == true)
                {
                    vm.SetCheckOut(dlg.SelectedCheckOut);
                    if (vm.CheckInCommand.CanExecute(null))
                    {
                        vm.CheckInCommand.Execute(null);
                        // show receipt
                        var repo = (Application.Current?.MainWindow as MainWindow)?.Repository;
                        var res = repo?.GetReservation(vm.Id);
                        if (repo != null && res != null)
                        {
                            var rcpt = new CheckInReceiptWindow(repo, res) { Owner = Application.Current?.MainWindow };
                            rcpt.ShowDialog();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Check-in failed: {ex.Message}");
            }
        }
    }
}
