using System;
using System.IO;
using System.Linq;
using Tara.App.Data;
using Tara.App.Models;
using Tara.App.Repositories;
using Tara.App.ViewModels;
using Xunit;

namespace Tara.Tests
{
    public class BookingPaymentSmokeTests : IDisposable
    {
        private readonly string _dbPath;
        private readonly SqliteRepository _repo;

        public BookingPaymentSmokeTests()
        {
            _dbPath = Path.Combine(Path.GetTempPath(), $"tara_test_{Guid.NewGuid():N}.db");
            MigrationService.EnsureDatabase(_dbPath);
            _repo = new SqliteRepository(_dbPath);
        }

        [Fact]
        public void BookingLevelPayment_SplitsAcrossReservations()
        {
            var guestId = _repo.CreateGuest(new Guest { FullName = "Test Guest" });
            var today = DateTime.Today;
            var bookingId = "SMOKE_" + Guid.NewGuid().ToString("N");

            var r1 = new Reservation { BookingId = bookingId, RoomId = 101, GuestId = guestId, CheckIn = today, CheckOut = today.AddDays(1), BaseRate = 60m, FinalRate = 0m, Status = ReservationStatus.Booked };
            var id1 = _repo.CreateReservation(r1);
            r1.Id = id1;

            var r2 = new Reservation { BookingId = bookingId, RoomId = 102, GuestId = guestId, CheckIn = today, CheckOut = today.AddDays(1), BaseRate = 40m, FinalRate = 0m, Status = ReservationStatus.Booked };
            var id2 = _repo.CreateReservation(r2);
            r2.Id = id2;

            // load one reservation into the viewmodel and execute booking-level add payment
            var vm = new ReservationDetailViewModel(_repo, _repo.GetReservation(id1)!);
            vm.AddPaymentCommand.Execute(100m);

            var paid1 = _repo.GetAdvancePaymentTotal(id1);
            var paid2 = _repo.GetAdvancePaymentTotal(id2);

            // totals should sum to 100
            Assert.Equal(100m, paid1 + paid2);
            // proportional split: 60 and 40
            Assert.Equal(60m, paid1);
            Assert.Equal(40m, paid2);
        }

        public void Dispose()
        {
            try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { }
        }
    }
}
