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
        // RoomsSummary: used when displaying this detail view for a guest (multiple rooms joined)
        public string? RoomsSummary
        {
            get => (string?)GetValue(RoomsSummaryProperty);
            set => SetValue(RoomsSummaryProperty, value);
        }

        public static readonly DependencyProperty RoomsSummaryProperty =
            DependencyProperty.Register(nameof(RoomsSummary), typeof(string), typeof(ReservationDetailView), new PropertyMetadata(string.Empty));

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

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (DataContext is not ViewModels.ReservationDetailViewModel vm) return;
                var repo = (Application.Current?.MainWindow as MainWindow)?.Repository;
                if (repo == null) return;
                var res = repo.GetReservation(vm.Id);
                if (res == null) { MessageBox.Show("Reservation not found."); return; }
                var edit = new ReservationCreateView(repo, res) { Margin = new Thickness(8) };
                var w = new Window { Title = $"Edit Reservation {res.Id}", Width = 760, Height = 640, Content = edit, Owner = Application.Current?.MainWindow };
                w.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Edit failed: {ex.Message}");
            }
        }

        private void BtnChangeRoom_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (DataContext is not ViewModels.ReservationDetailViewModel vm) return;
                var repo = (Application.Current?.MainWindow as MainWindow)?.Repository;
                if (repo == null) return;
                var res = repo.GetReservation(vm.Id);
                if (res == null) { MessageBox.Show("Reservation not found."); return; }

                // show a simple dialog to pick a new room
                var dlgGrid = new Grid { Margin = new Thickness(8) };
                dlgGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                dlgGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var cb = new ComboBox { Width = 300, Margin = new Thickness(4) };
                foreach (var r in repo.GetRooms()) { if (r.Id != res.RoomId) cb.Items.Add(r); }
                cb.DisplayMemberPath = "Number"; if (cb.Items.Count > 0) cb.SelectedIndex = 0;
                dlgGrid.Children.Add(cb);
                var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4) };
                var ok = new Button { Content = "OK", Width = 80, Margin = new Thickness(4) };
                var cancel = new Button { Content = "Cancel", Width = 80, Margin = new Thickness(4) };
                btnPanel.Children.Add(ok); btnPanel.Children.Add(cancel);
                Grid.SetRow(btnPanel, 1); dlgGrid.Children.Add(btnPanel);

                var dlg = new Window { Title = "Change Room", Width = 380, Height = 160, Content = dlgGrid, Owner = Application.Current?.MainWindow };
                ok.Click += (_, __) => { dlg.DialogResult = true; dlg.Close(); };
                cancel.Click += (_, __) => { dlg.DialogResult = false; dlg.Close(); };
                var dr = dlg.ShowDialog();
                if (dr == true)
                {
                    if (cb.SelectedItem is Tara.App.Models.Room newRoom)
                    {
                        res.RoomId = newRoom.Id;
                        repo.UpdateReservation(res);
                        MessageBox.Show($"Room changed to {newRoom.Number}.");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Change room failed: {ex.Message}");
            }
        }
    }
}
