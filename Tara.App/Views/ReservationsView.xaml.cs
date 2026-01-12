using System.Windows;
using System.Windows.Controls;
using Tara.App.ViewModels;

namespace Tara.App.Views
{
    public partial class ReservationsView : UserControl
    {
        private ReservationsViewModel? _vm;

        public ReservationsView()
        {
            InitializeComponent();
            Loaded += ReservationsView_Loaded;
        }

        private void ReservationsView_Loaded(object sender, RoutedEventArgs e)
        {
            if (_vm != null) return;
            var mw = Application.Current?.MainWindow as MainWindow;
            if (mw == null) return; // cannot initialize yet
            var repo = mw.Repository;
            _vm = new ReservationsViewModel(repo);
            DataContext = _vm;
        }

        private void BtnNew_Click(object sender, RoutedEventArgs e)
        {
            if (_vm == null) return;
            var create = new ReservationCreateView(_vm.Repository);
            DetailHost.Content = create;
        }

        private void BtnCalendar_Click(object sender, RoutedEventArgs e)
        {
            if (_vm == null) return;
            var cal = new CalendarBookingView(_vm.Repository);
            DetailHost.Content = cal;
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            if (_vm == null) return;
            var q = TxtSearch.Text ?? string.Empty;
            _vm.Search(q);
        }

        private void LvReservations_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_vm == null) return;
            if (LvReservations.SelectedItem is Tara.App.Models.Reservation r)
            {
                DetailHost.Content = new ReservationDetailView(_vm.Repository, r);
            }
        }
    }
}
