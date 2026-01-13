using System;
using System.Windows;

namespace Tara.App.Views
{
    public partial class ConfirmCheckoutWindow : Window
    {
        public DateTime SelectedCheckOut { get; private set; }

        private DateTime _checkIn;

        public ConfirmCheckoutWindow(DateTime checkIn, DateTime currentCheckOut)
        {
            InitializeComponent();
            _checkIn = checkIn.Date;
            DpCheckOut.SelectedDate = currentCheckOut.Date;
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (!DpCheckOut.SelectedDate.HasValue)
            {
                MessageBox.Show("Please select a check-out date.");
                return;
            }
            var sel = DpCheckOut.SelectedDate.Value.Date;
            if (sel <= _checkIn)
            {
                MessageBox.Show("Check-out must be after check-in (minimum 1 night).");
                return;
            }
            SelectedCheckOut = sel;
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
