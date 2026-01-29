using System;
using System.Windows;
using System.Windows.Controls;
using Tara.App.Models;
using Tara.App.Repositories;

namespace Tara.App.Views
{
    public partial class ReservationCreateView : UserControl
    {
        public ReservationCreateView(ISqliteRepository repo)
        {
            InitializeComponent();
            DataContext = new ViewModels.ReservationCreateViewModel(repo);
            try
            {
                CbGuests.PreviewKeyDown += CbGuests_PreviewKeyDown;
            }
            catch { }
        }

        public ReservationCreateView(ISqliteRepository repo, DateTime checkIn, DateTime checkOut) : this(repo)
        {
            if (DataContext is ViewModels.ReservationCreateViewModel vm)
            {
                vm.CheckIn = checkIn;
                vm.CheckOut = checkOut;
            }
        }

        public ReservationCreateView(ISqliteRepository repo, DateTime checkIn, DateTime checkOut, long? roomId) : this(repo, checkIn, checkOut)
        {
            if (DataContext is ViewModels.ReservationCreateViewModel vm)
            {
                try { vm.SelectedRoomId = roomId; } catch { }
            }
        }

        // When opening for a specific vacant room, do not pre-fill guest details
        public ReservationCreateView(ISqliteRepository repo, DateTime checkIn, DateTime checkOut, long? roomId, bool clearGuestPrefill) : this(repo, checkIn, checkOut, roomId)
        {
            if (clearGuestPrefill && DataContext is ViewModels.ReservationCreateViewModel vm)
            {
                try
                {
                    vm.SelectedGuestId = null;
                    vm.GuestName = string.Empty;
                    vm.GuestSearchText = string.Empty;
                }
                catch { }
            }
        }

        public ReservationCreateView(ISqliteRepository repo, Tara.App.Models.Reservation existing) : this(repo)
        {
            if (DataContext is ViewModels.ReservationCreateViewModel vm && existing != null)
            {
                try
                {
                    vm.SelectedRoomId = existing.RoomId;
                    vm.CheckIn = existing.CheckIn;
                    vm.CheckOut = existing.CheckOut;
                    vm.IsGuaranteed = existing.IsGuaranteed;
                    vm.IsWalkIn = existing.IsWalkIn;
                    // load guest into form
                    try { vm.SelectedGuestId = existing.GuestId; } catch { }
                    // mark VM as editing this reservation so button and behavior update
                    try { vm.SetEditingReservation(existing); } catch { }
                }
                catch { }
            }
        }

        private void CbGuests_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            try
            {
                if (DataContext is ViewModels.ReservationCreateViewModel vm)
                {
                    if (e.Key == System.Windows.Input.Key.Enter)
                    {
                        if (!vm.SelectedGuestId.HasValue && vm.FilteredGuests.Count > 0)
                        {
                            vm.SelectedGuestId = vm.FilteredGuests[0].Id;
                            vm.GuestSearchText = vm.FilteredGuests[0].FullName;
                            CbGuests.IsDropDownOpen = false;
                            e.Handled = true;
                        }
                    }
                    else if (e.Key == System.Windows.Input.Key.Down)
                    {
                        CbGuests.IsDropDownOpen = true;
                    }
                }
            }
            catch { }
        }
    }
}
