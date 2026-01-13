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
