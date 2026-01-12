using System;
using System.Windows;
using System.Windows.Controls;
using Tara.App.Models;
using Tara.App.Repositories;

namespace Tara.App.Views
{
    public partial class ReservationCreateView : UserControl
    {
        private readonly ISqliteRepository _repo;

        public ReservationCreateView(ISqliteRepository repo)
        {
            InitializeComponent();
            _repo = repo;
        }

        public ReservationCreateView(ISqliteRepository repo, DateTime checkIn, DateTime checkOut) : this(repo)
        {
            DpCheckIn.SelectedDate = checkIn;
            DpCheckOut.SelectedDate = checkOut;
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            // populate rooms and guests
            try
            {
                CbRooms.ItemsSource = _repo.GetRooms();
                CbGuests.ItemsSource = _repo.GetGuests();
                if (CbRooms.Items.Count > 0) CbRooms.SelectedIndex = 0;
                if (CbGuests.Items.Count > 0) CbGuests.SelectedIndex = 0;
            }
            catch { }
        }

        private void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            TxtStatus.Text = string.Empty;
            try
            {
                if (!(CbRooms.SelectedValue is long roomId)) { TxtStatus.Text = "Select Room"; return; }
                if (!(CbGuests.SelectedValue is long guestId)) { TxtStatus.Text = "Select Guest"; return; }
                if (!DpCheckIn.SelectedDate.HasValue || !DpCheckOut.SelectedDate.HasValue) { TxtStatus.Text = "Select dates"; return; }
                var cin = DpCheckIn.SelectedDate.Value.Date;
                var cout = DpCheckOut.SelectedDate.Value.Date.AddDays(1); // treat checkout as exclusive
                if (cout <= cin) { TxtStatus.Text = "CheckOut must be after CheckIn"; return; }

                var r = new Reservation
                {
                    RoomId = roomId,
                    GuestId = guestId,
                    CheckIn = cin,
                    CheckOut = cout,
                    IsWalkIn = ChkWalkIn.IsChecked == true,
                    IsGuaranteed = ChkGuaranteed.IsChecked == true,
                    Status = ReservationStatus.Booked
                };

                if (_repo.HasClash(r)) { TxtStatus.Text = "Clash detected: room not available for these dates."; return; }

                var id = _repo.CreateReservation(r);
                TxtStatus.Text = $"Created reservation #{id}";
            }
            catch (Exception ex)
            {
                TxtStatus.Text = ex.Message;
            }
        }
    }
}
