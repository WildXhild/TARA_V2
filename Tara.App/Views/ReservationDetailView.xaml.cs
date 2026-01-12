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
        private readonly ISqliteRepository _repo;
        private Reservation _reservation;

        public ReservationDetailView(ISqliteRepository repo, Reservation reservation)
        {
            InitializeComponent();
            _repo = repo;
            _reservation = reservation;
            Render();
        }

        private void Render()
        {
            TxtId.Text = _reservation.Id.ToString();
            var room = _repo.GetRoomById(_reservation.RoomId);
            var guest = _repo.GetGuest(_reservation.GuestId);
            TxtRoom.Text = room?.Number ?? _reservation.RoomId.ToString();
            TxtGuest.Text = guest?.FullName ?? _reservation.GuestId.ToString();
            TxtDates.Text = $"{_reservation.CheckIn:d} - {_reservation.CheckOut:d}";
            TxtStatus.Text = _reservation.Status.ToString();
        }

        private void BtnCheckIn_Click(object sender, RoutedEventArgs e)
        {
            _reservation.Status = ReservationStatus.CheckedIn;
            _repo.UpdateReservation(_reservation);
            Render();
        }

        private void BtnCheckOut_Click(object sender, RoutedEventArgs e)
        {
            _reservation.Status = ReservationStatus.CheckedOut;
            _repo.UpdateReservation(_reservation);
            Render();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            _reservation.Status = ReservationStatus.Cancelled;
            _repo.UpdateReservation(_reservation);
            Render();
        }

        private void BtnAddPayment_Click(object sender, RoutedEventArgs e)
        {
            if (decimal.TryParse(TxtAdvance.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var amt))
            {
                _repo.AddAdvancePayment(_reservation.Id, amt);
                _reservation.IsGuaranteed = true;
                _repo.UpdateReservation(_reservation);
                TxtStatus.Text = "Payment recorded and reservation guaranteed.";
                Render();
            }
            else
            {
                TxtStatus.Text = "Invalid amount.";
            }
        }
    }
}
