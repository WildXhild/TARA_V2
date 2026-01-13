using System;
using System.Text;
using System.Windows;
using Tara.App.Models;
using Tara.App.Repositories;

namespace Tara.App.Views
{
    public partial class CheckInReceiptWindow : Window
    {
        public CheckInReceiptWindow(ISqliteRepository repo, Reservation reservation)
        {
            InitializeComponent();
            try
            {
                var room = repo.GetRoomById(reservation.RoomId);
                var cat = room != null ? repo.GetRoomCategory(room.CategoryId) : null;
                var rate = cat?.Price ?? 0m;
                var nights = Math.Max(1, (reservation.CheckOut.Date - reservation.CheckIn.Date).Days);
                var total = rate * nights;
                var paid = repo.GetAdvancePaymentTotal(reservation.Id);
                var balance = total - paid;

                var sb = new StringBuilder();
                sb.AppendLine($"Reservation: #{reservation.Id}");
                sb.AppendLine($"Guest Id: {reservation.GuestId}");
                sb.AppendLine($"Room: {room?.Number ?? reservation.RoomId.ToString()}");
                sb.AppendLine($"Dates: {reservation.CheckIn:d} - {reservation.CheckOut:d} ({nights} nights)");
                sb.AppendLine($"Rate: {rate:C}  Total: {total:C}");
                sb.AppendLine($"Paid (advance): {paid:C}");
                sb.AppendLine($"Balance: {balance:C}");
                TxtLines.Text = sb.ToString();
            }
            catch (Exception ex)
            {
                TxtLines.Text = "Failed to build receipt: " + ex.Message;
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
