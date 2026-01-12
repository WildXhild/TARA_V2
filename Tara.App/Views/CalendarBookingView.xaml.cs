using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tara.App.Repositories;

namespace Tara.App.Views
{
    public partial class CalendarBookingView : UserControl
    {
        private readonly ISqliteRepository _repo;
        private DateTime _month;

        public CalendarBookingView(ISqliteRepository repo)
        {
            InitializeComponent();
            _repo = repo;
            _month = DateTime.Today;
            RenderMonth();
        }

        private void RenderMonth()
        {
            MonthGrid.Children.Clear();
            TxtMonthLabel.Text = _month.ToString("Y", CultureInfo.CurrentCulture);
            var rooms = _repo.GetRooms().ToArray();
            var totalRooms = rooms.Length;
            var first = new DateTime(_month.Year, _month.Month, 1);
            var days = DateTime.DaysInMonth(_month.Year, _month.Month);

            for (int d = 1; d <= days; d++)
            {
                var date = new DateTime(_month.Year, _month.Month, d);
                var occupiedCount = _repo.GetReservations().Count(r => r.CheckIn < date.AddDays(1) && r.CheckOut > date);
                var btn = new Button { Content = d.ToString(), Width = 40, Height = 40, Margin = new Thickness(4) };
                if (totalRooms == 0) btn.Background = Brushes.LightGray;
                else if (occupiedCount >= totalRooms) btn.Background = Brushes.LightSalmon;
                else if (occupiedCount > 0) btn.Background = Brushes.Khaki;
                else btn.Background = Brushes.LightGreen;

                btn.Tag = date;
                btn.Click += DayButton_Click;
                MonthGrid.Children.Add(btn);
            }
        }

        private void DayButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is DateTime date)
            {
                LbReservations.Items.Clear();
                var res = _repo.GetReservations().Where(r => r.CheckIn < date.AddDays(1) && r.CheckOut > date);
                foreach (var r in res) LbReservations.Items.Add($"#{r.Id} Room:{r.RoomId} {r.CheckIn:d}-{r.CheckOut:d} Status:{r.Status}");
            }
        }

        private void BtnNewForRange_Click(object sender, RoutedEventArgs e)
        {
            // If user selected a single reservation date from LbReservations list, default to that date
            DateTime cin = DateTime.Today;
            DateTime cout = DateTime.Today.AddDays(1);
            if (LbReservations.SelectedItem != null)
            {
                // parse first date from the selected text displayed
                var txt = LbReservations.SelectedItem.ToString() ?? string.Empty;
                // fallback to today if parsing fails
            }

            var create = new ReservationCreateView(_repo, cin, cout);
            var win = new Window { Title = "New Reservation", Content = create, Width = 520, Height = 320 };
            win.ShowDialog();
            RenderMonth();
        }

        private void BtnPrevMonth_Click(object sender, RoutedEventArgs e)
        {
            _month = _month.AddMonths(-1);
            RenderMonth();
        }

        private void BtnNextMonth_Click(object sender, RoutedEventArgs e)
        {
            _month = _month.AddMonths(1);
            RenderMonth();
        }
    }
}
