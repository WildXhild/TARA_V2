using System;
using System.IO;
using System.Linq;
using Tara.App.Data;
using Tara.App.Repositories;
using Tara.App.Reports;
using Tara.App.ViewModels;
using Tara.App.Models;
using Xunit;

namespace Tara.Tests
{
    public class IntegrationTests
    {
        [Fact]
        public void Booking_Create_MultiRoom_Invoice_CheckIn()
        {
            var db = Path.Combine(Path.GetTempPath(), $"tara_test_{Guid.NewGuid():N}.db");
            try
            {
                MigrationService.EnsureDatabase(db);
                var repo = new SqliteRepository(db);

                // create guest
                var guest = new Guest { FullName = "Test Guest", Phone = "123", Email = "t@g.com", Address = "Addr", DiscountType = null, DiscountValue = 0m, BreakfastInclusive = false };
                var gid = repo.CreateGuest(guest);
                Assert.True(gid > 0);

                // pick two rooms from seeded data
                var rooms = repo.GetRooms().Take(2).ToArray();
                Assert.True(rooms.Length >= 1);

                var bookingId = Guid.NewGuid().ToString("N");
                var created = 0;
                foreach (var r in rooms)
                {
                    var res = new Reservation
                    {
                        BookingId = bookingId,
                        RoomId = r.Id,
                        GuestId = gid,
                        CheckIn = DateTime.Today,
                        CheckOut = DateTime.Today.AddDays(2),
                        IsWalkIn = false,
                        IsGuaranteed = false,
                        Status = ReservationStatus.Booked
                    };
                    var id = repo.CreateReservation(res);
                    Assert.True(id > 0);
                    created++;
                }

                var byBooking = repo.GetReservations().Where(x => string.Equals(x.BookingId, bookingId, StringComparison.OrdinalIgnoreCase)).ToArray();
                Assert.Equal(created, byBooking.Length);

                // generate invoice
                var svc = new ReportService(repo);
                var outPath = Path.Combine(Path.GetTempPath(), $"invoice_{bookingId}.pdf");
                svc.ExportInvoiceByBookingId(bookingId, outPath);
                Assert.True(File.Exists(outPath));

                // check-in one reservation using viewmodel
                var one = byBooking.First();
                var vm = new ReservationDetailViewModel(repo, one);
                vm.SetCheckOut(one.CheckOut);
                vm.CheckInCommand.Execute(null);
                var updated = repo.GetReservation(one.Id);
                Assert.NotNull(updated);
                Assert.Equal(ReservationStatus.CheckedIn, updated.Status);
            }
            finally
            {
                try { File.Delete(db); } catch { }
            }
        }
    }
}
